using Application.Abstractions;
using Application.Common;
using Domain;

namespace Application.Customers;

/// <summary>
/// Use cases for the customer slice: list, read, create, update and delete.
/// Nothing here knows about HTTP or EF Core.
/// </summary>
public sealed class CustomerService(ICustomerRepository repository)
{
    public const int MaxPageSize = 100;
    public const int DefaultPageSize = 20;

    public async Task<PagedResult<CustomerDto>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => pageSize,
        };

        var result = await repository.ListAsync(safePage, safeSize, search?.Trim(), cancellationToken);
        var items = result.Items.Select(CustomerDto.FromDomain).ToList();
        return new PagedResult<CustomerDto>(items, result.Page, result.PageSize, result.TotalCount);
    }

    public async Task<CustomerDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await repository.FindAsync(id, cancellationToken)
            ?? throw new CustomerNotFoundException(id);

        return CustomerDto.FromDomain(customer);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await repository.EmailExistsAsync(email, excludingId: null, cancellationToken))
        {
            throw new CustomerEmailConflictException(email);
        }

        var customer = Customer.Create(request.Name, email, request.Company);
        repository.Add(customer);
        await repository.SaveChangesAsync(cancellationToken);
        return CustomerDto.FromDomain(customer);
    }

    public async Task<CustomerDto> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await repository.FindAsync(id, cancellationToken)
            ?? throw new CustomerNotFoundException(id);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await repository.EmailExistsAsync(email, excludingId: id, cancellationToken))
        {
            throw new CustomerEmailConflictException(email);
        }

        customer.Update(request.Name, email, request.Company);
        await repository.SaveChangesAsync(cancellationToken);
        return CustomerDto.FromDomain(customer);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await repository.FindAsync(id, cancellationToken)
            ?? throw new CustomerNotFoundException(id);

        repository.Remove(customer);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
