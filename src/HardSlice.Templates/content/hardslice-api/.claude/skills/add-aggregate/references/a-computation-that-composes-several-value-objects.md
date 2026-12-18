# A computation that composes several value objects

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

## Values that change on a date within a year

A tariff whose prices change during the year, such as the three periods of a rate of electricity, or a tax whose rate changes on July 15, is a list whose elements each hold their period of effect and their values, never one field per date nor one value object per period:

```text
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Housing --name EffectivePeriod --fields From:DateOnly,Until:DateOnly
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Housing --name ElectricityPeriod --fields Period:EffectivePeriod,PricePerKilowattHour:decimal
dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module Housing --name ElectricityTariff --fields Periods:ElectricityPeriod[]
```

- The period of effect is a value object of its own, held by each element: its first and its last day, both included, whose constructor refuses an end before the start. A source that gives a period by months, such as from September to August, is read as the first day of its first month and the last day of its last one, so that one type holds every grain. The other tariffs of the domain hold the same type, from its module, such as `Housing.EffectivePeriod` (see [A value object that several modules use](a-value-object-that-several-modules-use.md)), never one period per module or per grain. A reader shared by the modules of a store reads it once, next to the store (`add-module`).
- The rules of the sequence belong to the list, checked in the constructor of the value object that holds it: each period starts on the day after the end of the previous one, so that a period by months starts in the month that follows the previous one, without gap nor overlap, each breach throwing a `DomainException`. Write them once, as a static method of the period that each holder calls with the period of each of its elements, such as `EffectivePeriod.CheckSequence(periods.Select(element => element.Period))`.
- The coverage of the year is checked by whoever knows the year, such as the parameters of a year that hold the tariff, through a static method of the period, such as `EffectivePeriod.CheckCovers(periods, year)`: the tariff alone does not know which year it must cover. The translation of the file that gives the tariff may check it too, to name the path at fault.
- A computation reads the element of a date with a method of the list, such as `PriceOn(DateOnly date)` of the tariff, or the days of each period in the year with a method of the period, never by an index in the list.

Their tests refuse a period that ends before it starts, a gap and an overlap between two periods, and a year that the list leaves uncovered, and read the value on the last day of a period and on the first day of the next. A value object whose list of periods is generated with `--fields` keeps its generated refusals of a missing list and of a missing element.
