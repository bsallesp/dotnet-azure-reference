namespace Domain;

/// <summary>
/// Customer aggregate root. All state changes go through factory or behaviour methods
/// so invariants cannot be bypassed by an ORM or a careless caller.
/// </summary>
public sealed class Customer
{
    private Customer()
    {
        // Required by EF Core materialisation.
    }

    private Customer(Guid id, string name, string email, string company, DateTimeOffset now)
    {
        Id = id;
        Name = name;
        Email = email;
        Company = company;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Company { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Customer Create(string name, string email, string company, DateTimeOffset? now = null)
    {
        var timestamp = now ?? DateTimeOffset.UtcNow;
        var customer = new Customer(Guid.CreateVersion7(), Normalise(name), NormaliseEmail(email), Normalise(company), timestamp);
        customer.EnsureValid();
        return customer;
    }

    public void Update(string name, string email, string company, DateTimeOffset? now = null)
    {
        Name = Normalise(name);
        Email = NormaliseEmail(email);
        Company = Normalise(company);
        UpdatedAt = now ?? DateTimeOffset.UtcNow;
        EnsureValid();
    }

    private void EnsureValid()
    {
        if (Name.Length is < 2 or > 120)
        {
            throw new DomainException("Customer name must be between 2 and 120 characters.");
        }

        if (!Email.Contains('@') || Email.Length > 256)
        {
            throw new DomainException("Customer email is not valid.");
        }

        if (Company.Length > 160)
        {
            throw new DomainException("Company must be at most 160 characters.");
        }
    }

    private static string Normalise(string value) => (value ?? string.Empty).Trim();

    private static string NormaliseEmail(string value) => Normalise(value).ToLowerInvariant();
}
