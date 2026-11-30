using Application.Common;
using Domain;

namespace Application.Abstractions;

/// <summary>
/// Persistence port owned by the application layer. EF Core stays behind it,
/// which keeps use cases testable without a database.
/// </summary>
public interface ICustomerRepository
{
    Task<PagedResult<Customer>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken);

    Task<Customer?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Used by create/update to reject duplicate e-mails before hitting the unique index.</summary>
    Task<bool> EmailExistsAsync(string email, Guid? excludingId, CancellationToken cancellationToken);

    void Add(Customer customer);

    void Remove(Customer customer);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
