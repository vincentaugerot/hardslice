# Concurrent changes

Two commands that change the same aggregate at the same time, from two requests, a recurring command and its endpoint, or two instances of the application, each load it, change their copy and save it. Without a check, the last commit overwrites the first without error. The concurrency token of the mapping is that check:

- `builder.Property<uint>("RowVersion").IsRowVersion();`, generated in `<Aggregate>Configuration.cs`, maps a shadow property on `xmin`, the system column that PostgreSQL changes at each update of a row. The domain knows nothing of it. EF Core updates the row of the root only while its `xmin` is the one it loaded: a command that changes an aggregate that another request changed since it loaded it saves nothing, and `TransactionBehavior` turns the `DbUpdateConcurrencyException` into a `ConflictException`, answered with 409, after rolling the whole command back. The caller reads the aggregate again and retries, and a recurring command retries at its next cycle, or at its next retry when its schedule has some.
- The token of the root covers its children held in its collection. A command that adds or changes only a child leaves the row of the root as it is, and EF Core would check no token: `AppDbContext` saves the tracked root of each child added, changed or removed, so that two commands that each add a line to the same order, each checking a maximum of lines, never both commit. The root must be loaded with its children, as a change of a child always is, through a method of the root. It also needs a column of its own besides its identifier: EF Core sends no update for a row without one, and the save of a root whose only state is its children fails with `The children of the aggregate <Aggregate> changed, but its mapping has no column besides its key and its concurrency token` until its mapping holds a state of the root.
- Children that hold the identifier of their root (`--link id`), and those written in bulk, are written apart from the root, which they leave as it is: its token does not cover them.
- The token never covers a creation: two commands that create the same aggregate rely on its unique index and the 409 of its violation. A merge that must never fail, such as a collection that enriches what a concurrent run stored and would lose its work on a 409, takes a transaction lock instead. `add-slice` details both.
- An aggregate mapped before its token, by hand or by an earlier template, gets the line `builder.Property<uint>("RowVersion").IsRowVersion();` in its mapping, then a migration of its own, `dotnet ef migrations add Add<Aggregate>ConcurrencyToken --project src/MyApp --output-dir Shared/Persistence/Migrations`. Its `AddColumn` of `xmin` creates nothing either: write above it the comment `// xmin is a system column of every PostgreSQL table: Npgsql generates no SQL for it, and this migration only records the concurrency token of <Aggregate>Configuration in the model.`, and add no SQL. Then add the test that the template generates for a new aggregate, in `tests/MyApp.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`, next to the other tests of its mapping, in a class that receives `PostgresDatabase database` and uses `Microsoft.EntityFrameworkCore`:

  ```csharp
  // The concurrency token of <Aggregate>Configuration, read from the model of AppDbContext.
  [Fact]
  public async Task Maps_the_RowVersion_of_<Aggregate>_on_xmin_as_its_concurrency_token()
  {
      await using var db = database.CreateDbContext();

      var version = db.Model.FindEntityType(typeof(<Aggregate>))?.FindProperty("RowVersion");

      version.ShouldNotBeNull("<Aggregate>Configuration maps no concurrency token: keep builder.Property<uint>(\"RowVersion\").IsRowVersion();.");
      version.IsShadowProperty().ShouldBeTrue(
          "<Aggregate> declares a property RowVersion, which takes the place of the concurrency token: rename it after its business meaning, such as Revision.");
      version.ClrType.ShouldBe(typeof(uint));
      version.IsConcurrencyToken.ShouldBeTrue();
      version.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
      version.GetColumnName().ShouldBe("xmin");
  }
  ```

The test of the model proves that the token is mapped: a migration that records its removal leaves the other tests green, those of the 409 aside, and this one fails. The integration test of the 409 comes with the first command that changes the aggregate, as `add-slice` says: it lets two commands load the aggregate before either saves, then asserts that one commits and the other throws `ConflictException`, the first one held before its commit by `app.HoldBeforeCommit<TCommand>()`.
