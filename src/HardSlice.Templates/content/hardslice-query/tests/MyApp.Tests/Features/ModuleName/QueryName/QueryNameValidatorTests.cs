using FluentValidation.TestHelper;
using MyApp.Features.ModuleName.QueryName;

namespace MyApp.Tests.Features.ModuleName.QueryName;

// One test per rule of the validator: change them with the filters of the query.
public sealed class QueryNameValidatorTests
{
    // A validator that receives a service, such as a reader of the database for a rule of MustAsync, gets here a fake of that service,
    // a class of this file that implements it with the answers that the tests need.
    private readonly QueryNameValidator _validator = new();

    // TestValidateAsync runs the asynchronous rules too, which TestValidate refuses with an AsyncValidatorInvokedSynchronouslyException.
    private Task<TestValidationResult<QueryNameQuery>> ValidateAsync(QueryNameQuery query) =>
        _validator.TestValidateAsync(query, cancellationToken: TestContext.Current.CancellationToken);

    [Fact]
    public async Task Accepts_a_complete_query()
    {
        (await ValidateAsync(new QueryNameQuery(ParameterValues)))
            .ShouldNotHaveAnyValidationErrors();
    }
#if (HasRequiredFilters)

    [Fact]
    public async Task Names_every_missing_filter()
    {
        var result = await ValidateAsync(new QueryNameQuery(ParameterNulls));

        ParameterMissingAssertions
    }
#endif
#if (HasOptionalFilters)

    // An optional filter has no rule of presence: the query without it is valid.
    [Fact]
    public async Task Accepts_a_query_without_its_optional_filters()
    {
        (await ValidateAsync(new QueryNameQuery(ValuesWithoutOptionalFilters)))
            .ShouldNotHaveAnyValidationErrors();
    }
#endif
#if (HasOptionalGuids)

    // An optional identifier may be left out, never given empty.
    [Fact]
    public async Task Refuses_an_optional_identifier_given_empty()
    {
        var result = await ValidateAsync(new QueryNameQuery(ValuesWithEmptyGuids));

        result.Errors.Select(error => error.PropertyName).ShouldBe([OptionalGuidNames]);
    }
#endif
#if (ResultIsPage)

    // A page counts from 1, and its first item stays within int.
    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue / QueryNameHandler.PageSize + 1)]
    public async Task Refuses_a_page_out_of_range(int page)
    {
        var result = await ValidateAsync(new QueryNameQuery(ParameterValues) with { Page = page });

        result.ShouldHaveValidationErrorFor(query => query.Page);
    }
#endif
}
