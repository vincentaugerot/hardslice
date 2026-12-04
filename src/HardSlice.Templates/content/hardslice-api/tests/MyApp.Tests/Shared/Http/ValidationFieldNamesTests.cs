using System.Text.Json;
using FluentValidation;
using MyApp.Shared.Http;

namespace MyApp.Tests.Shared.Http;

// A validation error names the field as the client writes it, in its message and in the key of the 400 (ValidationExceptionHandler).
public sealed class ValidationFieldNamesTests
{
    [Fact]
    public void Names_the_field_in_camel_case_in_the_message_of_a_failure()
    {
        var failure = new Validator().Validate(new Request(null, [])).Errors.ShouldHaveSingleItem();

        failure.ErrorMessage.ShouldBe("'secondTransitTeleworkDays' must not be empty.");
    }

    [Fact]
    public void Names_each_member_of_the_path_of_an_element_of_a_list_in_camel_case_its_index_kept()
    {
        var failure = new Validator().Validate(new Request(2, [new Child(4), new Child(null)])).Errors.ShouldHaveSingleItem();

        ValidationFieldNames.OfPath(failure.PropertyName, JsonNamingPolicy.CamelCase).ShouldBe("children[1].age");
        failure.ErrorMessage.ShouldBe("'age' must not be empty.");
    }

    [Fact]
    public void Keeps_the_path_as_it_is_without_a_naming_policy()
    {
        ValidationFieldNames.OfPath("Children[1].Age", null).ShouldBe("Children[1].Age");
    }

    private sealed record Request(int? SecondTransitTeleworkDays, IReadOnlyList<Child> Children);

    private sealed record Child(int? Age);

    private sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.SecondTransitTeleworkDays).NotEmpty();
            RuleForEach(request => request.Children).ChildRules(child => child.RuleFor(element => element.Age).NotEmpty());
        }
    }
}
