using Dialogix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Xunit;

namespace Dialogix.Api.IntegrationTests;

// Spins up a real, throwaway SQL Server container once per test class (via the xUnit
// collection fixture below) and applies the real EF Core migration against it — this is
// what actually exercises SQL Server's referential-integrity engine (cascade/restrict FK
// behavior, unique index enforcement), none of which the InMemory provider used by the fast
// unit tests actually simulates.
public class MsSqlFixture : IAsyncLifetime
{
    // Same image used in docker-compose.yml, for consistency between dev and test environments.
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    public DialogixDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DialogixDbContext>()
            .UseSqlServer(_container.GetConnectionString())
            .Options;
        return new DialogixDbContext(options);
    }
}

[CollectionDefinition(Name)]
public class MsSqlCollection : ICollectionFixture<MsSqlFixture>
{
    public const string Name = "MsSql collection";
}
