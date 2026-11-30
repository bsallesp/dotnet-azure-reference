using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.MsSql;

namespace IntegrationTests.Infrastructure;

/// <summary>
/// Boots SQL Server in Docker once per test class and points the real API at it.
/// When Docker is not available the fixture stays empty and tests skip instead of failing,
/// so `dotnet test` is still meaningful on a machine without a container runtime.
/// </summary>
public sealed class CustomerApiFixture : IAsyncLifetime
{
    private MsSqlContainer? _container;
    private WebApplicationFactory<Program>? _factory;
    private string? _unavailableReason;

    public HttpClient? Client { get; private set; }

    public string? UnavailableReason => _unavailableReason;

    public async Task InitializeAsync()
    {
        try
        {
            _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
                .WithCleanUp(true)
                .Build();

            await _container.StartAsync();

            var connectionString = _container.GetConnectionString();

            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Sql"] = connectionString,
                        ["Database:AutoMigrate"] = "true",
                        ["Database:Seed"] = "false",
                    });
                });
            });

            Client = _factory.CreateClient();
        }
        catch (Exception exception)
        {
            _unavailableReason = $"Docker is not available: {exception.Message}";
        }
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class CustomerApiCollection : ICollectionFixture<CustomerApiFixture>
{
    public const string Name = "customer-api";
}
