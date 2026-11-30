using Application.Abstractions;
using Application.Common;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

internal sealed class CustomerRepository(AppDbContext dbContext) : ICustomerRepository
{
    public async Task<PagedResult<Customer>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        var query = dbContext.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{Escape(search)}%";
            query = query.Where(c =>
                EF.Functions.Like(c.Name, term) ||
                EF.Functions.Like(c.Email, term) ||
                EF.Functions.Like(c.Company, term));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Customer>(items, page, pageSize, total);
    }

    /// <remarks>Tracked on purpose: update and delete operate on the returned instance.</remarks>
    public Task<Customer?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, Guid? excludingId, CancellationToken cancellationToken) =>
        dbContext.Customers.AnyAsync(
            c => c.Email == email && (excludingId == null || c.Id != excludingId),
            cancellationToken);

    public void Add(Customer customer) => dbContext.Customers.Add(customer);

    public void Remove(Customer customer) => dbContext.Customers.Remove(customer);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);

    private static string Escape(string value) =>
        value.Replace("[", "[[]", StringComparison.Ordinal)
             .Replace("%", "[%]", StringComparison.Ordinal)
             .Replace("_", "[_]", StringComparison.Ordinal);
}
