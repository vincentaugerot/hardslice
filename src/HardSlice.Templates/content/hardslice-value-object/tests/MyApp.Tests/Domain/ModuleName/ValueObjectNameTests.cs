using MyApp.Domain;
using MyApp.Domain.ModuleName;
#if (HasOtherModuleField)
FieldUsings
#endif

namespace MyApp.Tests.Domain.ModuleName;

public sealed class ValueObjectNameTests
{
    [Fact]
    public void Holds_the_values_it_is_built_with_and_equals_another_built_with_the_same()
    {
        var value = Valid();

FieldAssertions        value.ShouldBe(Valid());
    }

#if (Stored && HasTextField)
    // Of trims each text, and reads a blank optional text as none.
    [Fact]
    public void Of_trims_each_text_and_reads_a_blank_optional_text_as_none()
    {
        var value = Create(FieldPaddedValues);

FieldTrimAssertions    }

#endif
FieldRefusalTests    // A valid ValueObjectName, built anew at each call from the valid value of each field below.
    private static ValueObjectName Valid() => Create(FieldValidNames);

#if (Stored)
    private static ValueObjectName Create(FieldParameters) =>
        ValueObjectName.Of(FieldArguments);
#else
    private static ValueObjectName Create(FieldParameters) =>
        new(FieldArguments);
#endif

#if (SamplesUsed)
FieldValuesFromSamples}
#else
FieldSamples}
#endif
