# AgredoApplication.Maui.Onboarding

**English** · [Deutsch](https://github.com/Agredo/AgredoApplication.Maui.Onboarding/blob/main/README.de.md)

An onboarding for .NET MAUI that you describe instead of drawing it. Steps can depend on earlier answers, the progress survives closing the app, and an update only shows what is new.

## Setup

Requires .NET 11. Runs on Android 24+, iOS 15+, Mac Catalyst 15+, Windows 10.0.19041+ and plain `net11.0`, for example in Avalonia apps on Linux. Apps that target a newer Windows version can use the package too.

```
dotnet add package AgredoApplication.Maui.Onboarding
```

View models and services in projects of their own only need `AgredoApplication.Onboarding`, which does not know MAUI.

```csharp
builder.UseAgredoOnboarding(options =>
{
    options.Theme = OnboardingTheme.Light with { Accent = Colors.Teal };
});
```

Describe the flow:

```csharp
public static OnboardingFlow Create(IReminders reminders) => new("start",
    new InfoStep("welcome") { Visual = "welcome.png", Title = "Welcome!", Text = "Three questions and you are ready." },
    new ChoiceStep("goal",
        new ChoiceOption("strong", "Get stronger"),
        new ChoiceOption("calm", "Find some calm", "Yoga and stretching"))
    {
        Title = "What do you want?",
    },
    new ChoiceStep("tools", new ChoiceOption("bar", "Pull-up bar"), new ChoiceOption("bench", "Bench"))
    {
        Title = "What do you have at home?",
        IsMultiple = true,
        Minimum = 0,
        ShowWhen = answers => answers.IsChosen("goal", "strong"),
    },
    new NumberStep("days", minimum: 2, maximum: 5, start: 3) { Title = "How often per week?" },
    new ActionStep("reminder", _ => reminders.RequestAsync())
    {
        Title = "Shall we remind you?",
        ActionText = "Remind me",
        SucceededText = "All set.",
        FailedText = "Notifications are turned off. You can change that later.",
    });
```

Show it, for example in a view model:

```csharp
if (await onboarding.ShowIfDueAsync(flow) is { IsCompleted: true } result)
{
    var goal = result.Answers.Get("goal");
    var days = result.Answers.GetNumber("days");
}
```

`onboarding` is an `IOnboardingPresenter`. `ShowAsync(flow, isRepeated: true)` shows the flow again with the old answers filled in, for example from the settings.

## Steps

| Step | Shows |
|---|---|
| `InfoStep` | picture, title, text |
| `ChoiceStep` | one or several options, which may depend on earlier answers |
| `NumberStep` | a number with minus and plus |
| `TextStep` | a short text field |
| `ActionStep` | explains something and then does it, such as asking for a permission |
| `CustomStep` | your own view |

Every step knows `ShowWhen`, `IsOptional`, `NextText` and `Since`. For more, derive from `OnboardingStep`.

## Customizing

- **Look:** `OnboardingTheme` has colors, fonts, sizes, the transition (`Slide`, `Fade`, `None`) and the progress display (`Bar`, `Dots`, `Text`, `None`). `DarkTheme` is used in dark mode.
- **Button texts:** `options.Labels`. German and English are built in.
- **Texts from resources:** `Title = new StepText(() => Strings.Welcome)`.
- **Pictures and animations:** `options.CreateVisual = (name, context) => …` turns the name in `Visual` into any view.
- **A view for one kind of step:** `options.UseView<ChoiceStep>((step, context) => new MyChoiceView(step, context))`. This also works for a single step by its id. `StepViews` has the parts of the built-in views.
- **On a page of your own:** place an `OnboardingView` and set its `Session`, which `IOnboardingService.OpenAsync` returns.
- **Another place for the state:** register your own `IOnboardingStore` before `UseAgredoOnboarding`.

## Showing what is new

Raise `Version` of the flow and set `Since` of the new steps to that number. New users see everything, existing ones only the new steps. For people who used the app before it had an onboarding, call `IOnboardingService.MarkAsSeenAsync`.

## Structure

```
AgredoApplication.Onboarding        → steps, answers and state, no user interface
AgredoApplication.Maui.Onboarding   → views, themes, presentation
AgredoApplication.Onboarding.Tests  → xUnit v3
```

[UniFit](https://github.com/Agredo/UniFit) uses this framework.

## Publishing

Every merged pull request publishes both packages on nuget.org and creates a GitHub release. By default 0.1.0 is followed by 0.1.1. The labels `minor` and `major` raise that part instead, `no-release` publishes nothing, and changes to documentation alone publish nothing either. The workflow can also be started by hand.

## License

[MIT](https://github.com/Agredo/AgredoApplication.Maui.Onboarding/blob/main/LICENSE)
