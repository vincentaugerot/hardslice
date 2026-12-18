# Saving before the commit

A handler saves before the commit only in the cases that this skill and `add-slice` name: to translate a database error into an exception of the domain, to save a root before its children written in bulk, or to let a part of a task read what the part before wrote (`add-module`). `await db.SaveChangesAsync(cancellationToken)` then writes in the transaction of the command, which still commits or rolls back everything.

- The aggregates that the save adds or changes stay tracked, with their domain events, which the pipeline publishes before the commit.
- EF Core stops tracking the aggregates that the save deletes. Their domain events, such as the one that a method of the aggregate raised before its removal, are taken by `DomainEventPublisher` just before the save and published with the others, in the order of the aggregates, before the commit: a removal through a method of the aggregate keeps its event, saved early or not.
- A query after the save reads what it wrote, and no longer finds what it deleted. A rollback of the command still undoes everything, the save included.
