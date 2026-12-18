# The order of the cycles at start of two modules

`.After<TOtherCommand>()` names a command, a type of its slice, which HS012 refuses to another module. When the cycle at start of a module reads what the cycle at start of another one writes, such as the reminders of module `Reminders` after the reset of the demonstration data by module `DemoData`, the module whose cycle goes first declares the order in its contract, as an extension of `RecurringSchedule`, named after what its callers wait for:

```csharp
// src/MyApp/Features/DemoData/DemoDataSchedule.cs, in the public contract of module DemoData.
using MyApp.Features.DemoData.ResetDemoData;
using MyApp.Shared.Messaging;

namespace MyApp.Features.DemoData;

public static class DemoDataSchedule
{
    public static RecurringSchedule AfterTheDemoDataReset(this RecurringSchedule schedule) => schedule.After<ResetDemoDataCommand>();
}
```

The other module calls it on its schedule, with `using MyApp.Features.DemoData;`, and never names the command:

```csharp
// src/MyApp/Features/Reminders/RemindersModule.cs, in AddRemindersModule
services.AddRecurringCommand<SendRemindersCommand, int>(
    "Reminders:SendReminders", RecurringSchedule.DailyAt(new TimeOnly(8, 0), "Europe/Paris").AlsoAtStart().AfterTheDemoDataReset());
```

Both modules stay registered in `Program.cs`, in any order: the application refuses to start when the command that goes first has no cycle at start.
