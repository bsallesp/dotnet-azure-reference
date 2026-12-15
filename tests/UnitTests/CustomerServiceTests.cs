using Application.Abstractions;
using Application.Common;
using Application.Customers;
using Domain;
using FluentAssertions;

namespace Domain.UnitTests;

public class CustomerServiceTests
{
    [Fact]
    public async Task List_clamps_page_size_to_maximum()
    {
        var repository = new FakeCustomerRepository();
        var service = new CustomerService(repository);

        await service.ListAsync(page: 0, pageSize: 5_000, search: null, CancellationToken.None);

        repository.LastPage.Should().Be(1);
        repository.LastPageSize.Should().Be(CustomerService.MaxPageSize);
    }

    [Fact]
    public async Task List_defaults_page_size_when_not_provided()
    {
        var repository = new FakeCustomerRepository();
        var service = new CustomerService(repository);

        await service.ListAsync(page: 3, pageSize: 0, search: "  acme  ", CancellationToken.None);

        repository.LastPage.Should().Be(3);
        repository.LastPageSize.Should().Be(CustomerService.DefaultPageSize);
        repository.LastSearch.Should().Be("acme");
    }

    [Fact]
    public async Task Create_rejects_duplicate_email()
    {
        var repository = new FakeCustomerRepository();
        repository.Customers.Add(Customer.Create("Existing", "taken@example.com", "Co"));
        var service = new CustomerService(repository);

        var act = () => service.CreateAsync(
            new CreateCustomerRequest("Another", "TAKEN@example.com", "Co2"),
            CancellationToken.None);

        await act.Should().ThrowAsync<CustomerEmailConflictException>();
        repository.Customers.Should().HaveCount(1);
    }

    [Fact]
    public async Task Update_missing_customer_throws_not_found()
    {
        var service = new CustomerService(new FakeCustomerRepository());

        var act = () => service.UpdateAsync(
            Guid.NewGuid(),
            new UpdateCustomerRequest("Name", "mail@example.com", "Co"),
            CancellationToken.None);

        await act.Should().ThrowAsync<CustomerNotFoundException>();
    }

    [Fact]
    public async Task Update_allows_customer_to_keep_its_own_email()
    {
        var repository = new FakeCustomerRepository();
        var existing = Customer.Create("Before", "same@example.com", "Co");
        repository.Customers.Add(existing);
        var service = new CustomerService(repository);

        var updated = await service.UpdateAsync(
            existing.Id,
            new UpdateCustomerRequest("After", " SAME@example.com ", "New Co"),
            CancellationToken.None);

        updated.Name.Should().Be("After");
        updated.Email.Should().Be("same@example.com");
        repository.Customers.Should().ContainSingle();
    }

    [Fact]
    public async Task Update_rejects_email_owned_by_another_customer()
    {
        var repository = new FakeCustomerRepository();
        var first = Customer.Create("First", "first@example.com", "Co");
        repository.Customers.Add(first);
        repository.Customers.Add(Customer.Create("Second", "second@example.com", "Co"));
        var service = new CustomerService(repository);

        var act = () => service.UpdateAsync(
            first.Id,
            new UpdateCustomerRequest("First", "second@example.com", "Co"),
            CancellationToken.None);

        await act.Should().ThrowAsync<CustomerEmailConflictException>();
    }

    [Fact]
    public async Task Create_then_get_returns_same_customer()
    {
        var repository = new FakeCustomerRepository();
        var service = new CustomerService(repository);

        var created = await service.CreateAsync(
            new CreateCustomerRequest("Acme", "acme@example.com", "Acme Co"),
            CancellationToken.None);

        var fetched = await service.GetAsync(created.Id, CancellationToken.None);
        fetched.Should().BeEquivalentTo(created);
    }

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        public List<Customer> Customers { get; } = [];

        public int LastPage { get; private set; }

        public int LastPageSize { get; private set; }

        public string? LastSearch { get; private set; }

        public Task<PagedResult<Customer>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken)
        {
            LastPage = page;
            LastPageSize = pageSize;
            LastSearch = search;

            var items = Customers
                .Where(c => search is null || c.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Task.FromResult(new PagedResult<Customer>(items, page, pageSize, Customers.Count));
        }

        public Task<Customer?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Customers.SingleOrDefault(c => c.Id == id));

        public Task<bool> EmailExistsAsync(string email, Guid? excludingId, CancellationToken cancellationToken) =>
            Task.FromResult(Customers.Any(c => c.Email == email && (excludingId is null || c.Id != excludingId)));

        public void Add(Customer customer) => Customers.Add(customer);

        public void Remove(Customer customer) => Customers.Remove(customer);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
