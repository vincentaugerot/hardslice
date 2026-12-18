using Microsoft.EntityFrameworkCore;
using Demo.Features.Bookings;

namespace Demo.Shared.Persistence;

// Each module maps its aggregates in its own IEntityTypeConfiguration, and slices reach them through Set<T>().
// The mappings are applied by name, so that the model reads at a glance.
internal sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    private static readonly UtcParametersInterceptor UtcParameters = new();

    // Here rather than in AddPersistence: the contexts that the tests create send their dates in UTC too.
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.AddInterceptors(UtcParameters);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new BookingConfiguration());
}
