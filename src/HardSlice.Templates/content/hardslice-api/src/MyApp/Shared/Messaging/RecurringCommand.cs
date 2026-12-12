using System.Globalization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace MyApp.Shared.Messaging;

public static class RecurringCommandServiceCollectionExtensions
{
    // The longest delay a timer accepts, about 49 days.
    internal static readonly TimeSpan LongestDelay = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    // Sends a new TCommand through IMediator every interval, the first one an interval after the application starts, for a
    // periodic task such as collecting a feed or purging old rows. The module of the command registers it, beside its handler.
    // The configuration key <section>:Interval, such as Realtime:CollectRealtimeFeeds:Interval, replaces the interval passed
    // here: an invalid one stops the start of the application. label names the task for a person, such as on a page of the
    // tasks that IRecurringTaskStatus lists: the name of the command by default.
    public static IServiceCollection AddRecurringCommand<TCommand, TResponse>(this IServiceCollection services, string section, TimeSpan interval, string? label = null)
        where TCommand : ICommand<TResponse>, new() =>
        services.AddRecurringCommand<TCommand, TResponse>(section, RecurringSchedule.Every(interval), label);

    // Sends a new TCommand through IMediator at each instant of the schedule, such as every night at 04:30 in America/Toronto
    // with RecurringSchedule.DailyAt(new TimeOnly(4, 30), "America/Toronto"), once at start with RecurringSchedule.AtStart(), and
    // sends it again after a failed cycle with WithRetries. Any command without parameter: a system command that only the
    // application sends, or a command that its endpoint also sends. The keys Interval, DailyAt, TimeZone, RetryDelay, Retries and
    // AtStart of the configuration section replace the values passed here, such as Schedule:ImportNightlySchedule:DailyAt: an
    // invalid one stops the start of the application. Before each send, the IRecurringCommandCondition<TCommand> that the module
    // registers decide whether it goes, and after each cycle, every IRecurringCycleJournal of the application hears how it ended.
    public static IServiceCollection AddRecurringCommand<TCommand, TResponse>(this IServiceCollection services, string section, RecurringSchedule schedule, string? label = null)
        where TCommand : ICommand<TResponse>, new()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(schedule);
        if (label is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(label);
        if (services.Any(service => service.ServiceType == typeof(IHostedService)
            && service.ImplementationType == typeof(RecurringCommandService<TCommand, TResponse>)))
        {
            throw new InvalidOperationException(
                $"AddRecurringCommand: {typeof(TCommand).Name} is already sent at regular intervals. Register it once, with one schedule.");
        }

        var command = typeof(TCommand).Name;
        var after = schedule.RunsAfter?.Name;
        services.AddOptions<RecurringCommandOptions<TCommand>>()
            .Configure(options =>
            {
                options.Interval = schedule.Interval;
                options.DailyAt = schedule.TimeOfDay;
                options.TimeZone = schedule.TimeZone;
                options.RetryDelay = schedule.RetryDelay;
                options.Retries = schedule.Retries;
                options.AtStart = schedule.SendsAtStart;
                options.After = schedule.RunsAfter;
            })
            .BindConfiguration(section)
            .Validate(
                options => (options.Interval is null) != (options.DailyAt is null) || (options.Interval is null && options.AtStart),
                $"{section}: {command} is sent either every {section}:Interval or every day at {section}:DailyAt, so exactly one of them is set, "
                + $"or once at start only, with {section}:AtStart and neither of them.")
            .Validate(
                options => options.Interval is null || (options.Interval > TimeSpan.Zero && options.Interval <= LongestDelay),
                $"{section}:Interval, the interval of {command}, must be longer than zero and at most {LongestDelay}.")
            .Validate(
                options => options.DailyAt is null ? options.TimeZone is null : RecurringSchedule.FindTimeZone(options.TimeZone) is not null,
                $"{section}:TimeZone, the time zone of {command}, must be the IANA id of a time zone of this machine, such as America/Toronto or UTC, "
                + $"and is set with {section}:DailyAt only.")
            .Validate(
                options => options.Retries >= 0 && (options.Retries == 0 || (options.RetryDelay > TimeSpan.Zero && options.RetryDelay <= LongestDelay)),
                $"{section}:Retries, the number of times {command} is sent again after a failed cycle, must be zero or more, and {section}:RetryDelay, "
                + $"the delay between two of them, longer than zero and at most {LongestDelay} when there are any.")
            .Validate(
                options => options.After is null || options.AtStart,
                $"{section}:AtStart: the cycle at start of {command} comes after the one of {after}, so {section}:AtStart stays true.")
            .ValidateOnStart();
        services.TryAddScoped<RecurringCycleContext>();
        services.TryAddSingleton<RecurringTasks>();
        services.TryAddSingleton<IRecurringTaskStatus>(provider => provider.GetRequiredService<RecurringTasks>());
        services.AddSingleton(new RecurringTaskRegistration(
            typeof(TCommand),
            label ?? command,
            provider => provider.GetRequiredService<IOptions<RecurringCommandOptions<TCommand>>>().Value.ToSchedule()));
        return services.AddHostedService<RecurringCommandService<TCommand, TResponse>>();
    }
}

