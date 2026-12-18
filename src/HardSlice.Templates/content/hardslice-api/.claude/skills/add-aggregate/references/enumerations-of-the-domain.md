# Enumerations of the domain

An enumeration of the domain, such as the level of a source or the status of an order, is written by hand in a file of its own, `src/MyApp.Domain/<Module>/<Name>.cs`, next to the value objects of its module, before the value objects that hold it: the templates know the types of a module by their file names, and `hardslice-value-object` takes a type of the domain without tests of its own, other than an identifier, as an enumeration. Give each member an explicit value starting at 1, so that `default`, 0, is never a valid member:

```csharp
public enum InterpretationLevel
{
    Literal = 1,
    Derived = 2,
    Estimated = 3,
}
```

A value object or an entity that holds one refuses a value that it does not define, cast from a number such as `(InterpretationLevel)7`, with `Enum.IsDefined` and a `DomainException`, and its test builds it with that value. `hardslice-value-object` writes both for a field of an enumeration, its test with `(InterpretationLevel)(-1)`: write them by hand in an entity, or for a field added later. An enumeration implements no contract: no rule gives it a role (HS901).
