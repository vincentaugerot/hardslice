# An aggregate that never changes

An aggregate that a command creates and nothing changes after, such as a trace, an entry of a log or a reading, is generated and completed as any other: the template has no other form for it.

- Keep the line `builder.Property<uint>("RowVersion").IsRowVersion();` of its mapping and `<Aggregate>ConfigurationTests` as generated. While nothing updates its rows, nothing meets the token, and it costs nothing: `xmin` is a system column, for which the migration creates no column. The token and its test of the model cover the first method that changes the aggregate later, from its first update. Say so in the comment of the token, such as `Never changed once written, so nothing meets it yet: kept so that a method added later is covered from its first update.`
- Its factory method builds it whole, with every invariant checked there: add no method that changes its state, and no setter for a test. Its unit tests cover the factory method and each value it refuses.
- The integration test of the 409 waits for that first method: it comes with the first command that changes the aggregate, as [Concurrent changes](concurrent-changes.md) says. Write none before.
- Two commands that create such aggregates at the same time each write their own row, which the token never covers. When the business allows one row per key only, such as one trace per cycle, a unique index answers the second with 409.
- Its rows removed by a retention or a purge follow [Rows deleted in bulk](rows-deleted-in-bulk.md).