// When AddRecurringCommand sends its command: every interval from the start of the application, or every day at a local time of
// a time zone, or once when the application starts, and how many times it sends it again after a failed cycle. A local time that a
// change of the clocks skips moves forward by the length of the change, such as 02:30 to 03:30, and one that the clocks repeat is
// sent once, at its first instant.
public sealed record RecurringSchedule
{
    private RecurringSchedule()
    {
    }

    public TimeSpan? Interval { get; private init; }

    // The local time of a daily schedule, in TimeZone.
    public TimeOnly? TimeOfDay { get; private init; }

    // The IANA id of the time zone of TimeOfDay, such as America/Toronto, or UTC.
    public string? TimeZone { get; private init; }

    public TimeSpan? RetryDelay { get; private init; }

    public int Retries { get; private init; }

    // Whether the command is sent once when the application starts: before the first instant of the schedule with AlsoAtStart, or
    // alone with AtStart, whose schedule has neither Interval nor TimeOfDay.
    public bool SendsAtStart { get; private init; }

    // The command whose cycle at start comes before the one of this schedule, set by After.
    public Type? RunsAfter { get; private init; }

    // Whether the cycle at start is the only one: RecurringSchedule.AtStart().
    public bool AtStartOnly => Interval is null && TimeOfDay is null;

    public static RecurringSchedule Every(TimeSpan interval) => new() { Interval = interval };

