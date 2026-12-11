using FluentValidation.TestHelper;
using MyApp.Features.ModuleName.CommandName;

namespace MyApp.Tests.Features.ModuleName.CommandName;

// One test per rule of the validator: change them with the fields of the command.
public sealed class CommandNameValidatorTests
{
    // A validator that receives a service, such as a reader of the database for a rule of MustAsync, gets here a fake of that service,
    // a class of this file that implements it with the answers that the tests need.
    private readonly CommandNameValidator _validator = new();

    // TestValidateAsync runs the asynchronous rules too, which TestValidate refuses with an AsyncValidatorInvokedSynchronouslyException.
    private Task<TestValidationResult<CommandNameCommand>> ValidateAsync(CommandNameCommand command) =>
        _validator.TestValidateAsync(command, cancellationToken: TestContext.Current.CancellationToken);

    [Fact]
    public async Task Accepts_a_complete_command()
    {
#if (FieldsIsList)
        var result = await ValidateAsync(new CommandNameCommand(ParameterValues));
#else
        var result = await ValidateAsync(new CommandNameCommand(Guid.NewGuid()));
#endif

        result.ShouldNotHaveAnyValidationErrors();
    }
#if (!FieldsIsList || HasRequiredFields)

    [Fact]
    public async Task Names_every_missing_field()
    {
#if (FieldsIsList)
        var result = await ValidateAsync(new CommandNameCommand(ParameterNulls));

        ParameterMissingAssertions
#else
        var result = await ValidateAsync(new CommandNameCommand(Guid.Empty));

        result.ShouldHaveValidationErrorFor(command => command.Id);
#endif
    }
#endif
#if (FieldsIsList && HasOptionalFields)

    // An optional field has no rule of presence: the command without it is valid.
    [Fact]
    public async Task Accepts_a_command_without_its_optional_fields()
    {
        (await ValidateAsync(new CommandNameCommand(ParameterValuesWithoutOptional)))
            .ShouldNotHaveAnyValidationErrors();
    }
#endif
#if (ReceivesFile)

    [Fact]
    public async Task Refuses_a_file_beyond_its_limit()
    {
        var result = await ValidateAsync(new CommandNameCommand(new byte[CommandNameValidator.MaxFileBytes + 1]));

        result.ShouldHaveValidationErrorFor(command => command.FileFieldName);
    }
#endif
#if (FieldsIsList && HasOptionalGuids)

    // An optional identifier may be left out, never given empty.
    [Fact]
    public async Task Refuses_an_optional_identifier_given_empty()
    {
        var result = await ValidateAsync(new CommandNameCommand(ParameterValuesWithEmptyGuids));

        result.Errors.Select(error => error.PropertyName).ShouldBe([OptionalGuidNames]);
    }
#endif
}
