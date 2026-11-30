using Domain;

namespace Application.Customers;

public sealed record CustomerDto(Guid Id, string Name, string Email, string Company, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static CustomerDto FromDomain(Customer customer) => new(
        customer.Id,
        customer.Name,
        customer.Email,
        customer.Company,
        customer.CreatedAt,
        customer.UpdatedAt);
}

public sealed record CreateCustomerRequest(string Name, string Email, string Company);

public sealed record UpdateCustomerRequest(string Name, string Email, string Company);

/// <summary>Envelope returned by the list endpoint: items plus navigation metadata.</summary>
public sealed record PagedCustomerResponse(
    IReadOnlyList<CustomerDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasNext,
    bool HasPrevious);

/// <summary>Raised when a customer id does not exist. Mapped to 404 ProblemDetails.</summary>
public sealed class CustomerNotFoundException(Guid id)
    : Exception($"Customer '{id}' was not found.");

/// <summary>Raised when the e-mail is already used. Mapped to 409 ProblemDetails.</summary>
public sealed class CustomerEmailConflictException(string email)
    : Exception($"A customer with e-mail '{email}' already exists.");