    public static RecurringSchedule DailyAt(TimeOnly time, string timeZone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone);
        return new() { TimeOfDay = time, TimeZone = timeZone };
    }

    // Sends the command once when the application starts, and never again until the next start, with its retries, its conditions
    // and its journal: such as the reference data that a module declares in its code and creates when the database misses them.
    // The command finds what a previous start created and writes nothing then.
    public static RecurringSchedule AtStart() => new() { SendsAtStart = true };

    // After a failed cycle, sends the command again at most retries times, delay apart, then waits for the next instant of the
    // schedule after the last one. A retry that succeeds ends the retries.
    public RecurringSchedule WithRetries(TimeSpan delay, int retries) => this with { RetryDelay = delay, Retries = retries };

    // Also sends the command once when the application starts, such as an import that must not wait for the night: a cycle
    // like the others, which the conditions of the command may hold back and the retries send again.
    public RecurringSchedule AlsoAtStart() => this with { SendsAtStart = true };

    // Starts the cycle at start once the cycle at start of TCommand, another command that AddRecurringCommand sends at start, has
    // ended, its retries included, whether it succeeded, failed or was held back: such as reminders that read the data that a reset
    // at start writes. The application refuses to start when TCommand has no cycle at start or when two commands wait for each
    // other. When the service of TCommand does not run, as in a test that keeps only this one, the cycle at start goes at once.
    // A module never names the command of another one here (HS012): it calls an extension of RecurringSchedule that the contract of
    // the other module declares, as the skill add-slice shows.
    public RecurringSchedule After<TCommand>() => this with { RunsAfter = typeof(TCommand) };

    internal RecurringSchedule WithRunsAfter(Type? command) => this with { RunsAfter = command };

    public override string ToString() =>
        (Interval is { } interval
            ? $"every {interval}" + (SendsAtStart ? ", and once at start" : "")
            : TimeOfDay is { } time
                ? "every day at " + time.ToString("HH':'mm", CultureInfo.InvariantCulture) + " in " + TimeZone + (SendsAtStart ? ", and once at start" : "")
                : "once at start")
        + (RunsAfter is { } after ? $" after the cycle at start of {after.Name}" : "")
        + (Retries > 0 ? $", sent again at most {Retries} times {RetryDelay} apart after a failed cycle" : "");

    // The first instant of the schedule after after: on the grid of Interval from start, or the next TimeOfDay of the time zone.
    // A schedule at start only has none.
    internal DateTimeOffset NextAfter(DateTimeOffset start, DateTimeOffset after)
    {
        if (AtStartOnly)
            throw new InvalidOperationException($"{this} has no instant after the start.");
        if (Interval is { } interval)
            return after < start ? start + interval : start + TimeSpan.FromTicks(interval.Ticks * ((after - start).Ticks / interval.Ticks + 1));

        var zone = FindTimeZone(TimeZone) ?? throw new InvalidOperationException($"No time zone {TimeZone} on this machine.");
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(after, zone).DateTime);
        for (var days = 0; days <= 2; days++)
        {
            var instant = InstantOf(day.AddDays(days), TimeOfDay!.Value, zone);
            if (instant > after)
                return instant;
        }

        throw new InvalidOperationException($"No instant of {this} within two days of {after:O}.");
    }

    internal static TimeZoneInfo? FindTimeZone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return null;
        }
    }

    private static DateTimeOffset InstantOf(DateOnly day, TimeOnly time, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(time, DateTimeKind.Unspecified);
        // A skipped time is read with the offset before the change, the standard one: 02:30 becomes 03:30 when the clocks go
        // forward an hour. A repeated time takes its larger offset, the first of its two instants.
        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}

// The schedule of one recurring command, bound from its configuration section.
internal sealed class RecurringCommandOptions<TCommand>
{
    public TimeSpan? Interval { get; set; }

    public TimeOnly? DailyAt { get; set; }

    public string? TimeZone { get; set; }

    public TimeSpan? RetryDelay { get; set; }

    public int Retries { get; set; }

    public bool AtStart { get; set; }

    // Set by the code only, never by the configuration, which binds public properties alone.
    internal Type? After { get; set; }

    public RecurringSchedule ToSchedule()
    {
        var schedule = Interval is { } interval
            ? RecurringSchedule.Every(interval)
            : DailyAt is { } time ? RecurringSchedule.DailyAt(time, TimeZone!) : RecurringSchedule.AtStart();
        schedule = AtStart ? schedule.AlsoAtStart() : schedule;
        schedule = schedule.WithRunsAfter(After);
        return Retries > 0 ? schedule.WithRetries(RetryDelay!.Value, Retries) : schedule;
    }
}

// Decides whether a cycle of AddRecurringCommand sends TCommand, such as a key the command needs that is not set, or an import at
// start that a version already stored makes useless. It lives in the folder of the slice of TCommand, named <Slice>Condition, and
// its module registers it beside the handler with .AddScoped<IRecurringCommandCondition<TCommand>, TCondition>(). Before each
// send, the service resolves every condition of the command in a scope of their own: the first reason ends the cycle without
// sending the command, logged once until the reason changes or the command is sent again. A condition reads its options, or the
// database through AppDbContext, and never writes: what the cycle does is the work of the command. A query that loads an entity
// starts with AsNoTracking(), and a read that loads none, such as AnyAsync, CountAsync or a projection to values, needs none (HS006).
public interface IRecurringCommandCondition<TCommand>
{
    // Null to send the command at this cycle, or why it is not sent, such as "NextRip:ApiKey is not set". A condition that throws
    // fails the cycle, as a failed command does.
    Task<string?> CheckAsync(RecurringCycle cycle, CancellationToken cancellationToken);
}

