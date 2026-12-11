namespace MyApp.Shared.Messaging;

// The position of each pipeline behavior that Shared/Behaviors places, AddPipelineBehavior included: the mediator runs the behaviors
// of a request by position, the lowest outermost, whatever the order of their registrations. A behavior registered without a position,
// such as by AddScoped(typeof(IPipelineBehavior<,>), ...), keeps the place of its registration: it takes the position of the behavior
// with a position registered last before it, and runs after it, or first when none comes before it.
internal sealed record PipelineBehaviorPosition(Type Behavior, int Position);

internal sealed class PipelineBehaviorPositions(IEnumerable<PipelineBehaviorPosition> positions)
{
    private readonly Dictionary<Type, int> _positions = positions.ToDictionary(position => position.Behavior, position => position.Position);

    // The behaviors, given in the order of their registrations, in the order the request goes through them, outermost first.
    public IReadOnlyList<TBehavior> Order<TBehavior>(IEnumerable<TBehavior> behaviors) where TBehavior : notnull
    {
        var placed = new List<(TBehavior Behavior, int Position)>();
        var current = int.MinValue;
        foreach (var behavior in behaviors)
        {
            var type = behavior.GetType();
            if (_positions.TryGetValue(type.IsGenericType ? type.GetGenericTypeDefinition() : type, out var position))
                current = position;
            placed.Add((behavior, current));
        }

        // OrderBy is stable: behaviors at the same position keep the order of their registrations.
        return [.. placed.OrderBy(behavior => behavior.Position).Select(behavior => behavior.Behavior)];
    }
}
