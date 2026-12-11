namespace MyApp.Domain.ModuleName;

#if (Singleton)
// The identifier of the aggregate AggregateName, a singleton: AggregateName.SingletonId is its only value, so it has no New. Other
// aggregates hold it, never the AggregateName itself (HS008).
public readonly record struct AggregateNameId(Guid Value)
{
#else
// The identifier of the aggregate AggregateName: other aggregates hold it, never the AggregateName itself (HS008).
public readonly record struct AggregateNameId(Guid Value)
{
    public static AggregateNameId New() => new(Guid.CreateVersion7());

#endif
    public override string ToString() => Value.ToString();
}