// The cycle that a condition decides on, and that the handler of the command reads from RecurringCycleContext: its instant,
// whether it is the cycle at start of RecurringSchedule.AlsoAtStart or one of its retries, and the number of the retry it sends,
// 0 for the first send of the cycle. A condition that only applies at start, such as an import that must not wait for the night
// when no version covers the day, returns null when AtStart is false.
public sealed record RecurringCycle(DateTimeOffset Due, bool AtStart, int Retry);

// The cycle of AddRecurringCommand that sent the command of this scope. A handler that dates what it records by the schedule,
// such as a trace or a report, rather than by the clock, injects it and reads Current.Due: the instant of the cycle, which a read
// of TimeProvider after a slow call would move. Current is null for a command sent any other way, by its endpoint or through
// IMediator outside the service. AddRecurringCommand registers it, scoped, and the service fills it in the scope of each send,
// before the command enters the pipeline, so the reactions to its domain events see the same cycle.
public sealed class RecurringCycleContext
{
    public RecurringCycle? Current { get; internal set; }
}

// How a cycle of AddRecurringCommand ended: the command, by the name of its type, the cycle (its instant Due, whether it is the cycle
// at start, and its Retry, 0 for the first send), when it started and ended, and its outcome: sent and succeeded, held back by a
// condition for HeldBecause, or failed with Failure, thrown by a condition, the command or its commit.
public sealed record RecurringCycleEnd(string Command, RecurringCycle Cycle, DateTimeOffset StartedAt, DateTimeOffset EndedAt, string? HeldBecause, Exception? Failure)
{
    public RecurringCycleOutcome Outcome =>
        Failure is not null ? RecurringCycleOutcome.Failed : HeldBecause is not null ? RecurringCycleOutcome.Held : RecurringCycleOutcome.Succeeded;

    public TimeSpan Duration => EndedAt - StartedAt;
}

public enum RecurringCycleOutcome
{
    Succeeded,
    Held,
    Failed,
}

// Hears the end of each cycle of every command that AddRecurringCommand sends, the cycles that a condition holds back included,
// which never reach the pipeline of the command: a durable trace of the cycles, such as a table of the runs of the tasks that a
// module writes and a page of the administration reads. The module that owns that trace implements it and registers it, scoped or
// singleton, with .AddScoped<IRecurringCycleJournal, TJournal>(). The service resolves every journal in a scope of its own once the
// transaction of the command has committed or rolled back, before it logs a failure and waits for the next cycle: a journal
// injects AppDbContext and saves its row there, never in the transaction of the command, so a failed cycle leaves its trace. An
// exception of a journal is logged and changes nothing of the schedule.
public interface IRecurringCycleJournal
{
    Task RecordAsync(RecurringCycleEnd end, CancellationToken cancellationToken);
}

// A command that AddRecurringCommand sends: the name of its type, its label, its schedule as the configuration sets it, and the
// cycle that its service waits for or runs now, Running then: its instant, whether it is the cycle at start, and its retry. Next is
// null while the service does not run, such as under AppFactory, which starts no hosted service, and once a schedule at start only
// has ended its cycle.
public sealed record RecurringTask(string Command, string Label, RecurringSchedule Schedule, RecurringCycle? Next, bool Running);

// Every command that AddRecurringCommand sends, in the order of their registrations, such as a page of the tasks of the application
// with the next instant of each. Registered as a singleton by AddRecurringCommand.
public interface IRecurringTaskStatus
{
    IReadOnlyList<RecurringTask> Tasks { get; }
}

// What AddRecurringCommand registers for IRecurringTaskStatus: the command, its label and how to read its schedule.
internal sealed record RecurringTaskRegistration(Type Command, string Label, Func<IServiceProvider, RecurringSchedule> Schedule);

// The tasks of IRecurringTaskStatus, which their services keep up to date, and the end of each cycle at start, which a cycle at
// start of RecurringSchedule.After waits for. Built when the first service or reader resolves it: it checks that each command that
// a cycle at start waits for is sent at start, and that no two commands wait for each other.
internal sealed class RecurringTasks : IRecurringTaskStatus
{
    private readonly Entry[] _entries;

