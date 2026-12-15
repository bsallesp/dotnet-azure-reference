using System.Net;
using System.Net.Http.Json;
using Application.Customers;
using FluentAssertions;
using IntegrationTests.Infrastructure;

namespace IntegrationTests;

[Collection(CustomerApiCollection.Name)]
public sealed class CustomerEndpointsTests(CustomerApiFixture fixture)
{
    private HttpClient Client => fixture.Client!;

    [SkippableFact]
    public async Task Post_then_get_round_trips_the_customer()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var request = new CreateCustomerRequest("Acme Integration", $"acme-{Guid.NewGuid():N}@example.com", "Acme");

        var createResponse = await Client.PostAsJsonAsync("/api/customers", request);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        createResponse.Headers.Location.Should().NotBeNull();

        var created = await createResponse.Content.ReadFromJsonAsync<CustomerDto>();
        created.Should().NotBeNull();
        created!.Name.Should().Be(request.Name);
        created.Email.Should().Be(request.Email.ToLowerInvariant());

        var fetched = await Client.GetFromJsonAsync<CustomerDto>($"/api/customers/{created.Id}");
        fetched.Should().BeEquivalentTo(created);
    }

    [SkippableFact]
    public async Task Post_with_invalid_payload_returns_validation_problem()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var response = await Client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("", "not-an-email", ""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        problem!.Errors.Should().ContainKey("Name").And.ContainKey("Email");
    }

    [SkippableFact]
    public async Task Post_with_duplicate_email_returns_conflict()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var email = $"duplicate-{Guid.NewGuid():N}@example.com";
        var first = await Client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("First", email, "Co"));
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await Client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Second", email, "Co"));

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await second.Content.ReadAsStringAsync()).Should().Contain("already exists");
    }

    [SkippableFact]
    public async Task Put_with_another_customers_email_returns_conflict()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var first = await Client.PostAsJsonAsync(
            "/api/customers",
            new CreateCustomerRequest("First", $"first-{Guid.NewGuid():N}@example.com", "Co"));
        var firstCustomer = (await first.Content.ReadFromJsonAsync<CustomerDto>())!;
        var second = await Client.PostAsJsonAsync(
            "/api/customers",
            new CreateCustomerRequest("Second", $"second-{Guid.NewGuid():N}@example.com", "Co"));
        var secondCustomer = (await second.Content.ReadFromJsonAsync<CustomerDto>())!;

        var response = await Client.PutAsJsonAsync(
            $"/api/customers/{firstCustomer.Id}",
            new UpdateCustomerRequest("First", secondCustomer.Email, "Co"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [SkippableFact]
    public async Task Get_and_delete_unknown_customer_return_not_found()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var missingId = Guid.NewGuid();

        (await Client.GetAsync($"/api/customers/{missingId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client.DeleteAsync($"/api/customers/{missingId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [SkippableFact]
    public async Task List_is_paginated_and_filtered()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var marker = $"page-{Guid.NewGuid():N}";
        for (var i = 0; i < 3; i++)
        {
            await Client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest($"{marker}-{i}", $"{marker}-{i}@example.com", "Paging Inc"));
        }

        var page = await Client.GetFromJsonAsync<PagedCustomerResponse>(
            $"/api/customers?page=1&pageSize=2&search={marker}");

        page.Should().NotBeNull();
        page!.Page.Should().Be(1);
        page.PageSize.Should().Be(2);
        page.TotalCount.Should().Be(3);
        page.TotalPages.Should().Be(2);
        page.HasNext.Should().BeTrue();
        page.Items.Should().HaveCount(2);
    }

    [SkippableFact]
    public async Task Put_updates_and_delete_removes()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        var created = await (await Client.PostAsJsonAsync(
            "/api/customers",
            new CreateCustomerRequest("Before Update", $"update-{Guid.NewGuid():N}@example.com", "Co")))
            .Content.ReadFromJsonAsync<CustomerDto>();

        var update = await Client.PutAsJsonAsync(
            $"/api/customers/{created!.Id}",
            new UpdateCustomerRequest("After Update", created.Email, "New Co"));

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await update.Content.ReadFromJsonAsync<CustomerDto>();
        updated!.Name.Should().Be("After Update");
        updated.Company.Should().Be("New Co");

        var delete = await Client.DeleteAsync($"/api/customers/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var missing = await Client.GetAsync($"/api/customers/{created.Id}");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [SkippableFact]
    public async Task Health_endpoints_report_ready()
    {
        Skip.If(fixture.Client is null, fixture.UnavailableReason);

        (await Client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client.GetAsync("/health/ready")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private sealed record ValidationProblemResponse(Dictionary<string, string[]> Errors);
}
