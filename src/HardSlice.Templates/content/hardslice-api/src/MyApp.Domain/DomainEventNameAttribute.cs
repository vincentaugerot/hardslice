namespace MyApp.Domain;

// The stable name of a domain event, such as "members.member-invited": the outbox stores it with each message written for an
// after-commit handler of the event, never the name of its .NET type, so renaming the type or moving it loses no pending message.
// Every event that has an after-commit handler declares one, or the application refuses to start. A name never changes once a
// message is written under it, and is never reused for another meaning: an event whose meaning or properties change takes a new
// name, as docs/deploying.md says.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class DomainEventNameAttribute : Attribute
{
    public DomainEventNameAttribute(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    public string Name { get; }
}
