using MyApp.Domain.ModuleName;
#if (HasOtherModuleField)
FieldUsings
#endif

namespace MyApp.Tests.Domain.ModuleName;

// The samples that the tests of the value objects of module ModuleName share: one valid value of each type of its domain, built anew at
// each call, whose values agree with each other, so that the rules between the types that compose each other pass. Write them on round
// figures, and compute by hand in a comment what their rules give. dotnet new hardslice-value-object --samples SamplesClassName calls,
// for the valid value of each field of a type of the domain, the method named after that type.
internal static class SamplesClassName
{
SampleMethods}
