# Rows deleted in bulk

A command that deletes many rows at once, such as a retention that removes what is older than a period or a purge of what was archived, deletes them with `ExecuteDeleteAsync`, without loading them: removing hundreds of thousands of aggregates through the change tracker would take minutes and gigabytes. The solution generates no helper for it: write it in the handler.

`ExecuteDeleteAsync` deletes rows, not aggregates: no method of the aggregate runs, nor its rules, nor a domain event, and no concurrency token is checked. A command that changes one of these aggregates while the purge runs either commits first, and the purge deletes the row all the same, or finds the row gone, and its save fails with 409. Delete in bulk only rows that the rule of the purge declares due, never an aggregate whose deletion is a business fact that a rule checks or that other code reacts to: that one is loaded, removed through a method of its own and records its domain event.

1. Put the rule that decides what is purged in the domain, as any rule: a method of an aggregate or a value object of the module that says which rows are due, such as the instant before which a day is kept, and that checks the counts deleted. The handler only runs the statements.
2. Delete in the transaction of the command, through `AppDbContext`: each `ExecuteDeleteAsync` runs at once in the transaction that the pipeline opened, and a rollback of the command restores every row. Never open a connection or a transaction of your own, and never delete in bulk an aggregate that the command also tracks.
3. Delete in batches whose size is a constant of the handler, such as 1,000 roots per statement, so that each statement stays well under the 30 seconds that Npgsql gives a command by default. A batch that still needs longer gets a longer timeout in that command only, `db.Database.SetCommandTimeout(...)`, as [Children written in bulk](children-written-in-bulk.md) says.
4. Delete the children of a batch first, then its roots. The foreign key of a child, generated with `OnDelete(DeleteBehavior.Cascade)`, would delete them with their root, but inside the statement of the roots, which counts only the roots: the count of the children would be lost.
5. Delete only aggregates of the module of the command. The rows of another module are deleted by that module, through one of its own commands or a reaction to a domain event, as [HS012](../../../../docs/rules/HS012.md#reading-the-aggregates-of-another-module) says.
6. Give the counts that each statement returns to the domain, which compares them with what its rule expects, such as the rows written in an archive, and throws a `DomainException` when they differ: the whole command rolls back, every deletion with it.

```csharp
// src/MyApp/Features/<Module>/PurgeReadings/PurgeReadings.cs, in the handler
// About 40 values a reading: about 40,000 rows deleted by statement.
private const int ReadingsPerBatch = 1_000;

// In Handle: ReadingPurge, an aggregate of the module, says which readings are due, then records the purge.
var purge = ReadingPurge.Start(clock.GetUtcNow(), options.Value.Retention);
var readingIds = await db.Set<Reading>()
    .Where(reading => reading.TakenAt < purge.Before)
    .Select(reading => reading.Id)
    .ToListAsync(cancellationToken);

var values = 0;
var readings = 0;
foreach (var batch in readingIds.Chunk(ReadingsPerBatch))
{
    values += await db.Set<ReadingValue>().Where(value => batch.Contains(value.ReadingId)).ExecuteDeleteAsync(cancellationToken);
    readings += await db.Set<Reading>().Where(reading => batch.Contains(reading.Id)).ExecuteDeleteAsync(cancellationToken);
}

// Throws a DomainException when the counts differ from those of its rule, which rolls every deletion back.
purge.Record(readingIds.Count, readings, values);
db.Set<ReadingPurge>().Add(purge);
```

The integration test of the command checks that the rows that the rule keeps are still there, that the rows it purges are gone, children included, and that a purge whose counts differ, or that fails partway, leaves every row.
