namespace MyApp.Domain.ModuleName;

// AggregateName is a singleton, one row for the whole application: its factory method gives it SingletonId, so that two first saves
// at the same time break the primary key of its table, a conflict answered with 409, instead of storing two rows. dotnet new
// hardslice-query and hardslice-command find this file: a query of AggregateName reads its row without identifier, or its values by
// default until its first save, and a command with --aggregate AggregateName changes it without identifier.
public sealed partial class AggregateName
{
    public static readonly AggregateNameId SingletonId = new(new Guid("SingletonIdValue"));
}
