# Child entities

1. The aggregate must exist, with its mapping `src/MyApp/Features/<Module>/<Aggregate>Configuration.cs`. If it does not, generate it first as above.
2. Choose how the child is tied to its root:
   - held by its root, the default: the root holds its children in a collection, loads and saves them with itself, and checks the rules of the whole aggregate, such as a maximum number of lines. Choose it while a root holds a bounded number of children;
   - holding the identifier of its root, with `--link id`: the form of a collection too large to load with its root, such as millions of rows. The root holds nothing of it, a command writes the children of one root apart from it, and a query reads them by the identifier of the root. HS008 then knows no owner for the child and reports nothing on it: hold any other aggregate by its identifier all the same.
3. Generate it, with `--table <Table>` only when the table is not the name of the child followed by `s`. A child held by its root gives the same name to the collection of the root:

   ```text
   dotnet new hardslice-entity --project src/MyApp/MyApp.csproj --module <Module> --aggregate <Aggregate> --name <Entity>
   dotnet new hardslice-entity --project src/MyApp/MyApp.csproj --module <Module> --aggregate <Aggregate> --name <Entity> --link id
   ```

   It refuses an unknown module or aggregate, and a name that the module already maps. The mapping of the child, `<Entity>Configuration.cs`, lives next to the mapping of its root, one file per entity. The identifier of the root is stored through `<Aggregate>IdConverter`, a `ValueConverter` in the same folder that the first child creates and the next ones reuse: the mapping of the root may use it too, with `HasConversion<<Aggregate>IdConverter>()`. Never write a second converter for the same identifier.
4. For a child held by its root, add to the root the private list and its read-only view that the template prints, under these names: until the root declares them, EF Core cannot build the model and the check fails. Then add a method of the root for each change of the collection, such as `AddLine`, which builds the child with its factory method and checks the rules of the whole aggregate, and test these methods in the tests of the root. Never add, change nor remove a child from outside its root.
5. Complete the child as steps 4 to 6 complete a root: its factory method named after the business fact, its rules, the `TODO(hardslice):` marker of `tests/MyApp.Tests/Domain/<Module>/<Entity>Tests.cs`, and the mapping of its state.
6. Add the migration that the template printed, as step 7 says: it must create the table of the child, with its foreign key to the table of the root, and nothing else. Add the mapping of the child to the entry of its module in `AGENTS.md`, then run the check.