    public RecurringTasks(IEnumerable<RecurringTaskRegistration> registrations, IServiceProvider services)
    {
        _entries = [.. registrations.Select(registration => new Entry(registration.Command, registration.Label, registration.Schedule(services)))];
        foreach (var entry in _entries)
        {
            var chain = new List<Type> { entry.Command };
            for (var current = entry; current.Schedule.RunsAfter is { } after;)
            {
                var waited = Array.Find(_entries, other => other.Command == after)
                    ?? throw new InvalidOperationException(
                        $"AddRecurringCommand: the cycle at start of {current.Command.Name} comes after the one of {after.Name}, which AddRecurringCommand does not send. "
                        + $"Register {after.Name} with a cycle at start, or remove After<{after.Name}>().");
                if (!waited.Schedule.SendsAtStart)
                {
                    throw new InvalidOperationException(
                        $"AddRecurringCommand: the cycle at start of {current.Command.Name} comes after the one of {after.Name}, which has none. "
                        + $"Send {after.Name} at start too, with AlsoAtStart() or AtStart(), or remove After<{after.Name}>().");
                }

                if (chain.Contains(after))
                {
                    throw new InvalidOperationException(
                        $"AddRecurringCommand: the cycles at start of {string.Join(" after ", chain.Select(type => type.Name))} after {after.Name} wait for each other. "
                        + "Remove one of their After<TCommand>().");
                }

                chain.Add(after);
                current = waited;
            }
        }
    }

    public IReadOnlyList<RecurringTask> Tasks => [.. _entries.Select(entry => entry.ToTask())];

    internal Entry Of(Type command) =>
        Array.Find(_entries, entry => entry.Command == command) ?? throw new InvalidOperationException($"AddRecurringCommand did not register {command.Name}.");

    internal sealed class Entry(Type command, string label, RecurringSchedule schedule)
    {
        private readonly Lock _lock = new();
        private RecurringCycle? _next;
        private bool _running;

        public Type Command { get; } = command;

        public RecurringSchedule Schedule { get; } = schedule;

        // Whether the service of the command started with the host, which AppFactory never does but for KeepHostedService.
        public bool Started { get; set; }

        // Completed once the cycle at start has ended, its retries included, or once the service stops.
        public TaskCompletionSource AtStartEnded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Waits(RecurringCycle? next)
        {
            lock (_lock)
                (_next, _running) = (next, false);
        }

        public void Runs(RecurringCycle cycle)
        {
            lock (_lock)
                (_next, _running) = (cycle, true);
        }

        public RecurringTask ToTask()
        {
            lock (_lock)
                return new RecurringTask(Command.Name, label, Schedule, _next, _running);
        }
    }
}

// What RecurringCommandService tells the integration tests that watch it, through RecurringCommandCycles: the application
// registers none. Each cycle end reaches the monitors after the journals and IRecurringTaskStatus heard of it.
internal interface IRecurringCommandMonitor<TCommand, TResponse>
{
    // The instant of the next cycle, before the service waits for it.
    void Waiting(DateTimeOffset due);

    void Completed(TResponse response);

    void Failed(Exception exception);

    // A condition held the command back: it was not sent, and the next instant of the schedule comes.
    void Held(string reason);

    // The schedule has no next cycle: RecurringSchedule.AtStart ended its cycle at start.
    void Ended()
    {
    }
}

