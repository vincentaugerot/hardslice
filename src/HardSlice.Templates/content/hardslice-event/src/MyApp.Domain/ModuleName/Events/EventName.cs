namespace MyApp.Domain.ModuleName.Events;

// A fact that an aggregate of module ModuleName records, named in the past tense (HS019) and immutable (HS009). Replace Id with
// the values of the fact, such as the identifier of the aggregate that raised it: its handlers read nothing else.
#if (AfterCommit)
// Its stable name is the one that each outbox message of the event stores: it never changes once a message is written under it.
// Renaming or moving the type changes nothing, a new property needs a default value, and a property renamed or retyped, or a new
// meaning, needs a new event under a new name, as docs/deploying.md says. Carry a secret, such as a token, only when the effect
// that reads it needs it: the outbox keeps it until the publication of the message.
[DomainStableNameAttribute("EventStableName")]
#endif
public sealed record EventName(Guid Id) : IDomainEvent;
