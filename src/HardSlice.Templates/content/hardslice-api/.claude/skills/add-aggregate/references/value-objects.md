# Value objects

A value object holds values that belong together and the rules on them, without an identity of its own, such as a period, an amount, a week or the counts of a set of trips. A rule computed from values, such as a rate, a share or the order of a ranking, is a property or a method of a value object, never a computation of a handler or a query.

1. The module must exist. List the values of the value object, then generate it in its domain with them:

   ```text
   dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields <Name>:<Type>[,<Name>:<Type>...]
   ```

   Each field is a parameter of the constructor and a property without setter: a base type (`string`, `bool`, `int`, `long`, `decimal`, `double`, `Guid`, `DateOnly`, `TimeOnly`, `DateTimeOffset`) or a type of the domain, such as another value object or an enum, followed by `?` when the value is optional, such as `--fields Level:InterpretationLevel,Justification:string,Note:string?`. A type followed by `[]` is a list of it, such as `Tiers:CreditRateTier[]`, without `?` after it: an empty list says the absence, and only a type of the domain takes `?` before it, for a list that may hold a missing value (`Steps:ComputationStep?[]`). A type of the domain of another module is prefixed with that module, such as `Ceiling:Taxation.Money` or `Steps:Taxation.ComputationStep[]`: the value object and its tests then take the `using` of that module. Without `--fields`, it holds `Value:decimal`. It refuses an unknown module, a name that the domain of the module or its tests already have, that of an aggregate, an entity, an identifier or another value object, a field that the record cannot hold, and a type of the domain whose file does not exist yet: write or generate each type that a field holds first. Add `--stored` for a value object that an entity holds in the columns of its row, as [A value object stored in the row of its entity](a-value-object-stored-in-the-row-of-its-entity.md) shows: its constructor is private, for EF Core, which reads a stored row through it as it is, and its static factory method `Of` trims each `string`, reads a blank optional `string` as none and checks the rules, so that a rule hardened later never refuses a row already stored. Its tests build it through `Of`. A rule of format that the validator of a slice also checks, to name the field it refuses, such as an e-mail address, is a public static predicate of the value object, such as `IsEmail`, that `Of` calls.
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

4. An aggregate or a child entity holds it as a property, which a method replaces whole, and its mapping stores it in the columns of its row, as [A value object stored in the row of its entity](a-value-object-stored-in-the-row-of-its-entity.md) says, then a migration. A value object that a method or a query computes and returns, such as the rate of a set of rows, needs no mapping. Then run the check.

## A field added to an existing value object

No template changes the fields of a value object that exists. Before any edit of its own, delete its file and its test file, then generate it again with every field. Once it holds rules, methods or callers, add the field by hand, in one edit:

- its parameter and its property, after the others: an optional last parameter with its default, such as `Workplace? workplace = null`, when its callers must keep their call, or a required one when each of them must give it;
- its rule in the constructor, such as `Enum.IsDefined` for an enumeration, each throwing a `DomainException`;
- in its tests, the field in `Create(...)` with a valid value, one test per value that the rule refuses, and one of the default when the parameter is optional.

The equality of the record takes a field of a base type or of the domain by itself. A list field changes `Equals` and `GetHashCode` too, as step 3 shows. A value object stored in the row of its entity gains a column, and a migration.

## Value objects that compose each other

When the value objects of a module hold each other, such as the spending of a quintile that the parameters of a year hold, their valid values must agree for the rules between them to pass: give the tests of the module one class of samples that they all read, rather than a sample in each test file. Pass the same `--samples <Module>Samples` to the generation of each of them:

```text
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields Index:PriceIndex,Spending:CategorySpending[] --samples <Module>Samples
```

The valid value of each field of a type of the domain then calls the method of the class named after its type, such as `ValidIndex => <Module>Samples.PriceIndex()`, and that of a list of it a list of that value, `[<Module>Samples.CategorySpending()]`. The valid value of a base type does not change. The class is `tests/MyApp.Tests/Domain/<Module>/<Module>Samples.cs`, an `internal static class` beside the tests of the domain of the module, with one method per type of the domain, `public static PriceIndex PriceIndex()`, which builds a new value at each call. The first generation creates it, with a `TODO(hardslice):` marker in each method. A later one leaves it as it is and prints the methods to add among those that its fields need, since the template cannot read the class: its tests build once they are added. Write the samples on round figures, and compute by hand in a comment of the class what their rules give, so that each expected value of a test can be checked. A test that needs another value builds it from the samples, or from a method with parameters added to the class by hand, such as `Quintile(int rank)`.
