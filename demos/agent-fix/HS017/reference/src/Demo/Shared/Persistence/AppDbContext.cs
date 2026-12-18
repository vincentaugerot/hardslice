using Microsoft.EntityFrameworkCore;

namespace Demo.Shared.Persistence;

// Declares no module type: each module maps its aggregates in its own IEntityTypeConfiguration,
// and slices reach them through Set<T>(). Adding a module never changes Shared.
internal sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    private static readonly UtcParametersInterceptor UtcParameters = new();

    // Here rather than in AddPersistence: the contexts that the tests create send their dates in UTC too.
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.AddInterceptors(UtcParameters);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
