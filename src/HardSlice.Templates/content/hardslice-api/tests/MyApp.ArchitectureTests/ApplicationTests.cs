using ArchUnitNET.Loader;

namespace MyApp.ArchitectureTests;

public sealed class ApplicationTests
{
    // A call to a params ReadOnlySpan<T> overload with many arguments, such as string.Join with ten, makes the compiler emit an
    // inline array, which ArchUnitNET reads through the generic methods of <PrivateImplementationDetails>.
    [Fact]
    public void Reads_the_types_that_a_type_uses_without_those_that_the_compiler_generates()
    {
        var probe = new ArchLoader().LoadAssemblies(typeof(InlineArrayProbe).Assembly).Build().Types
            .Single(type => type.FullName == typeof(InlineArrayProbe).FullName);

        var used = Application.TypesUsedBy(probe).ToList();

        used.ShouldContain(type => type.FullName == typeof(string).FullName);
        used.ShouldAllBe(type => type.Namespace.Length > 0 && !type.FullName.Contains('<'));
    }

    private static class InlineArrayProbe
    {
        public static string Join(string a, string b, string c, string d, string e, string f, string g, string h, string i, string j) =>
            string.Join("; ", a, b, c, d, e, f, g, h, i, j);
    }
}
