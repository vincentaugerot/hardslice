namespace RoomBooking.Domain.Rooms;

public sealed class Room : IAggregateRoot
{
    public const int NameLength = 100;
    public const int EquipmentLength = 50;

    private readonly List<IDomainEvent> _domainEvents = [];
    private List<string> _equipment = [];

    private Room(RoomId id, string name, int capacity)
    {
        Id = id;
        Name = name;
        NormalizedName = Normalize(name);
        Capacity = capacity;
    }

    // Rehydration only.
    private Room()
    {
        Name = null!;
        NormalizedName = null!;
    }

    public RoomId Id { get; }

    public string Name { get; }

    // Two rooms never have the same name, whatever the case.
    public string NormalizedName { get; }

    public int Capacity { get; }

    public IReadOnlyList<string> Equipment => _equipment.AsReadOnly();

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static Room Register(string name, int capacity, IReadOnlyCollection<string> equipment)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameLength)
            throw new DomainException($"A room has a name of at most {NameLength} characters.");
        if (capacity < 1)
            throw new DomainException("A room has a capacity of at least 1.");

        var room = new Room(RoomId.New(), name, capacity);
        room.ReplaceEquipment(equipment);
        return room;
    }

    public void ReplaceEquipment(IReadOnlyCollection<string> equipment)
    {
        if (equipment.Any(item => string.IsNullOrWhiteSpace(item) || item.Length > EquipmentLength))
            throw new DomainException($"An item of equipment has a name of at most {EquipmentLength} characters.");
        if (equipment.Distinct(StringComparer.OrdinalIgnoreCase).Count() != equipment.Count)
            throw new DomainException("A room never has the same item of equipment twice.");

        _equipment = [.. equipment.Order(StringComparer.OrdinalIgnoreCase)];
    }

    private static string Normalize(string name) => name.ToUpperInvariant();

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        var domainEvents = _domainEvents.ToArray();
        _domainEvents.Clear();
        return domainEvents;
    }
}
