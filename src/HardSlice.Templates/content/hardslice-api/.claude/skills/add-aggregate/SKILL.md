---
name: add-aggregate
description: Adds an aggregate to a module of this HardSlice solution with dotnet new hardslice-aggregate, a child entity of an aggregate with dotnet new hardslice-entity, or a value object of a module with dotnet new hardslice-value-object, gives it its state, its invariants and their unit tests, maps it and adds its migration, then runs the check. Use when asked to add an aggregate, an entity, a business object or a table that slices will create, change or read, such as a Product in a Catalog module, its parts, such as the lines of an order, or children written in bulk. Also use when a mapping changes a table that already holds rows, when an entity stores its state in another shape than the one it shows, in private fields, or a value object in the columns of its row, with their index, when two commands change the same aggregate at once, for a rule over several aggregates, a save before the commit, an aggregate never changed, such as a trace, rows deleted in bulk, and for an enum, a domain service or periods of effect.
---

# Add an aggregate

An aggregate is the root of a consistency boundary in `src/MyApp.Domain/<Module>/`: it holds the business rules of its state, which changes only through its methods. The template creates the aggregate, its identifier `<Aggregate>Id`, its EF Core mapping in `src/MyApp/Features/<Module>/<Aggregate>Configuration.cs`, its unit tests in `tests/MyApp.Tests/Domain/<Module>/` and the integration test of its concurrency token in `tests/MyApp.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`: never write that structure by hand.

