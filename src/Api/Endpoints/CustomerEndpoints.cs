using Application.Customers;
using Domain;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers")
            .WithTags("Customers");

        group.MapGet("/", ListAsync)
            .WithName("ListCustomers")
            .WithSummary("Lists customers with pagination and an optional free-text search.")
            .Produces<PagedCustomerResponse>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetCustomer")
            .Produces<CustomerDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .WithName("CreateCustomer")
            .Produces<CustomerDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateAsync)
            .WithName("UpdateCustomer")
            .Produces<CustomerDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteCustomer")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> ListAsync(
        int? page,
        int? pageSize,
        string? search,
        CustomerService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ListAsync(page ?? 1, pageSize ?? CustomerService.DefaultPageSize, search, cancellationToken);
        return TypedResults.Ok(new PagedCustomerResponse(
            result.Items,
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            result.HasNext,
            result.HasPrevious));
    }

    private static async Task<IResult> GetAsync(Guid id, CustomerService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.GetAsync(id, cancellationToken));

    private static async Task<IResult> CreateAsync(
        CreateCustomerRequest request,
        IValidator<CreateCustomerRequest> validator,
        CustomerService service,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return TypedResults.ValidationProblem(validation.ToDictionary());
        }

        var created = await service.CreateAsync(request, cancellationToken);
        return TypedResults.Created($"/api/customers/{created.Id}", created);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        IValidator<UpdateCustomerRequest> validator,
        CustomerService service,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return TypedResults.ValidationProblem(validation.ToDictionary());
        }

        return TypedResults.Ok(await service.UpdateAsync(id, request, cancellationToken));
    }

    private static async Task<IResult> DeleteAsync(Guid id, CustomerService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return TypedResults.NoContent();
    }

    private static Dictionary<string, string[]> ToDictionary(this FluentValidation.Results.ValidationResult result) =>
        result.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());
}

/// <summary>
/// Single place that turns domain and application failures into RFC 7807 responses.
/// </summary>
public sealed class DomainExceptionHandler(ILogger<DomainExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            CustomerNotFoundException => (StatusCodes.Status404NotFound, "Customer not found"),
            CustomerEmailConflictException => (StatusCodes.Status409Conflict, "Customer e-mail already exists"),
            DomainException => (StatusCodes.Status400BadRequest, "Domain rule violated"),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Request failed with {Status}: {Message}", status, exception.Message);

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new
        {
            type = $"https://httpstatuses.io/{status}",
            title,
            status,
            detail = exception.Message,
            traceId = httpContext.TraceIdentifier,
        }, cancellationToken);

        return true;
    }
}