// Sends a new TCommand at each instant of its schedule, on the TimeProvider of the container, each time in a scope of its own,
// as an HTTP request would: the command goes through the whole pipeline, its transaction included. A failed cycle is logged and
// sent again as many times as the schedule retries it, then the next instant of the schedule comes: the application keeps
// running. A cycle that a condition holds back sends nothing and is not retried: the next instant of the schedule comes. Cycles
// never overlap: a cycle that ends after the next instant is followed at once by one cycle, and the schedule goes on from there.
// A schedule at start only ends its service after its cycle at start. The integration tests start it with
// AppFactory.KeepHostedService only.
internal sealed class RecurringCommandService<TCommand, TResponse>(
    IServiceScopeFactory scopes,
    TimeProvider timeProvider,
    IOptions<RecurringCommandOptions<TCommand>> options,
    RecurringTasks tasks,
    IHostApplicationLifetime lifetime,
    IEnumerable<IRecurringCommandMonitor<TCommand, TResponse>> monitors,
    ILogger<RecurringCommandService<TCommand, TResponse>> logger) : BackgroundService
    where TCommand : ICommand<TResponse>, new()
{
    private readonly RecurringTasks.Entry _task = tasks.Of(typeof(TCommand));
    private RecurringSchedule _schedule = null!;
    private DateTimeOffset _start;
    private RecurringCycle? _first;

    // The instants are fixed from the start of the host, before ExecuteAsync runs in the background: a clock advanced right
    // after the start never misses the first one, and IRecurringTaskStatus tells it from then on.
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _schedule = options.Value.ToSchedule();
        _start = timeProvider.GetUtcNow();
        _first = _schedule.SendsAtStart ? new RecurringCycle(_start, true, 0) : NextOf(_start);
        _task.Started = true;
        _task.Waits(_first);
        return base.StartAsync(cancellationToken);
    }

    // A host stopped before ExecuteAsync runs, which .NET starts on a thread of the pool, never enters it: its finally never runs,
    // so the status forgets the cycle here too, and a cycle at start that waits for this one goes on.
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await base.StopAsync(cancellationToken);
        }
        finally
        {
            _task.Waits(null);
            _task.AtStartEnded.TrySetResult();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var schedule = _schedule;
        var command = typeof(TCommand).Name;
        logger.LogInformation("{Command} is sent {Schedule}", command, schedule);
        var cycle = _first;
        string? held = null;
        try
        {
            if (schedule.RunsAfter is { } after)
                await WaitForTheCycleAtStartOfAsync(after, stoppingToken);

            while (cycle is not null)
            {
                cycle = cycle with { Due = await WaitAsync(cycle.Due, stoppingToken) };
                _task.Runs(cycle);
                var startedAt = timeProvider.GetUtcNow();
                var (reason, failure) = await CheckAsync(cycle, stoppingToken);
                var response = default(TResponse);
                if (reason is null && failure is null)
                {
                    if (held is not null)
                        logger.LogInformation("{Command} is sent again: its conditions hold", command);
                    held = null;
                    (response, failure) = await SendAsync(cycle, stoppingToken);
                }

                await JournalAsync(new RecurringCycleEnd(command, cycle, startedAt, timeProvider.GetUtcNow(), reason, failure), stoppingToken);
                RecurringCycle? next;
                if (reason is not null)
                {
                    // Logged once for the same reason: a key missing for days would otherwise fill the logs.
                    if (reason != held)
                        logger.LogInformation("{Command} is not sent: {Reason}", command, reason);
                    held = reason;
                    next = NextOf(cycle.Due);
                }
                else if (failure is null)
                {
                    if (cycle.Retry > 0)
                        logger.LogInformation("{Command} succeeded at retry {Retry} of {Retries}", command, cycle.Retry, schedule.Retries);
                    next = NextOf(cycle.Due);
                }
                else if (cycle.Retry < schedule.Retries)
                {
                    next = cycle with { Due = cycle.Due + schedule.RetryDelay!.Value, Retry = cycle.Retry + 1 };
                    logger.LogError(failure, "{Command} failed: retry {Retry} of {Retries} is sent in {Delay}", command, next.Retry, schedule.Retries, DelayUntil(next.Due));
                }
                else
                {
                    next = NextOf(cycle.Due);
                    if (next is null)
                        logger.LogError(failure, "{Command} failed: its schedule sends it at start only, so it is sent again when the application starts again", command);
                    else
                        logger.LogError(failure, "{Command} failed: the next one is sent in {Delay}", command, DelayUntil(next.Due));
                }

                _task.Waits(next);
                if (cycle.AtStart && next is not { AtStart: true })
                    _task.AtStartEnded.TrySetResult();
                foreach (var monitor in monitors)
                {
                    if (reason is not null)
                        monitor.Held(reason);
                    else if (failure is not null)
                        monitor.Failed(failure);
                    else
                        monitor.Completed(response!);
                }

                cycle = next;
            }

            foreach (var monitor in monitors)
                monitor.Ended();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The application stops.
        }
        finally
        {
            _task.Waits(null);
            _task.AtStartEnded.TrySetResult();
        }
    }

    // The cycle at the first instant of the schedule after after, which no retry sends, or none for a schedule at start only.
    private RecurringCycle? NextOf(DateTimeOffset after) => _schedule.AtStartOnly ? null : new(_schedule.NextAfter(_start, after), false, 0);

    // Waits until the cycle at start of the command after has ended, once every service of the host has started: one that does not
    // run, such as in a test that keeps only this service, is not waited for.
    private async Task WaitForTheCycleAtStartOfAsync(Type after, CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using (lifetime.ApplicationStarted.Register(() => started.TrySetResult()))
            await started.Task.WaitAsync(stoppingToken);

        var other = tasks.Of(after);
        if (!other.Started)
        {
            logger.LogInformation("{Command} is sent at start without waiting for {After}, whose service does not run", typeof(TCommand).Name, after.Name);
            return;
        }

        await other.AtStartEnded.Task.WaitAsync(stoppingToken);
    }

    // Waits for due, or not at all when it has passed: that late cycle is due now, and the schedule goes on from it. The timer
    // starts before the monitors hear of due, so a test that moves its clock to due once it heard of it always wakes the service.
    private async Task<DateTimeOffset> WaitAsync(DateTimeOffset due, CancellationToken stoppingToken)
    {
        var now = timeProvider.GetUtcNow();
        if (due <= now)
            due = now;
        var delay = due > now ? Task.Delay(due - now, timeProvider, stoppingToken) : Task.CompletedTask;
        foreach (var monitor in monitors)
            monitor.Waiting(due);
        await delay;
        return due;
    }

    // The first reason of a condition of the command not to send it, or the exception that failed a condition, or neither, in a
    // scope of their own: a condition never shares the change tracker nor the transaction of the command.
    private async Task<(string? Reason, Exception? Failure)> CheckAsync(RecurringCycle cycle, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            foreach (var condition in scope.ServiceProvider.GetServices<IRecurringCommandCondition<TCommand>>())
            {
                if (await condition.CheckAsync(cycle, stoppingToken) is { } reason)
                    return (string.IsNullOrWhiteSpace(reason) ? $"{condition.GetType().Name} gives no reason" : reason, null);
            }

            return (null, null);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            return (null, exception);
        }
    }

    // The response of the command, or the exception that failed the cycle, once its transaction has committed or rolled back.
    private async Task<(TResponse? Response, Exception? Failure)> SendAsync(RecurringCycle cycle, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<RecurringCycleContext>().Current = cycle;
            return (await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new TCommand(), stoppingToken), null);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            // Since .NET 8, an exception that leaves ExecuteAsync stops the host. The command has no parameter, so its
            // exception quotes no value of a request.
            return (default, exception);
        }
    }

    // Tells each journal of the application how the cycle ended, in a scope of their own, outside the transaction of the command.
    private async Task JournalAsync(RecurringCycleEnd end, CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        IEnumerable<IRecurringCycleJournal> journals;
        try
        {
            journals = [.. scope.ServiceProvider.GetServices<IRecurringCycleJournal>()];
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(exception, "The journals did not record the cycle of {Command} due at {Due}", end.Command, end.Cycle.Due);
            return;
        }

        foreach (var journal in journals)
        {
            try
            {
                await journal.RecordAsync(end, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "{Journal} did not record the cycle of {Command} due at {Due}", journal.GetType().Name, end.Command, end.Cycle.Due);
            }
        }
    }

    // The delay until due, to the second, for the logs.
    private TimeSpan DelayUntil(DateTimeOffset due) =>
        TimeSpan.FromSeconds(Math.Max(0, Math.Round((due - timeProvider.GetUtcNow()).TotalSeconds)));
}
