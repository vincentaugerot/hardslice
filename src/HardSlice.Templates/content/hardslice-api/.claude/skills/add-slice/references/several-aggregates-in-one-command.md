# Several aggregates in one command

A command may create or change several aggregates of its own module in its transaction when they must commit together or not at all, such as the trace of a collection created with the merge it describes: the handler adds or changes each one through `AppDbContext`, and the pipeline saves and commits them together. Each change still goes through a method or a factory of its aggregate.

Prefer a domain event and its reaction when the second change is a consequence that another use case owns, such as a change of another module, or one that the first change does not need to describe itself: the aggregate records the fact, and `add-domain-event` gives the reaction its slice. The reaction still runs in the transaction of the command, before its commit, so its failure rolls the command back too. A change that must be able to fail alone, or happen later, has no mechanism in this solution yet, except an external effect, such as an e-mail, which an after-commit handler produces once the command has committed (`add-domain-event`): stop and tell the user instead of writing it with a transaction of its own.

An aggregate of another module is never written by the command, neither added nor changed: its module writes it, through one of its own commands or a reaction to a domain event, as `docs/rules/HS012.md` says.
