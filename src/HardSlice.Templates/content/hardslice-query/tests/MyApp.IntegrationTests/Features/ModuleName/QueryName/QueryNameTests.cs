using System.Net;
using System.Net.Http.Json;
#if (HasRequiredQueryStringFilters || HasStringRouteFilters)
using Microsoft.AspNetCore.Http;
#endif
#if (HasBindingRouteFilters)
using Microsoft.AspNetCore.Mvc;
#endif
#if (!ResultIsComputed)
using MyApp.Domain.ModuleName;
#endif
using MyApp.Features.ModuleName;
using MyApp.Features.ModuleName.QueryName;
#if (RequireIsConstant)
using MyApp.Shared.Http;
#endif

namespace MyApp.IntegrationTests.Features.ModuleName.QueryName;

public sealed class QueryNameTests(PostgresDatabase database)
{
#if (RouteHasParameters && !HasRouteFilters)
    // TODO(hardslice): replace each route parameter between braces in Route with a value of the test, and bind it in the endpoint of QueryName, such as a parameter of its delegate.
#endif
#if (RouteIsGroup)
    private const string Route = ModuleNameModule.Route;
#else
    private const string Route = ModuleNameModule.Route + "/query-route";
#endif
#if (HasQueryStringFilters)

    // A valid value of each filter of the query string.
    private const string QueryString = "?query-string-example";
#endif
#if (ResultIsPage)

    // Page <page> of the request with a valid value of each required filter, and without the optional ones.
    private static string PageRoute(int page) =>
#if (HasRouteFilters)
        $"{RouteWith()}?page-query-string={page}";
#else
        $"{Route}?page-query-string={page}";
#endif
#endif
#if (HasRouteFilters)

    // Route with a valid value in place of each filter of the route, or the value that a test gives to the filter of that key.
    private static string RouteWith(string? filter = null, string? value = null) =>
        Route
            RouteFilterReplacements;
#endif

#if (ReadsById)
    [Fact]
    public async Task Reads_a_stored_aggregate_as_its_dto()
    {
        var id = await StoreAggregateName();
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync($"{Route}/{id}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ResultDtoName>(TestContext.Current.CancellationToken);
        dto.ShouldNotBeNull();
        dto.Id.ShouldBe(id);
        Assert.Fail("TODO(hardslice): assert the values of ResultDtoName that the use case reads from the stored AggregateName.");
    }

    [Fact]
    public async Task Returns_404_for_an_unknown_aggregate()
    {
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync($"{Route}/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();

        var response = await anonymous.GetAsync($"{Route}/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#elif (ReadsSingleton)
    // AggregateName is a singleton: the test runs on a database of its own, where it reads the values by default before the first
    // save, then the row that it stores, while the other tests store theirs in the shared one.
    [Fact]
    public async Task Reads_the_values_by_default_then_the_stored_aggregate_as_its_dto()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
        var client = app.CreateClient();

        var before = await client.GetFromJsonAsync<ResultDtoName>(Route, TestContext.Current.CancellationToken);
        before.ShouldBe(new ResultDtoName(Saved: false));

        await StoreAggregateName(isolated);
        var after = await client.GetFromJsonAsync<ResultDtoName>(Route, TestContext.Current.CancellationToken);
        after.ShouldNotBeNull();
        after.Saved.ShouldBeTrue();
        Assert.Fail("TODO(hardslice): assert the values by default of ResultDtoName, then the values that the use case reads from the stored AggregateName.");
    }
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();

        var response = await anonymous.GetAsync(Route, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#elif (ResultTakesFilters)
#if (ReadsByKey)
    [Fact]
    public async Task Reads_a_stored_aggregate_by_its_keys_as_its_dto()
    {
        var id = await StoreAggregateName();
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ResultDtoName>(TestContext.Current.CancellationToken);
        dto.ShouldNotBeNull();
        dto.Id.ShouldBe(id);
        Assert.Fail("TODO(hardslice): store the AggregateName under the keys that RouteWith() puts in the route, then assert the values of ResultDtoName that the use case reads from it.");
    }

    // A database of its own holds no AggregateName: the keys name none, and the null response is answered with 404.
    [Fact]
    public async Task Returns_404_for_unknown_keys()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);

        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
#elif (ResultIsSummary)
    // The values of the DTO count every AggregateName that the filters select: the test runs on a database of its own, which holds
    // the aggregates that it stores alone, while the other tests store theirs beside it in the shared one.
    [Fact]
    public async Task Computes_its_dto_on_the_stored_aggregates_that_its_filters_select()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await StoreAggregateName(isolated);
        await using var app = new AppFactory(isolated);

#if (HasRouteFilters && HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith() + QueryString, TestContext.Current.CancellationToken);
#elif (HasRouteFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(Route + QueryString, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ResultDtoName>(TestContext.Current.CancellationToken);
        dto.ShouldNotBeNull();
        Assert.Fail("TODO(hardslice): store the AggregateName that the filters of the request select and another one that they exclude, then assert each value of ResultDtoName that the handler computes on the selected ones.");
    }

    // A database of its own holds no AggregateName: the filters select none, and the null response is answered with 404.
    [Fact]
    public async Task Returns_404_when_its_filters_select_no_aggregate()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);

#if (HasRouteFilters && HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith() + QueryString, TestContext.Current.CancellationToken);
#elif (HasRouteFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(Route + QueryString, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
#elif (ResultIsPage)
    // The pages count every AggregateName that the filters select: the test runs on a database of its own, which holds the aggregates
    // that it stores alone, one more than a page, while the other tests store theirs beside it in the shared one.
    [Fact]
    public async Task Reads_the_selected_aggregates_page_by_page_with_their_total()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        var stored = new List<Guid>();
        for (var count = 0; count <= QueryNameHandler.PageSize; count++)
            stored.Add(await StoreAggregateName(isolated));
        await using var app = new AppFactory(isolated);

        var first = await ReadPage(app, 1);
        var second = await ReadPage(app, 2);
        var beyond = await ReadPage(app, 3);

        first.Items.Count.ShouldBe(QueryNameHandler.PageSize);
        second.Items.Count.ShouldBe(1);
        beyond.Items.ShouldBeEmpty();
        new[] { first, second, beyond }.ShouldAllBe(page => page.Total == stored.Count && page.PageSize == QueryNameHandler.PageSize);
        new[] { first.Page, second.Page, beyond.Page }.ShouldBe([1, 2, 3]);
        first.Items.Concat(second.Items).Select(dto => dto.Id).ShouldBe(stored, ignoreOrder: true);
        Assert.Fail("TODO(hardslice): store the AggregateName that the filters of PageRoute select, and another one that they exclude, then assert the values of ResultDtoName that the use case reads, and their order.");
    }

