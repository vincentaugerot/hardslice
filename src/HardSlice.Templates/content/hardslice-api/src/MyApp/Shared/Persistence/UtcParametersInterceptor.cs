using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MyApp.Shared.Persistence;

// Sends every DateTimeOffset to PostgreSQL in UTC, whatever its offset: 'timestamp with time zone' stores an instant, not an offset,
// and Npgsql refuses any other one with an exception, a 500 for a client that sends 2026-12-01T10:00:00+01:00. The instant does
// not change. It covers what the aggregates store, the filters of the queries and the parameters of raw SQL, so that no handler
// converts a date itself.
internal sealed class UtcParametersInterceptor : DbCommandInterceptor
{
    public override DbCommand CommandInitialized(CommandEndEventData eventData, DbCommand result)
    {
        foreach (DbParameter parameter in result.Parameters)
        {
            if (parameter.Value is DateTimeOffset instant && instant.Offset != TimeSpan.Zero)
                parameter.Value = instant.ToUniversalTime();
        }

        return result;
    }
}
