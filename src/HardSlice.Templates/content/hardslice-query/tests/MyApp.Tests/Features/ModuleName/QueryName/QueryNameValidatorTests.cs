using FluentValidation.TestHelper;
using MyApp.Features.ModuleName.QueryName;

namespace MyApp.Tests.Features.ModuleName.QueryName;

// One test per rule of the validator: change them with the filters of the query.
public sealed class QueryNameValidatorTests
{
    private readonly QueryNameValidator _validator = new();

    [Fact]
    public void Accepts_a_complete_query()
    {
        _validator.TestValidate(new QueryNameQuery(ParameterValues))
            .ShouldNotHaveAnyValidationErrors();
    }
#if (HasRequiredFilters)

    [Fact]
    public void Names_every_missing_filter()
    {
        var result = _validator.TestValidate(new QueryNameQuery(ParameterNulls));

        ParameterMissingAssertions
    }
#endif
#if (HasOptionalFilters)

    // An optional filter has no rule of presence: the query without it is valid.
    [Fact]
    public void Accepts_a_query_without_its_optional_filters()
    {
        _validator.TestValidate(new QueryNameQuery(ValuesWithoutOptionalFilters))
            .ShouldNotHaveAnyValidationErrors();
    }
#endif
#if (HasOptionalGuids)

    // An optional identifier may be left out, never given empty.
    [Fact]
    public void Refuses_an_optional_identifier_given_empty()
    {
        var result = _validator.TestValidate(new QueryNameQuery(ValuesWithEmptyGuids));

        result.Errors.Select(error => error.PropertyName).ShouldBe([OptionalGuidNames]);
    }
#endif
#if (ResultIsPage)

    // A page counts from 1, and its first item stays within int.
    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue / QueryNameHandler.PageSize + 1)]
    public void Refuses_a_page_out_of_range(int page)
    {
        var result = _validator.TestValidate(new QueryNameQuery(ParameterValues) with { Page = page });

        result.ShouldHaveValidationErrorFor(query => query.Page);
    }
#endif
}
