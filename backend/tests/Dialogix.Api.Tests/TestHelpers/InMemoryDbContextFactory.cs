using Dialogix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Api.Tests.TestHelpers;

public static class InMemoryDbContextFactory
{
    // A fresh, uniquely-named in-memory database per call keeps tests fully isolated
    // from each other — no shared state, no cleanup needed between tests.
    public static DialogixDbContext Create()
    {
        var options = new DbContextOptionsBuilder<DialogixDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new DialogixDbContext(options);
    }
}