    [Fact]
    public async Task Reads_the_first_page_when_the_request_gives_none()
    {
        await using var app = new AppFactory(database);

#if (HasRouteFilters && HasRequiredQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith() + "?required-query-string", TestContext.Current.CancellationToken);
#elif (HasRouteFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#elif (HasRequiredQueryStringFilters)
        var response = await app.CreateClient().GetAsync(Route + "?required-query-string", TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(Route, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<ResultPageName>(TestContext.Current.CancellationToken);
        page.ShouldNotBeNull().Page.ShouldBe(1);
    }
#elif (ResultIsComputed)
    [Fact]
#if (ResultIsComputedMany)
    public async Task Computes_its_dtos_from_its_filters()
#else
    public async Task Computes_its_dto_from_its_filters()
#endif
    {
        await using var app = new AppFactory(database);

#if (HasRouteFilters && HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith() + QueryString, TestContext.Current.CancellationToken);
#elif (HasRouteFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(Route + QueryString, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
#if (ResultIsComputedMany)
        var dtos = await response.Content.ReadFromJsonAsync<ResultDtoName[]>(TestContext.Current.CancellationToken);
        dtos.ShouldNotBeNull();
        Assert.Fail("TODO(hardslice): assert each ResultDtoName of the list that the handler computes for the filters of the request, and their order, then add a test for each other case of the use case.");
#else
        var dto = await response.Content.ReadFromJsonAsync<ResultDtoName>(TestContext.Current.CancellationToken);
        dto.ShouldNotBeNull();
        Assert.Fail("TODO(hardslice): assert each value of ResultDtoName that the handler computes for the filters of the request, then add a test for each other case of the use case.");
#endif
    }
#else
    [Fact]
    public async Task Lists_the_stored_aggregates_that_its_filters_select()
    {
        var id = await StoreAggregateName();
        await using var app = new AppFactory(database);

#if (HasRouteFilters && HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith() + QueryString, TestContext.Current.CancellationToken);
#elif (HasRouteFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(Route + QueryString, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dtos = await response.Content.ReadFromJsonAsync<ResultDtoName[]>(TestContext.Current.CancellationToken);
        dtos.ShouldNotBeNull();
        dtos.Select(dto => dto.Id).ShouldContain(id);
        Assert.Fail("TODO(hardslice): store the AggregateName that the filters of the request select and another one that they exclude, then assert the values of ResultDtoName that the use case reads, and their order.");
    }
#endif
#if (HasRequiredQueryStringFilters)

    [Fact]
    public async Task Rejects_a_request_without_its_filters_with_a_validation_problem_before_its_handler()
    {
        await using var app = new AppFactory(database);

#if (HasRouteFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(Route, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestContext.Current.CancellationToken);
        problem.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe([parameter-keys]);
        // Each message names its filter as the query string writes it, such as 'year' must not be empty.
        problem.Errors.ShouldAllBe(error => error.Value.All(message => message.Contains($"'{error.Key}'")));
    }
#endif
#if (HasBindingRouteFilters)

    // A parameter of the route is never missing, so the validator never sees a request without a filter of the route: the binding
    // answers 400 to a value that it cannot read as the type of its filter, before the validator and the handler.
    [Theory]
    BindingRouteFilterCases
    public async Task Rejects_a_filter_that_its_binding_cannot_read_before_its_handler(string filter, string value)
    {
        await using var app = new AppFactory(database);

#if (HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(filter, value) + QueryString, TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(RouteWith(filter, value), TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        problem.ShouldNotBeNull();
        problem.Title.ShouldBe("The request could not be read.");
        problem.Detail.ShouldNotBeNull().ShouldContain(value);
    }
#endif
#if (HasConstrainedRouteFilters)

    // A parameter of the route is never missing, and its constraint refuses a value that it does not accept: no endpoint matches the
    // request, answered with 404 before the binding and the validator.
    [Theory]
    ConstrainedRouteFilterCases
    public async Task Does_not_match_a_filter_that_its_route_constraint_refuses(string filter, string value)
    {
        await using var app = new AppFactory(database);

#if (HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(filter, value) + QueryString, TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(RouteWith(filter, value), TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
#endif
#if (HasStringRouteFilters)

    // A parameter of the route is never missing, and its binding takes any text: the validator alone refuses a value of a text filter
    // of the route, by the rules of its format.
    [Theory]
    StringRouteFilterCases
    public async Task Rejects_a_filter_that_its_validator_refuses_with_a_validation_problem_before_its_handler(string filter, string value)
    {
        Assert.Fail("TODO(hardslice): give QueryNameValidator the rule of the format of each text filter of the route, such as Matches(...), then replace \"refused-value\" in each case above with a value of its filter that the route matches and that the rule refuses, give the filter a value that the rule accepts in RouteWith, and remove this line.");
        await using var app = new AppFactory(database);

#if (HasQueryStringFilters)
        var response = await app.CreateClient().GetAsync(RouteWith(filter, value) + QueryString, TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().GetAsync(RouteWith(filter, value), TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestContext.Current.CancellationToken);
        problem.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe([filter]);
    }
#endif
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();

#if (HasRouteFilters && HasQueryStringFilters)
        var response = await anonymous.GetAsync(RouteWith() + QueryString, TestContext.Current.CancellationToken);
#elif (HasRouteFilters)
        var response = await anonymous.GetAsync(RouteWith(), TestContext.Current.CancellationToken);
#else
        var response = await anonymous.GetAsync(Route + QueryString, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#elif (ResultIsComputed)
    [Fact]
#if (ResultIsComputedMany)
    public async Task Computes_its_dtos()
#else
    public async Task Computes_its_dto()
#endif
    {
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync(Route, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
#if (ResultIsComputedMany)
        var dtos = await response.Content.ReadFromJsonAsync<ResultDtoName[]>(TestContext.Current.CancellationToken);
        dtos.ShouldNotBeNull();
        Assert.Fail("TODO(hardslice): assert each ResultDtoName of the list that the handler computes, and their order.");
#else
        var dto = await response.Content.ReadFromJsonAsync<ResultDtoName>(TestContext.Current.CancellationToken);
        dto.ShouldNotBeNull();
        Assert.Fail("TODO(hardslice): assert each value of ResultDtoName that the handler computes.");
#endif
    }
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();

        var response = await anonymous.GetAsync(Route, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#else
    [Fact]
    public async Task Lists_a_stored_aggregate_as_its_dto()
    {
        var id = await StoreAggregateName();
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync(Route, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dtos = await response.Content.ReadFromJsonAsync<ResultDtoName[]>(TestContext.Current.CancellationToken);
        dtos.ShouldNotBeNull();
        dtos.Select(dto => dto.Id).ShouldContain(id);
        Assert.Fail("TODO(hardslice): assert the values of ResultDtoName that the use case reads, and its filter and order if any.");
    }
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();

        var response = await anonymous.GetAsync(Route, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#endif
#if (!ResultIsComputed)

#if (ResultIsSummary || ResultIsPage || ReadsSingleton)
    // Stores, outside the application, the AggregateName that the query reads in the database <isolated>, and returns its identifier.
    private static async Task<Guid> StoreAggregateName(IsolatedDatabase isolated)
    {
        await using var db = isolated.CreateDbContext();
#else
    // Stores, outside the application, the AggregateName that the query reads, and returns its identifier.
    private async Task<Guid> StoreAggregateName()
    {
        await using var db = database.CreateDbContext();
#endif
        throw new NotImplementedException(
            "TODO(hardslice): create the AggregateName through the factory method of its aggregate, add it to db.Set<AggregateName>(), "
            + "save it with db.SaveChangesAsync(TestContext.Current.CancellationToken) and return its identifier.");
    }
#endif
#if (ResultIsPage)

    // Reads page <page> of the request of PageRoute.
    private static async Task<ResultPageName> ReadPage(AppFactory app, int page)
    {
        var response = await app.CreateClient().GetAsync(PageRoute(page), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ResultPageName>(TestContext.Current.CancellationToken)).ShouldNotBeNull();
    }
#endif
}
