using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomBooking.Domain.Rooms;

namespace RoomBooking.Features.Rooms;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(room => room.Id);
        builder.Property(room => room.Id).HasConversion(id => id.Value, value => new RoomId(value)).ValueGeneratedNever();
        builder.Property(room => room.Name).HasMaxLength(Room.NameLength);
        builder.Property(room => room.NormalizedName).HasMaxLength(Room.NameLength);
        builder.HasIndex(room => room.NormalizedName).IsUnique();
        builder.Property(room => room.Capacity);
        builder.PrimitiveCollection<List<string>>("_equipment").HasColumnName("Equipment");
        builder.Ignore(room => room.Equipment);
        builder.Property<uint>("RowVersion").IsRowVersion();
        builder.Ignore(room => room.DomainEvents);
    }
}
