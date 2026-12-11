#if (HasOtherModuleField)
FieldUsings

#endif
namespace MyApp.Domain.ModuleName;

#if (Stored)
// A value object of module ModuleName, stored in the row of its entity: it has no identity, equals any other ValueObjectName that
// holds the same values, and never changes once built. Of checks its rules, so that every ValueObjectName that the domain builds
// holds them, and a rule computed from its values, such as a rate or an order, is one of its properties or methods. An aggregate or
// a child entity holds it as a property, mapped with ComplexProperty, and replaces it whole to change it.
#else
// A value object of module ModuleName: it has no identity, equals any other ValueObjectName that holds the same values, and never
// changes once built. Its constructor checks its rules, so that every ValueObjectName holds them, and a rule computed from its
// values, such as a rate or an order, is one of its properties or methods. An aggregate or a child entity holds it as a property
// and replaces it whole to change it.
#endif
public sealed record ValueObjectName
{
#if (Stored)
    // The constructor of EF Core, which reads a stored row through it as it is, one parameter per property, named after it: a rule
    // hardened later never refuses a row already stored. The domain builds each ValueObjectName with Of.
    private ValueObjectName(FieldParameters)
    {
FieldAssignments    }

FieldProperties

    // Builds the ValueObjectName of the values that a request or a user gives: it trims each text, reads a blank optional text as none,
    // then checks the rules. A rule of format that the validator of a slice also checks, to name the field that it refuses, such as
    // an e-mail address, is a public static predicate of ValueObjectName, such as IsEmail(string? value), that Of calls.
    public static ValueObjectName Of(FieldParameters)
    {
FieldRules        // TODO(hardslice): add the rules of the values of ValueObjectName that their types do not say, such as a positive amount or an order
        // between two dates, each one throwing a DomainException, with its test, then remove this line.

        return new(FieldStoredArguments);
    }
#else
    public ValueObjectName(FieldParameters)
    {
FieldRules        // TODO(hardslice): add the rules of the values of ValueObjectName that their types do not say, such as a positive amount or an order
        // between two dates, each one throwing a DomainException, with its test, then remove this line.

FieldAssignments    }

FieldProperties
#endif
#if (HasListField)

    // A record compares a list by reference: ValueObjectName compares the elements of its lists, in their order, so that two
    // ValueObjectName built from equal lists are equal.
    public bool Equals(ValueObjectName? other) =>
        other is not null
FieldComparisons;

    public override int GetHashCode()
    {
        var hash = new HashCode();
FieldHashes        return hash.ToHashCode();
    }
#endif
}
