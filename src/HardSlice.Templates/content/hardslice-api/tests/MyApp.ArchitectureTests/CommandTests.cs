namespace MyApp.ArchitectureTests;

// HS013: every command with parameters has a validator.
public sealed class CommandTests
{
    private static readonly TestSources Tests = TestSources.Solution;

    [Fact]
    public void Commands_with_parameters_have_a_validator()
    {
        var types = Application.WebAssembly.GetTypes();
        var validators = RequestTypes.ValidatorsIn(types);

        Violations.ShouldBeNone(
            from command in types
            where RequestTypes.IsCommand(command) && !RequestTypes.IsValidated(command, validators)
            let parameters = RequestTypes.ParametersOf(command)
            where parameters.Count > 0
            let name = Name(command)
            let location = Location.Of(command.Namespace)
            select $"HS013: command '{name}' {location.Describe()} has parameters ({string.Join(", ", parameters)}) but no validator. "
                + "Every command with parameters has a validator that checks the shape of its input before its handler runs. "
                + $"Fix: declare an internal '{ValidatorName(name)} : AbstractValidator<{name}>' next to the command, "
                + $"register it as 'IValidator<{name}>' in its module and test it in '{TestSources.PathOf(Tests.UnitTests, FolderOf(command))}'. "
                + "Skill: add-slice. Doc: 'docs/rules/HS013.md'.");
    }

    // The folder of a type below 'src/<App>/', read from its namespace: 'Features/Orders/PlaceOrder' for a type of that slice or below.
    private static string FolderOf(Type type)
    {
        if (Location.Of(type.Namespace).Slice is { } slice)
            return $"Features/{slice}";

        var ns = type.Namespace ?? "";
        if (ns.StartsWith(Application.WebName + ".", StringComparison.Ordinal))
            ns = ns[(Application.WebName.Length + 1)..];
        else if (ns == Application.WebName)
            ns = "";

        return ns.Replace('.', '/');
    }

    private static string Name(Type type) => Application.DisplayName(ReferencedType.From(type));

    // 'PlaceOrderValidator' for 'PlaceOrderCommand'.
    private static string ValidatorName(string command) =>
        (command.EndsWith("Command", StringComparison.Ordinal) ? command[..^"Command".Length] : command) + "Validator";
}
