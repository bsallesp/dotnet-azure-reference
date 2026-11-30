using Application.Common;
using Application.Customers;
using Domain;
using FluentAssertions;

namespace Domain.UnitTests;

public class CustomerTests
{
    [Fact]
    public void Create_normalises_name_company_and_email()
    {
        var customer = Customer.Create("  Acme Corp  ", "  OPS@Acme.Example  ", "  Acme  ");

        customer.Name.Should().Be("Acme Corp");
        customer.Company.Should().Be("Acme");
        customer.Email.Should().Be("ops@acme.example");
    }

    [Fact]
    public void Create_uses_guid_v7_for_time_ordered_keys()
    {
        var customer = Customer.Create("First Customer", "first@example.com", "First");

        // GUID v7 is timestamp-prefixed, which keeps the SQL Server clustered index sequential.
        customer.Id.Version.Should().Be(7);
    }

    [Theory]
    [InlineData("", "valid@example.com")]
    [InlineData("A", "valid@example.com")]
    [InlineData("Valid Name", "not-an-email")]
    public void Create_rejects_invalid_input(string name, string email)
    {
        var act = () => Customer.Create(name, email, "Company");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_changes_fields_and_advances_timestamp()
    {
        var createdAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var customer = Customer.Create("Old Name", "old@example.com", "Old Co", createdAt);

        customer.Update("New Name", "new@example.com", "New Co", createdAt.AddDays(1));

        customer.Name.Should().Be("New Name");
        customer.Email.Should().Be("new@example.com");
        customer.Company.Should().Be("New Co");
        customer.CreatedAt.Should().Be(createdAt);
        customer.UpdatedAt.Should().Be(createdAt.AddDays(1));
    }

    [Fact]
    public void PagedResult_computes_navigation_flags()
    {
        var page = new PagedResult<int>([1, 2], Page: 2, PageSize: 2, TotalCount: 5);

        page.TotalPages.Should().Be(3);
        page.HasNext.Should().BeTrue();
        page.HasPrevious.Should().BeTrue();

        var lastPage = page with { Page = 3 };
        lastPage.HasNext.Should().BeFalse();
    }
}