A child entity has an identity of its own but belongs to one aggregate, such as the lines of an order: `dotnet new hardslice-entity` generates it, its identifier, its mapping and its unit tests, as [Child entities](#child-entities) says.

Run every command from the root of the solution, the folder of `MyApp.slnx`. If the solution was never built, run `dotnet build` first: the template reads the web project.

## Steps

1. The module must exist: `src/MyApp/Features/<Module>/<Module>Module.cs`. If it does not, use the `add-module` skill first.
2. List the state of the aggregate and its invariants: the rules that every instance must respect, such as a required name or a positive price. A value with its own rules, such as a period or an amount, becomes a value object of the module, a `record` that checks them when it is built, generated as [Value objects](#value-objects) says. A part with an identity of its own becomes a child entity, generated once the root exists. Another aggregate is held by its identifier only, `CategoryId CategoryId` and never `Category Category`.
3. Generate it, with `--table <Table>` only when the table is not the name of the aggregate followed by `s`:

   ```text
   dotnet new hardslice-aggregate --project src/MyApp/MyApp.csproj --module <Module> --name <Aggregate>
   ```

   Add `--singleton` for one row in the whole application, such as the settings of the company, read without identifier and created at its first save: its identifier is the constant `<Aggregate>.SingletonId`, in `<Aggregate>.Singleton.cs`, which `Create` gives, and its configuration tests check that two first saves at the same time store one row. Its queries and commands find it by that file and need no identifier, as the `add-slice` skill says.

   If the template refuses, read its message, fix the argument and run it again: a refusal prints `created successfully` first, then fails with exit code 105 and creates nothing. It refuses, among others, a name that a module, a namespace or a common type already has, such as `Rooms` or `Task`: name the aggregate after one instance, such as `Room` or `WorkItem`.
4. Complete the aggregate in `src/MyApp.Domain/<Module>/<Aggregate>.cs`:
   - rename the factory method `Create` after the business fact, such as `Register` or `Open`, and take the state of the new aggregate as parameters;
   - throw a `DomainException` for each invariant they break, answered with 400, or a `ConflictException` for a rule that the current state breaks, answered with 409;
   - keep every property without public setter nor `init` accessor: add a method for each change of state, which checks the same invariants;
   - an instant comes as a parameter, never from the system clock.
5. Replace the `TODO(hardslice):` marker of `tests/MyApp.Tests/Domain/<Module>/<Aggregate>Tests.cs` with real assertions: the state given by the factory method, then one test per invariant it refuses (`Should.Throw<DomainException>`), and the same for each method you added.
6. Map the state in `src/MyApp/Features/<Module>/<Aggregate>Configuration.cs`, in fluent API: column types, lengths and required values that match the invariants. A state that the table stores in another shape than the one the aggregate shows lives in private fields, as [Mapping private fields](#mapping-private-fields) says. Keep the line `builder.Property<uint>("RowVersion").IsRowVersion();`: it is the concurrency token of the aggregate, as [Concurrent changes](#concurrent-changes) says, and `<Aggregate>ConfigurationTests` fails without it. `RowVersion` is the name of the token: a business version of the aggregate takes another name, such as `Revision`. Name every public property of the aggregate in the mapping: EF Core maps by itself a property with a setter, but a property without setter only once the mapping names it, and `<Aggregate>ConfigurationTests` fails on a property it does not map. A property that the table does not store, such as a value computed from the others, is ignored with `builder.Ignore` and listed in `NotStored` of that test. The test passes as generated: add the integration tests of the mapping next to it. `AppDbContext` applies the mapping by itself: there is nothing to register. Never add EF Core attributes or references to the domain.
7. Add the migration that the template printed, once the mapping is complete:

   ```text
   dotnet tool restore
   dotnet ef migrations add Add<Table> --project src/MyApp --output-dir Shared/Persistence/Migrations
   ```

   Read the generated migration: it must create the table of the aggregate and nothing else. Its column `xmin` is the concurrency token, which Npgsql never creates: PostgreSQL gives that system column to every table, and the migration only records the token in the model snapshot. A change of a table that already holds rows follows [Changing the shape of stored rows](#changing-the-shape-of-stored-rows). A constraint EF Core cannot model goes in it through `migrationBuilder.Sql`. If you change the mapping again before committing, remove the migration with `dotnet ef migrations remove --project src/MyApp` and add it again; never edit a migration that may already be applied.
8. Add the aggregate to the entry of its module in the "Modules and slices" map of `AGENTS.md`, as `Mapping: <Aggregate>Configuration`.
9. Run the check, and fix the code until it exits 0:

   ```text
   bash scripts/check.sh --changed     # macOS, Linux, Git Bash
   pwsh scripts/check.ps1 --changed    # Windows, PowerShell
   ```

   It runs the integration tests that your change concerns, as [Verify](../../../AGENTS.md#verify) says: the full check runs in CI, and before the commit once the pre-commit hook is on.

10. Continue with the `add-slice` skill for each use case that creates, changes or reads the aggregate.

## Child entities

1. The aggregate must exist, with its mapping `src/MyApp/Features/<Module>/<Aggregate>Configuration.cs`. If it does not, generate it first as above.
2. Choose how the child is tied to its root:
   - held by its root, the default: the root holds its children in a collection, loads and saves them with itself, and checks the rules of the whole aggregate, such as a maximum number of lines. Choose it while a root holds a bounded number of children;
   - holding the identifier of its root, with `--link id`: the form of a collection too large to load with its root, such as millions of rows. The root holds nothing of it, a command writes the children of one root apart from it, and a query reads them by the identifier of the root. HS008 then knows no owner for the child and reports nothing on it: hold any other aggregate by its identifier all the same.
3. Generate it, with `--table <Table>` only when the table is not the name of the child followed by `s`. A child held by its root gives the same name to the collection of the root:

   ```text
   dotnet new hardslice-entity --project src/MyApp/MyApp.csproj --module <Module> --aggregate <Aggregate> --name <Entity>
   dotnet new hardslice-entity --project src/MyApp/MyApp.csproj --module <Module> --aggregate <Aggregate> --name <Entity> --link id
   ```

   It refuses an unknown module or aggregate, and a name that the module already maps. The mapping of the child, `<Entity>Configuration.cs`, lives next to the mapping of its root, one file per entity. The identifier of the root is stored through `<Aggregate>IdConverter`, a `ValueConverter` in the same folder that the first child creates and the next ones reuse: the mapping of the root may use it too, with `HasConversion<<Aggregate>IdConverter>()`. Never write a second converter for the same identifier.
4. For a child held by its root, add to the root the private list and its read-only view that the template prints, under these names: until the root declares them, EF Core cannot build the model and the check fails. Then add a method of the root for each change of the collection, such as `AddLine`, which builds the child with its factory method and checks the rules of the whole aggregate, and test these methods in the tests of the root. Never add, change nor remove a child from outside its root.
5. Complete the child as steps 4 to 6 complete a root: its factory method named after the business fact, its rules, the `TODO(hardslice):` marker of `tests/MyApp.Tests/Domain/<Module>/<Entity>Tests.cs`, and the mapping of its state.
6. Add the migration that the template printed, as step 7 says: it must create the table of the child, with its foreign key to the table of the root, and nothing else. Add the mapping of the child to the entry of its module in `AGENTS.md`, then run the check.

## Value objects

A value object holds values that belong together and the rules on them, without an identity of its own, such as a period, an amount, a week or the counts of a set of trips. A rule computed from values, such as a rate, a share or the order of a ranking, is a property or a method of a value object, never a computation of a handler or a query.

1. The module must exist. List the values of the value object, then generate it in its domain with them:

   ```text
   dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields <Name>:<Type>[,<Name>:<Type>...]
   ```

   Each field is a parameter of the constructor and a property without setter: a base type (`string`, `bool`, `int`, `long`, `decimal`, `double`, `Guid`, `DateOnly`, `TimeOnly`, `DateTimeOffset`) or a type of the domain, such as another value object or an enum, followed by `?` when the value is optional, such as `--fields Level:InterpretationLevel,Justification:string,Note:string?`. A type followed by `[]` is a list of it, such as `Tiers:CreditRateTier[]`, without `?` after it: an empty list says the absence, and only a type of the domain takes `?` before it, for a list that may hold a missing value (`Steps:ComputationStep?[]`). A type of the domain of another module is prefixed with that module, such as `Ceiling:Taxation.Money` or `Steps:Taxation.ComputationStep[]`: the value object and its tests then take the `using` of that module. Without `--fields`, it holds `Value:decimal`. It refuses an unknown module, a name that the domain of the module or its tests already have, that of an aggregate, an entity, an identifier or another value object, a field that the record cannot hold, and a type of the domain whose file does not exist yet: write or generate each type that a field holds first. Add `--stored` for a value object that an entity holds in the columns of its row, as [A value object stored in the row of its entity](#a-value-object-stored-in-the-row-of-its-entity) shows: its constructor is private, for EF Core, which reads a stored row through it as it is, and its static factory method `Of` trims each `string`, reads a blank optional `string` as none and checks the rules, so that a rule hardened later never refuses a row already stored. Its tests build it through `Of`. A rule of format that the validator of a slice also checks, to name the field it refuses, such as an e-mail address, is a public static predicate of the value object, such as `IsEmail`, that `Of` calls.
2. Complete `src/MyApp.Domain/<Module>/<Name>.cs`, a `sealed record`: a required `string` is already refused when it is blank, a list when it is missing or holds a missing value, a required field of a type of the domain when it is missing, and a field of an enumeration, optional or not, when it holds a value that the enumeration does not define (`Enum.IsDefined`), each with its test. A list may be empty: a rule such as at least one element or their order goes where the marker is. Replace the marker `TODO(hardslice):` with the rules that the types do not say, each throwing a `DomainException`, such as a positive amount or an order between two dates, or remove it when there are none. Add each rule computed from the values as a property or a method.
3. Complete `tests/MyApp.Tests/Domain/<Module>/<Name>Tests.cs`: give each field of a type of the domain a valid value where its `TODO(hardslice):` marker throws, or in the class of samples of the module with `--samples`, as [Value objects that compose each other](#value-objects-that-compose-each-other) says, then add one test per rule that the constructor refuses (`Should.Throw<DomainException>`, with `Create(...)` and the valid value of each other field) and one per computed rule. The generated tests compile as generated, so that tests written first, such as reference cases, run beside them: give the value object its fields at the generation, and change its tests in the same edit when its fields change afterwards. A record compares a list by reference: for a field such as `Citations:Citation[]`, held as `IReadOnlyList<Citation> Citations`, the template writes the `Equals` and `GetHashCode` that compare its elements, which the test of equality proves with two values built from equal but distinct lists. A list added by hand afterwards needs the same, with each other field:

   ```csharp
   public bool Equals(CitedValue? other) =>
       other is not null
       && Equals(Amount, other.Amount)
       && Citations.SequenceEqual(other.Citations);

   public override int GetHashCode()
   {
       var hash = new HashCode();
       hash.Add(Amount);
       foreach (var item in Citations)
           hash.Add(item);
       return hash.ToHashCode();
   }
   ```

4. An aggregate or a child entity holds it as a property, which a method replaces whole, and its mapping stores it in the columns of its row, as [A value object stored in the row of its entity](#a-value-object-stored-in-the-row-of-its-entity) says, then a migration. A value object that a method or a query computes and returns, such as the rate of a set of rows, needs no mapping. Then run the check.

### A field added to an existing value object

No template changes the fields of a value object that exists. Before any edit of its own, delete its file and its test file, then generate it again with every field. Once it holds rules, methods or callers, add the field by hand, in one edit:

- its parameter and its property, after the others: an optional last parameter with its default, such as `Workplace? workplace = null`, when its callers must keep their call, or a required one when each of them must give it;
- its rule in the constructor, such as `Enum.IsDefined` for an enumeration, each throwing a `DomainException`;
- in its tests, the field in `Create(...)` with a valid value, one test per value that the rule refuses, and one of the default when the parameter is optional.

The equality of the record takes a field of a base type or of the domain by itself. A list field changes `Equals` and `GetHashCode` too, as step 3 shows. A value object stored in the row of its entity gains a column, and a migration.

### Value objects that compose each other

When the value objects of a module hold each other, such as the spending of a quintile that the parameters of a year hold, their valid values must agree for the rules between them to pass: give the tests of the module one class of samples that they all read, rather than a sample in each test file. Pass the same `--samples <Module>Samples` to the generation of each of them:

```text
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields Index:PriceIndex,Spending:CategorySpending[] --samples <Module>Samples
```

The valid value of each field of a type of the domain then calls the method of the class named after its type, such as `ValidIndex => <Module>Samples.PriceIndex()`, and that of a list of it a list of that value, `[<Module>Samples.CategorySpending()]`. The valid value of a base type does not change. The class is `tests/MyApp.Tests/Domain/<Module>/<Module>Samples.cs`, an `internal static class` beside the tests of the domain of the module, with one method per type of the domain, `public static PriceIndex PriceIndex()`, which builds a new value at each call. The first generation creates it, with a `TODO(hardslice):` marker in each method. A later one leaves it as it is and prints the methods to add among those that its fields need, since the template cannot read the class: its tests build once they are added. Write the samples on round figures, and compute by hand in a comment of the class what their rules give, so that each expected value of a test can be checked. A test that needs another value builds it from the samples, or from a method with parameters added to the class by hand, such as `Quintile(int rank)`.

## Enumerations of the domain

An enumeration of the domain, such as the level of a source or the status of an order, is written by hand in a file of its own, `src/MyApp.Domain/<Module>/<Name>.cs`, next to the value objects of its module, before the value objects that hold it: the templates know the types of a module by their file names, and `hardslice-value-object` takes a type of the domain without tests of its own, other than an identifier, as an enumeration. Give each member an explicit value starting at 1, so that `default`, 0, is never a valid member:

```csharp
public enum InterpretationLevel
{
    Literal = 1,
    Derived = 2,
    Estimated = 3,
}
```

A value object or an entity that holds one refuses a value that it does not define, cast from a number such as `(InterpretationLevel)7`, with `Enum.IsDefined` and a `DomainException`, and its test builds it with that value. `hardslice-value-object` writes both for a field of an enumeration, its test with `(InterpretationLevel)(-1)`: write them by hand in an entity, or for a field added later. An enumeration implements no contract: no rule gives it a role (HS901).

## A computation that composes several value objects

A rule that one value object owns is its property or its method. A computation that composes the results of several value objects, none of which owns it, such as an income tax computed from a schedule of brackets, a basic amount and the contributions of a payroll, is a domain service: a `static class` of `src/MyApp.Domain/<Module>/`, named after what it computes, whose methods take the value objects and return a value object. It is pure: it receives every value, the date included, and reads no store, no clock and no configuration. Its unit tests sit at `tests/MyApp.Tests/Domain/<Module>/<Name>Tests.cs`, one per case of the computation. No template generates it: write it by hand, with its tests.

The records of its work, such as the state of an iteration over the pays of a year, are `private` records nested in the class that uses them: no other type reads them, and no rule gives them a role (HS901). What it returns is a value object of the module, generated.

A computation that holds values that never change between its calls, such as the parameters of a year that each comparison of a household reads, is a stateless service instead: a `sealed class` of `src/MyApp.Domain/<Module>/` with `readonly` fields only, built once when the application starts by a service of the public contract of its module, registered with `AddSingletonBuiltAtStart` (`add-module`), and whose methods take what the request gives, such as a household and a date, and return a value object. Its constructor takes one value object of parameters per module that it composes, such as `BenefitsParameters` for the benefits of a year, generated with `--fields`, never the dozens of values that these parameters hold. A new part of the computation then adds a field to the value object of its module, or one value object more, and the constructor, its callers and its tests keep their shape. It reads no store, no clock and no configuration either, its records of work stay private to it, and its unit tests build it from the value objects of a small year of the test, one test per case of the computation:

```csharp
// src/MyApp.Domain/Comparison/HouseholdBudget.cs
namespace MyApp.Domain.Comparison;

// The comparison of a household for one year, built once at start by ComparisonReference: one value object of parameters per module.
public sealed class HouseholdBudget
{
    private readonly TaxationParameters _taxation;
    private readonly ChildcareParameters _childcare;
    private readonly BenefitsParameters _benefits;

    public HouseholdBudget(TaxationParameters taxation, ChildcareParameters childcare, BenefitsParameters benefits)
    {
        _taxation = taxation;
        _childcare = childcare;
        _benefits = benefits;
    }

    public ComparisonResult Compare(Household household, DateOnly today)
    {
        // One private method per part: the taxes of each adult, then the childcare and the benefits, which take their results.
    }

    // What the couple reads of each adult: a record of work, private to the service.
    private sealed record AdultFigures(Money NetIncome, ComputationTrace Trace);
}
```

A module may give values beside its parameters that only the service that composes needs, such as the citations of each value, which the contract of `Sources` reads while the domain of `Taxation` never references `Sources`. Never add them to the value object of parameters of that module, whose domain would then depend on another module for a concern of the composition, nor pass them as one more parameter per module: they go in one value object of the module that composes per module composed, which holds the parameters of that module and those values, such as `CitedTaxation` in `Comparison`:

```text
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Comparison --name CitedTaxation --fields Parameters:Taxation.TaxationParameters,OntarioValues:Sources.CitedValue[],QuebecValues:Sources.CitedValue[]
```

The constructor of the service then takes `CitedTaxation`, `CitedChildcare` and `CitedBenefits`, one per module still, and a module that gives no such values keeps its value object of parameters. A list of these values that the computation cannot read empty refuses its empty list where the marker is, with its test: an empty list is valid as generated. Values among which the computation chooses, such as those of the quintile of income of a household, each carry what they belong to, in a value object of their own, such as `--fields Quintile:int?,Value:Sources.CitedValue`, whose method says whether the computation reads it, and the value object of the module holds their list.

The template writes the constructor of a value object, and the `Create(...)` of its tests, on one line. When the header of a constructor or of a method passes 120 characters, such as a value object of a dozen fields or a service that composes four modules, write one parameter per line, indented once, the closing parenthesis after the last, in the same edit as its rules:

```csharp
public HouseholdBudget(
    CitedTaxation taxation,
    CitedChildcare childcare,
    CitedBenefits benefits,
    CitedTransportation transportation)
```

A value object that several computations hold may carry the steps of the trace that the response shows, such as the line and the label of the form that gives each amount, beside the amounts: the holder that builds it is the one that knows which form gives the amount, so a computation that reads it never repeats the choice of the situation to trace it again. These texts are values of the domain, as its amounts are, and the handler maps them to its DTO without writing any of its own. A value object of amounts alone fits when no response shows where they come from.

Two value objects that compute the same way with other values, such as two pension plans with their own rates and maximums, share the computation instead of repeating it:

- a value object that both hold, such as a `ContributionSchedule` of a maximum, an exemption and rates, whose method computes the contribution, while each plan keeps its own values, names and messages;
- or a domain service that both call, when the computation composes more than one value object.

Never a base record that both derive from: the value objects are `sealed`, and their equality compares their own values only.

### Values that change on a date within a year

A tariff whose prices change during the year, such as the three periods of a rate of electricity, or a tax whose rate changes on July 15, is a list whose elements each hold their period of effect and their values, never one field per date nor one value object per period:

```text
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Housing --name EffectivePeriod --fields From:DateOnly,Until:DateOnly
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Housing --name ElectricityPeriod --fields Period:EffectivePeriod,PricePerKilowattHour:decimal
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Housing --name ElectricityTariff --fields Periods:ElectricityPeriod[]
```

- The period of effect is a value object of its own, held by each element: its first and its last day, both included, whose constructor refuses an end before the start. A source that gives a period by months, such as from September to August, is read as the first day of its first month and the last day of its last one, so that one type holds every grain. The other tariffs of the domain hold the same type, from its module, such as `Housing.EffectivePeriod` (see [A value object that several modules use](#a-value-object-that-several-modules-use)), never one period per module or per grain. A reader shared by the modules of a store reads it once, next to the store (`add-module`).
- The rules of the sequence belong to the list, checked in the constructor of the value object that holds it: each period starts on the day after the end of the previous one, so that a period by months starts in the month that follows the previous one, without gap nor overlap, each breach throwing a `DomainException`. Write them once, as a static method of the period that each holder calls with the period of each of its elements, such as `EffectivePeriod.CheckSequence(periods.Select(element => element.Period))`.
- The coverage of the year is checked by whoever knows the year, such as the parameters of a year that hold the tariff, through a static method of the period, such as `EffectivePeriod.CheckCovers(periods, year)`: the tariff alone does not know which year it must cover. The translation of the file that gives the tariff may check it too, to name the path at fault.
- A computation reads the element of a date with a method of the list, such as `PriceOn(DateOnly date)` of the tariff, or the days of each period in the year with a method of the period, never by an index in the list.

Their tests refuse a period that ends before it starts, a gap and an overlap between two periods, and a year that the list leaves uncovered, and read the value on the last day of a period and on the first day of the next. A value object whose list of periods is generated with `--fields` keeps its generated refusals of a missing list and of a missing element.

## A value object that several modules use

The domain belongs to no module (HS012): every module may use any type of `src/MyApp.Domain/`. A value object that several modules use, such as an amount of money or a rate, is generated in the module that owns its concept, the one whose rules it carries, and the other modules use it from its namespace, `MyApp.Domain.<Module>`. When none owns it more than the others, it stays in the first module that needed it: moving it later is a rename of its namespace, without a rule to change. A value object of another module that holds it names it with its module in `--fields`, such as `Ceiling:Taxation.Money`, and its file and its tests take `using MyApp.Domain.Taxation;`.

## Concurrent changes

Two commands that change the same aggregate at the same time, from two requests, a recurring command and its endpoint, or two instances of the application, each load it, change their copy and save it. Without a check, the last commit overwrites the first without error. The concurrency token of the mapping is that check:

- `builder.Property<uint>("RowVersion").IsRowVersion();`, generated in `<Aggregate>Configuration.cs`, maps a shadow property on `xmin`, the system column that PostgreSQL changes at each update of a row. The domain knows nothing of it. EF Core updates the row of the root only while its `xmin` is the one it loaded: a command that changes an aggregate that another request changed since it loaded it saves nothing, and `TransactionBehavior` turns the `DbUpdateConcurrencyException` into a `ConflictException`, answered with 409, after rolling the whole command back. The caller reads the aggregate again and retries, and a recurring command retries at its next cycle, or at its next retry when its schedule has some.
- The token of the root covers its children held in its collection. A command that adds or changes only a child leaves the row of the root as it is, and EF Core would check no token: `AppDbContext` saves the tracked root of each child added, changed or removed, so that two commands that each add a line to the same order, each checking a maximum of lines, never both commit. The root must be loaded with its children, as a change of a child always is, through a method of the root. It also needs a column of its own besides its identifier: EF Core sends no update for a row without one, and the save of a root whose only state is its children fails with `The children of the aggregate <Aggregate> changed, but its mapping has no column besides its key and its concurrency token` until its mapping holds a state of the root.
- Children that hold the identifier of their root (`--link id`), and those written in bulk, are written apart from the root, which they leave as it is: its token does not cover them.
- The token never covers a creation: two commands that create the same aggregate rely on its unique index and the 409 of its violation. A merge that must never fail, such as a collection that enriches what a concurrent run stored and would lose its work on a 409, takes a transaction lock instead. `add-slice` details both.
- An aggregate mapped before its token, by hand or by an earlier template, gets the line `builder.Property<uint>("RowVersion").IsRowVersion();` in its mapping, then a migration of its own, `dotnet ef migrations add Add<Aggregate>ConcurrencyToken --project src/MyApp --output-dir Shared/Persistence/Migrations`. Its `AddColumn` of `xmin` creates nothing either: write above it the comment `// xmin is a system column of every PostgreSQL table: Npgsql generates no SQL for it, and this migration only records the concurrency token of <Aggregate>Configuration in the model.`, and add no SQL. Then add the test that the template generates for a new aggregate, in `tests/MyApp.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`, next to the other tests of its mapping, in a class that receives `PostgresDatabase database` and uses `Microsoft.EntityFrameworkCore`:

  ```csharp
  // The concurrency token of <Aggregate>Configuration, read from the model of AppDbContext.
  [Fact]
  public async Task Maps_the_RowVersion_of_<Aggregate>_on_xmin_as_its_concurrency_token()
  {
      await using var db = database.CreateDbContext();

      var version = db.Model.FindEntityType(typeof(<Aggregate>))?.FindProperty("RowVersion");

      version.ShouldNotBeNull("<Aggregate>Configuration maps no concurrency token: keep builder.Property<uint>(\"RowVersion\").IsRowVersion();.");
      version.IsShadowProperty().ShouldBeTrue(
          "<Aggregate> declares a property RowVersion, which takes the place of the concurrency token: rename it after its business meaning, such as Revision.");
      version.ClrType.ShouldBe(typeof(uint));
      version.IsConcurrencyToken.ShouldBeTrue();
      version.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
      version.GetColumnName().ShouldBe("xmin");
  }
  ```

The test of the model proves that the token is mapped: a migration that records its removal leaves the other tests green, those of the 409 aside, and this one fails. The integration test of the 409 comes with the first command that changes the aggregate, as `add-slice` says: it lets two commands load the aggregate before either saves, then asserts that one commits and the other throws `ConflictException`, the first one held before its commit by `app.HoldBeforeCommit<TCommand>()`.

## An invariant over several aggregates

A rule that holds over several aggregates of a module, such as a team that always keeps an active manager, belongs to no single aggregate, and the concurrency token of one row does not protect it: two commands that each deactivate one of the last two managers each count two, each change a different row, and both commit. The team is left without a manager.

1. The domain still decides. The method of the aggregate receives what it needs of the others as a parameter, such as `member.Deactivate(at, activeManagers)`, which throws a `ConflictException` when the member is the last active manager. Its unit tests pass each count.
2. The handler, or the service of the contract that the slices of the rule share (`add-slice`), takes a transaction lock before it counts, `await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ManagersLock})", cancellationToken);`, with a `long` constant for the rule, released by the commit or the rollback of the command. Then it counts, loads the aggregate and calls its method. Every command that can break the rule takes the same lock before its read: they run one after the other, and the second counts what the first committed. A rule that holds per group, such as per team, locks the group alone, `pg_advisory_xact_lock({ManagersLockClass}, hashtext({teamId.ToString()}))` with an `int` constant: the commands of other teams never wait.
3. Its integration test holds the first command before its commit, sends the second without awaiting it, waits until PostgreSQL shows the second waiting on the lock with `app.WaitUntilAdvisoryLockAwaitedAsync(key)`, or `app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass)` for a lock per group, then releases the first and asserts that one commits and the other answers 409. A test that sends several commands behind the first passes their number, such as `waiting: 2`, after the cancellation token: without it, the wait returns at the first of them, and nothing proves that the others met the lock. Without the lock, the second never waits, the wait fails after 30 seconds, and the test with it:

```csharp
// tests/MyApp.IntegrationTests/Features/<Module>/DeactivateMember/DeactivateMemberTests.cs, a test of the class that receives PostgresDatabase database
[Fact]
public async Task Keeps_an_active_manager_when_the_last_two_deactivate_each_other_at_the_same_time()
{
    var (first, second) = await TeamScenario.TwoActiveManagersAsync(database);
    await using var app = new AppFactory(database);
    using var hold = app.HoldBeforeCommit<DeactivateMemberCommand>();
    var client = await app.CreateAuthorizedClientAsync(Policies.Manager);

    var held = client.PutAsync($"{TeamModule.Route}/members/{first}/deactivation", null, TestContext.Current.CancellationToken);
    await hold.WaitUntilHeldAsync(TestContext.Current.CancellationToken);
    var waiting = client.PutAsync($"{TeamModule.Route}/members/{second}/deactivation", null, TestContext.Current.CancellationToken);
    await app.WaitUntilAdvisoryLockAwaitedAsync(DeactivateMemberHandler.ManagersLock, TestContext.Current.CancellationToken);
    hold.Release();

    (await held).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await waiting).StatusCode.ShouldBe(HttpStatusCode.Conflict);
}
```

The lock serializes only the commands that take it: a command that changes one of these aggregates without touching the rule, such as the name of a member, takes none, and its concurrency token still answers 409 to a concurrent change of the same row.

## An aggregate that never changes

An aggregate that a command creates and nothing changes after, such as a trace, an entry of a log or a reading, is generated and completed as any other: the template has no other form for it.

- Keep the line `builder.Property<uint>("RowVersion").IsRowVersion();` of its mapping and `<Aggregate>ConfigurationTests` as generated. While nothing updates its rows, nothing meets the token, and it costs nothing: `xmin` is a system column, for which the migration creates no column. The token and its test of the model cover the first method that changes the aggregate later, from its first update. Say so in the comment of the token, such as `Never changed once written, so nothing meets it yet: kept so that a method added later is covered from its first update.`
- Its factory method builds it whole, with every invariant checked there: add no method that changes its state, and no setter for a test. Its unit tests cover the factory method and each value it refuses.
- The integration test of the 409 waits for that first method: it comes with the first command that changes the aggregate, as [Concurrent changes](#concurrent-changes) says. Write none before.
- Two commands that create such aggregates at the same time each write their own row, which the token never covers. When the business allows one row per key only, such as one trace per cycle, a unique index answers the second with 409.
- Its rows removed by a retention or a purge follow [Rows deleted in bulk](#rows-deleted-in-bulk).

## Children written in bulk

A command that writes many children of one root at once, such as the millions of rows of an import, may write them outside the change tracker, which would take minutes and gigabytes to save them. These children hold the identifier of their root (`--link id`). The solution generates no helper for it: write it in the handler, or in `src/MyApp/Shared/Persistence/` once several slices need it, with no module type in it.

1. Build each child with its factory method, as any child, so that its rules hold.
2. Add the root, then save it early, before the first child: `db.Set<<Aggregate>>().Add(root);`, then `await db.SaveChangesAsync(cancellationToken);`. The save runs in the transaction of the command, which still commits or rolls back everything. The root stays tracked: the pipeline still publishes its domain events, then saves what changed after and commits.
3. Write the children after that save, through the connection of `AppDbContext`, which already holds the transaction of the command, such as a binary `COPY` from `((NpgsqlConnection)db.Database.GetDbConnection()).BeginBinaryImportAsync(...)`. Never open a connection or a transaction of your own: the rows would outlive a rollback of the command. Write the table and the columns that the mapping declares, each value as its column stores it, through the converter of the mapping for a typed identifier, such as `<Aggregate>IdConverter`. Nothing is tracked, generated nor published for these rows: no default value of the mapping, no domain event.
4. Keep the foreign key to the root immediate, as the migration of the child creates it: PostgreSQL checks each row as it is written, against the root saved before. Never make it `DEFERRABLE INITIALLY DEFERRED` nor remove it to write the children first: a deferred key is checked row by row at the commit, which then takes minutes and outlasts its timeout.
5. A write that takes longer than the 30 seconds that Npgsql gives a command by default gets a longer timeout in that command only: the `Timeout` of the importer for a `COPY`, `db.Database.SetCommandTimeout(...)` for the SQL that EF Core sends. Never raise it in the connection string, which would change it for every request.
6. The integration test of the command reads the children back from the database, and checks that a command that fails partway, such as on an invalid row of its source, leaves neither the root nor any child.

## Saving before the commit

A handler saves before the commit only in the cases that this skill and `add-slice` name: to translate a database error into an exception of the domain, to save a root before its children written in bulk, or to let a part of a task read what the part before wrote (`add-module`). `await db.SaveChangesAsync(cancellationToken)` then writes in the transaction of the command, which still commits or rolls back everything.

- The aggregates that the save adds or changes stay tracked, with their domain events, which the pipeline publishes before the commit.
- EF Core stops tracking the aggregates that the save deletes. Their domain events, such as the one that a method of the aggregate raised before its removal, are taken by `DomainEventPublisher` just before the save and published with the others, in the order of the aggregates, before the commit: a removal through a method of the aggregate keeps its event, saved early or not.
- A query after the save reads what it wrote, and no longer finds what it deleted. A rollback of the command still undoes everything, the save included.

## Rows deleted in bulk

A command that deletes many rows at once, such as a retention that removes what is older than a period or a purge of what was archived, deletes them with `ExecuteDeleteAsync`, without loading them: removing hundreds of thousands of aggregates through the change tracker would take minutes and gigabytes. The solution generates no helper for it: write it in the handler.

`ExecuteDeleteAsync` deletes rows, not aggregates: no method of the aggregate runs, nor its rules, nor a domain event, and no concurrency token is checked. A command that changes one of these aggregates while the purge runs either commits first, and the purge deletes the row all the same, or finds the row gone, and its save fails with 409. Delete in bulk only rows that the rule of the purge declares due, never an aggregate whose deletion is a business fact that a rule checks or that other code reacts to: that one is loaded, removed through a method of its own and records its domain event.

1. Put the rule that decides what is purged in the domain, as any rule: a method of an aggregate or a value object of the module that says which rows are due, such as the instant before which a day is kept, and that checks the counts deleted. The handler only runs the statements.
2. Delete in the transaction of the command, through `AppDbContext`: each `ExecuteDeleteAsync` runs at once in the transaction that the pipeline opened, and a rollback of the command restores every row. Never open a connection or a transaction of your own, and never delete in bulk an aggregate that the command also tracks.
3. Delete in batches whose size is a constant of the handler, such as 1,000 roots per statement, so that each statement stays well under the 30 seconds that Npgsql gives a command by default. A batch that still needs longer gets a longer timeout in that command only, `db.Database.SetCommandTimeout(...)`, as [Children written in bulk](#children-written-in-bulk) says.
4. Delete the children of a batch first, then its roots. The foreign key of a child, generated with `OnDelete(DeleteBehavior.Cascade)`, would delete them with their root, but inside the statement of the roots, which counts only the roots: the count of the children would be lost.
5. Delete only aggregates of the module of the command. The rows of another module are deleted by that module, through one of its own commands or a reaction to a domain event, as [HS012](../../../docs/rules/HS012.md#reading-the-aggregates-of-another-module) says.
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

## Changing the shape of stored rows

A mapping change on a table that already holds rows, such as one row per stop of a trip becoming one row per trip with its stops in arrays, a column split in two, or a child entity that becomes a value object, comes out of `dotnet ef migrations add` as drops and adds of tables or columns, with empty defaults. Applied, it loses every row, or fails on a new key or a required column. EF Core only warns `An operation was scaffolded that may result in the loss of data. Please review the migration for accuracy.`

1. Read `Up` and `Down` of the generated migration before applying it anywhere. On a table that holds rows, a `DropTable`, a `DropColumn`, an `AlterColumn` that changes a type, an `AddColumn` with a `defaultValue` that EF Core made up, or that warning, means the migration loses or invents data: rewrite it before it is applied. It is yours to edit until then, never after: once it may be applied somewhere, add another migration instead.
2. Rewrite the loss as a conversion, in SQL through `migrationBuilder.Sql`:
   - to a new table: rename the old table and its primary key (`RenameTable`, then `ALTER TABLE ... RENAME CONSTRAINT`), create the new table as EF Core scaffolded it, fill it from the old one with `INSERT INTO ... SELECT ...`, such as `array_agg(... ORDER BY ...)` and `GROUP BY` to gather rows into one, then drop the old table;
   - inside a table: add the new column as nullable, fill it with `UPDATE`, then make it required, and drop the old column last.

   Keep the names, types, keys and indexes that EF Core scaffolded for the new shape: the model snapshot describes them, and the integration tests compare the model with that snapshot, never with your SQL.
3. Write the `Down` that converts back, the same way in reverse: the old shape filled from the new one, such as `CROSS JOIN LATERAL unnest(...)` to spread arrays back into rows. When the new shape keeps less than the old one, such as a dropped column, the loss is a decision: ask the user before writing it, and say in a comment of the migration what `Up` drops and `Down` cannot bring back.
4. A conversion of millions of rows takes longer than the 30 seconds that Npgsql gives a command by default, in either direction. Apply it with a longer timeout for that run only, in the connection string that `dotnet ef database update` receives: `dotnet ef database update --project src/MyApp --connection "<connection string>;Command Timeout=600"`. Never raise it in the configuration nor in the code of the application, which would change it for every request.
5. Try it on a copy of the data, in both directions, before a database that matters. Restore a dump of the data in a local container, apply the migration, compare the rows (a count, a few values read through the new mapping), go back with `dotnet ef database update <PreviousMigration> --project src/MyApp`, which runs `Down`, compare with the dump, then apply it again. The integration tests migrate an empty database only: they never see a row converted. An integration test may cover the conversion on a few rows: in a database of its own, `db.GetService<IMigrator>().MigrateAsync("<PreviousMigration>")`, rows of the old shape inserted with SQL, then `db.Database.MigrateAsync()` and the rows read through the new mapping, the database dropped at the end.

## A value object stored in the row of its entity

A value object that an entity holds as one property, such as the period of a reservation or the address of a customer, is stored in columns of the row of its entity with `ComplexProperty`: it has no table, no key and no identity of its own. `dotnet new hardslice-value-object --stored` generates the form below, with its private constructor and its factory method `Of`. HS007 accepts the record, and HS901 and HS902 never count it as an entity. For an aggregate `Reading` generated by `dotnet new hardslice-aggregate`, which holds the value object `Measure` twice:

```csharp
// src/MyApp.Domain/<Module>/Measure.cs
namespace MyApp.Domain.<Module>;

// One measure of a reading: a value and its unit, checked when the domain builds it.
public sealed record Measure
{
    // Also the constructor of EF Core, which reads a stored row through it: one parameter per property, named after it.
    private Measure(decimal value, string unit)
    {
        Value = value;
        Unit = unit;
    }

    public decimal Value { get; }

    public string Unit { get; }

    public static Measure Of(decimal value, string unit)
    {
        if (string.IsNullOrWhiteSpace(unit))
            throw new DomainException("A measure has a unit.");

        return new Measure(value, unit.Trim());
    }
}
```

```csharp
// src/MyApp.Domain/<Module>/Reading.cs, members added to the generated aggregate
public Measure Temperature { get; }

public Measure Humidity { get; }

// In the rehydration constructor of the generated aggregate, values that EF Core replaces with the stored ones.
Temperature = null!;
Humidity = null!;
```

```csharp
// src/MyApp/Features/<Module>/ReadingConfiguration.cs, lines added to Configure, then the method they share
// The columns of each measure, in the row of the reading: Temperature_Value, Temperature_Unit, Humidity_Value, Humidity_Unit.
builder.ComplexProperty(reading => reading.Temperature, MapMeasure);
builder.ComplexProperty(reading => reading.Humidity, MapMeasure);

private static void MapMeasure(ComplexPropertyBuilder<Measure> measure)
{
    measure.Property(m => m.Value).HasPrecision(9, 3);
    measure.Property(m => m.Unit).HasMaxLength(8);
}
```

- Each property of the value object becomes a column named `<Property>_<Field>`, such as `Temperature_Value`. `HasColumnName` gives another name, such as `Start` for the field `Start` of a period held once. The migration adds these columns to the table of the entity, and nothing else.
- EF Core builds the value object through a constructor whose parameters have the names of its properties, private or not. A private one that takes the stored values as they are keeps the rules in the factory method: a rule made stricter later never refuses a row already stored. A public constructor that checks the rules works too, and then runs on each row read.
- The value object stays a `sealed record` of the domain, with no EF Core attribute nor reference, and no setter: a change of the entity replaces it whole, through a method of the entity.
- Prefer [Mapping private fields](#mapping-private-fields) when the row stores the state in another shape than the value object, such as a list of `TripStop` stored in two arrays, or a collection of value objects of any length: `ComplexProperty` maps one value object, held once or a fixed number of times, column by column.

### An index on the columns of a value object

An index or a constraint on the columns of a value object stored in the row, such as the number of a document unique per type, held in `Number_Prefix` and `Number_Sequence`, cannot be declared in the mapping: EF Core 10 accepts no property of a `ComplexProperty` in `HasIndex`. It goes in the migration of the mapping, through `migrationBuilder.Sql`, `CREATE UNIQUE INDEX "IX_Documents_Number" ON "Documents" ("Type", "Number_Prefix", "Number_Sequence");` in `Up` and `DROP INDEX "IX_Documents_Number";` in `Down`, as step 7 says of a constraint that EF Core cannot model.

- Name it in a comment of the mapping, above its `ComplexProperty`, such as `// Unique per type: IX_Documents_Number, created by the migration AddDocuments.`, so that whoever changes these columns changes the index too.
- The model of EF Core does not know it: `dotnet ef migrations add` never changes nor drops it, and the integration tests that compare the model with the migrations never see it. A test of the mapping, in `<Aggregate>ConfigurationTests`, reads it from PostgreSQL:

```csharp
// The unique index of the number of a document, which the migration creates and the model of EF Core does not hold.
[Fact]
public async Task Keeps_the_unique_index_of_the_number_of_a_document_by_its_type()
{
    await using var db = database.CreateDbContext();

    var definition = await db.Database
        .SqlQuery<string>($"SELECT indexdef AS \"Value\" FROM pg_indexes WHERE tablename = 'Documents' AND indexname = 'IX_Documents_Number'")
        .SingleOrDefaultAsync(TestContext.Current.CancellationToken);

    definition.ShouldNotBeNull("The migration of Documents creates no index IX_Documents_Number.");
    definition.ShouldContain("UNIQUE INDEX");
    definition.ShouldEndWith("(\"Type\", \"Number_Prefix\", \"Number_Sequence\")");
}
```

- The command that breaks it gets the 409 of a unique index, as any creation under a unique key, and its integration test asserts it (`add-slice`).

## Mapping private fields

When the table stores the state of an entity in another shape than the one the entity shows, such as the stops of a trip stored in two arrays and read as a list of `TripStop`, the entity keeps the stored shape in private fields and shows a read-only view built from them. HS007 accepts private fields, and EF Core reads and writes them by their names. For an aggregate `Trip` generated by `dotnet new hardslice-aggregate`, with its value object `TripStop`:

```csharp
// src/MyApp.Domain/<Module>/TripStop.cs
namespace MyApp.Domain.<Module>;

// A stop of a trip, as the domain reads it: never mapped by itself.
public sealed record TripStop(string StopId, int Minutes);
```

```csharp
// src/MyApp.Domain/<Module>/Trip.cs, members added to the generated aggregate
// Two arrays of the same length, one item per stop in the order of the trip, read through Stops.
private string[] _stopIds = [];

private int[] _minutes = [];

private DateTimeOffset? _plannedAt;

public IReadOnlyList<TripStop> Stops => [.. _stopIds.Select((stopId, index) => new TripStop(stopId, _minutes[index]))];

public bool IsPlanned => _plannedAt is not null;

public void Plan(IReadOnlyList<TripStop> stops, DateTimeOffset plannedAt)
{
    if (stops.Count == 0)
        throw new DomainException("A trip has at least one stop.");

    _stopIds = [.. stops.Select(stop => stop.StopId)];
    _minutes = [.. stops.Select(stop => stop.Minutes)];
    _plannedAt = plannedAt;
}
```

```csharp
// src/MyApp/Features/<Module>/TripConfiguration.cs, lines added to Configure
// The private fields of Trip, by their names: each column takes the name of the domain, without the underscore.
builder.PrimitiveCollection<string[]>("_stopIds").HasColumnName("StopIds").IsRequired();
builder.PrimitiveCollection<int[]>("_minutes").HasColumnName("Minutes").IsRequired();
builder.Property<DateTimeOffset?>("_plannedAt").HasColumnName("PlannedAt");

builder.Ignore(trip => trip.Stops);
builder.Ignore(trip => trip.IsPlanned);
```

- `Property<T>("_field")` maps a scalar field, `PrimitiveCollection<T[]>("_field")` an array or a list of primitive values, which PostgreSQL stores in an array column, such as `text[]`. The name is the name of the field: once it is renamed, EF Core cannot build the model and the check fails. `HasColumnName` gives the column the name of the domain.
- Ignore each public view with `builder.Ignore(...)`: it is computed from the fields, never stored.
- The view is read-only, a new list or `AsReadOnly()`, never the array itself, which a caller could change: HS007 forbids a public mutable object. The fields change only in the methods of the entity, which check its rules.
- Add the migration once the mapping is complete, as step 7 says, and read its columns: one per field, with the type of the field.

## Never

These are the workarounds of [Forbidden](../../../AGENTS.md#forbidden); if the check cannot pass without one, stop and explain the conflict instead.

- Write the aggregate, a child entity, a value object, their identifiers or their mappings yourself, or remove `IAggregateRoot` or `IEntity`.
- Give the aggregate a public setter, an `init` accessor or a public field to make a slice or a test simpler.
- Put an invariant in a handler, a validator or an endpoint instead of the aggregate.
- Remove the concurrency token `RowVersion` from a mapping, or add, change or remove a child from outside its root, which its token would then not cover.
- Write children in bulk before their root, through a connection or a transaction of your own, or under a deferred or a missing foreign key.
- Protect a rule over several aggregates with their concurrency tokens alone, or count them before the lock of the rule.
- Delete in bulk the rows of another module, through a connection or a transaction of your own, or without the domain checking the counts deleted.
- Apply a migration that drops or changes a table holding rows without converting them, in both directions, or raise the command timeout in the connection string of the application.
- Make a mapped private field public, or show the array it holds, so that a slice or a test reaches it.
- Leave an empty test or an assertion that checks nothing in place of the `TODO(hardslice):` marker.
- Suppress a HardSlice diagnostic, lower its severity or turn the analyzers off.
- Create, edit or delete a protected file: the list of [Forbidden](../../../AGENTS.md#forbidden) names them all.
