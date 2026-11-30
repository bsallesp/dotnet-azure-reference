using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// Applies pending migrations and, optionally, inserts deterministic sample data.
/// Called from Program at startup and from the integration test host.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitialiseAsync(AppDbContext dbContext, bool seed, CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        if (!seed || await dbContext.Customers.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var customers = new[]
        {
            Customer.Create("Acme Logistics", "ops@acme.example", "Acme", now),
            Customer.Create("Blue Harbor Realty", "it@blueharbor.example", "Blue Harbor", now),
            Customer.Create("Cedar Point Dental", "admin@cedarpoint.example", "Cedar Point", now),
            Customer.Create("Delta Field Services", "hello@deltafield.example", "Delta Field", now),
            Customer.Create("Everglade Supply", "contact@everglade.example", "Everglade", now),
        };

        dbContext.Customers.AddRange(customers);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
