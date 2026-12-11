namespace MyApp.Domain;

// A rule broken by the value of one field of the request, which only the handler or the aggregate can check, such as a current
// password that the stored hash refuses: answered with 400 and the same problem as a failure of the validator, the error under the
// field as the client writes it. <field> is the property of the request, nameof(command.CurrentPassword), or its path, such as
// Guests[1].Name. A rule that the request alone breaks stays in the validator.
public class FieldException(string field, string message) : DomainException(message)
{
    public string Field { get; } = field;
}
