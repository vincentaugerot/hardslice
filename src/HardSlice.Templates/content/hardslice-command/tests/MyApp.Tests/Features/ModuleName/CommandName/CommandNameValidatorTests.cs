using FluentValidation.TestHelper;
using MyApp.Features.ModuleName.CommandName;

namespace MyApp.Tests.Features.ModuleName.CommandName;

// One test per rule of the validator: change them with the fields of the command.
public sealed class CommandNameValidatorTests
{
    private readonly CommandNameValidator _validator = new();

    [Fact]
    public void Accepts_a_complete_command()
    {
#if (FieldsIsList)
        _validator.TestValidate(new CommandNameCommand(ParameterValues))
#else
        _validator.TestValidate(new CommandNameCommand(Guid.NewGuid()))
#endif
            .ShouldNotHaveAnyValidationErrors();
    }
#if (!FieldsIsList || HasRequiredFields)

    [Fact]
    public void Names_every_missing_field()
    {
#if (FieldsIsList)
        var result = _validator.TestValidate(new CommandNameCommand(ParameterNulls));

        ParameterMissingAssertions
#else
        var result = _validator.TestValidate(new CommandNameCommand(Guid.Empty));

        result.ShouldHaveValidationErrorFor(command => command.Id);
#endif
    }
#endif
#if (FieldsIsList && HasOptionalFields)

    // An optional field has no rule of presence: the command without it is valid.
    [Fact]
    public void Accepts_a_command_without_its_optional_fields()
    {
        _validator.TestValidate(new CommandNameCommand(ParameterValuesWithoutOptional))
            .ShouldNotHaveAnyValidationErrors();
    }
#endif
#if (ReceivesFile)

    [Fact]
    public void Refuses_a_file_beyond_its_limit()
    {
        var result = _validator.TestValidate(new CommandNameCommand(new byte[CommandNameValidator.MaxFileBytes + 1]));

        result.ShouldHaveValidationErrorFor(command => command.FileFieldName);
    }
#endif
#if (FieldsIsList && HasOptionalGuids)

    // An optional identifier may be left out, never given empty.
    [Fact]
    public void Refuses_an_optional_identifier_given_empty()
    {
        var result = _validator.TestValidate(new CommandNameCommand(ParameterValuesWithEmptyGuids));

        result.Errors.Select(error => error.PropertyName).ShouldBe([OptionalGuidNames]);
    }
#endif
}
