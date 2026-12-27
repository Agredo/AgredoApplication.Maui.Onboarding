using AgredoApplication.Onboarding;
using Microsoft.Maui.Controls.Shapes;

namespace AgredoApplication.Maui.Onboarding;

/// <summary>The built-in views. The parts are public, so views of your own can reuse them.</summary>
public static class StepViews
{
    private const double SmallestTarget = 48;

    public static View Create(OnboardingStep step, StepContext context)
    {
        var body = new VerticalStackLayout { Spacing = context.Theme.Spacing };
        foreach (var part in Header(step, context))
        {
            body.Add(part);
        }

        switch (step)
        {
            case ChoiceStep choice:
                body.Add(Choices(choice, context));
                break;
            case NumberStep number:
                body.Add(Number(number, context));
                break;
            case TextStep text:
                body.Add(Input(text, context));
                break;
            case ActionStep action:
                body.Add(Action(action, context));
                break;
        }

        return body;
    }

    /// <summary>Picture, title and text, as far as the step has them.</summary>
    public static IEnumerable<View> Header(OnboardingStep step, StepContext context)
    {
        if (step.Visual is { } name && context.Options.CreateVisual(name, context) is { } visual)
        {
            visual.HeightRequest = context.Theme.VisualHeight;
            yield return visual;
        }

        if (!step.Title.IsEmpty)
        {
            yield return Title(step.Title.Value, context.Theme);
        }

        if (!step.Text.IsEmpty)
        {
            yield return Text(step.Text.Value, context.Theme);
        }
    }

    public static Label Title(string text, OnboardingTheme theme)
    {
        var label = new Label
        {
            Text = text,
            TextColor = theme.Text,
            FontSize = theme.TitleSize,
            FontFamily = theme.TitleFontFamily ?? theme.FontFamily,
            FontAttributes = theme.TitleFontFamily is null ? FontAttributes.Bold : FontAttributes.None,
        };
        SemanticProperties.SetHeadingLevel(label, SemanticHeadingLevel.Level1);
        return label;
    }

    public static Label Text(string text, OnboardingTheme theme, bool isSmall = false) => new()
    {
        Text = text,
        TextColor = isSmall ? theme.SecondaryText : theme.Text,
        FontSize = isSmall ? theme.SmallTextSize : theme.TextSize,
        FontFamily = theme.FontFamily,
    };

    public static Button PrimaryButton(string text, OnboardingTheme theme) => Button(text, theme, theme.Accent, theme.OnAccent);

    public static Button SecondaryButton(string text, OnboardingTheme theme)
    {
        var button = Button(text, theme, theme.Surface, theme.Text);
        button.BorderColor = theme.Stroke;
        button.BorderWidth = 1;
        return button;
    }

    public static Button QuietButton(string text, OnboardingTheme theme)
    {
        var button = Button(text, theme, Colors.Transparent, theme.SecondaryText);
        button.FontSize = theme.SmallTextSize;
        button.Padding = new Thickness(8);
        return button;
    }

    /// <summary>A card that can be chosen. All of it is a button, for the keyboard and the screen reader too.</summary>
    public static View Choice(ChoiceOption option, ChoiceStep step, StepContext context)
    {
        var theme = context.Theme;
        var texts = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        texts.Add(Text(option.Title.Value, theme));
        if (!option.Text.IsEmpty)
        {
            texts.Add(Text(option.Text.Value, theme, isSmall: true));
        }

        var content = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
            ColumnSpacing = theme.Spacing,
        };
        content.Add(texts);
        if (option.Visual is { } name && context.Options.CreateVisual(name, context) is { } visual)
        {
            visual.HeightRequest = visual.WidthRequest = SmallestTarget;
            content.Add(visual, 1);
        }

        var card = new Border
        {
            Content = content,
            Padding = new Thickness(16, 12),
            MinimumHeightRequest = SmallestTarget,
            StrokeThickness = 2,
            StrokeShape = new RoundRectangle { CornerRadius = theme.CornerRadius },
        };
        AutomationProperties.SetIsInAccessibleTree(card, false);
        var button = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = theme.CornerRadius };
        button.Clicked += (_, _) => step.Toggle(context.Answers, option.Id);

        void Show()
        {
            var isChosen = context.Answers.IsChosen(step.Id, option.Id);
            card.BackgroundColor = isChosen ? theme.SelectedSurface : theme.Surface;
            card.Stroke = isChosen ? theme.Accent : theme.Stroke;
            SemanticProperties.SetDescription(button, option.Title.Value);
            SemanticProperties.SetHint(button, isChosen ? context.Labels.Chosen() : option.Text.Value);
        }

        Show();
        context.Answers.Changed += (_, _) => Show();
        return new Grid { Children = { card, button } };
    }

    private static VerticalStackLayout Choices(ChoiceStep step, StepContext context)
    {
        var list = new VerticalStackLayout { Spacing = context.Theme.Spacing };
        foreach (var option in step.OptionsFor(context.Answers))
        {
            list.Add(Choice(option, step, context));
        }

        return list;
    }

    private static Grid Number(NumberStep step, StepContext context)
    {
        var theme = context.Theme;
        var value = Title(string.Empty, theme);
        value.HorizontalOptions = value.VerticalOptions = LayoutOptions.Center;
        var less = SecondaryButton("−", theme);
        var more = SecondaryButton("+", theme);
        SemanticProperties.SetDescription(less, context.Labels.Less());
        SemanticProperties.SetDescription(more, context.Labels.More());
        less.Clicked += (_, _) => step.Change(context.Answers, -1);
        more.Clicked += (_, _) => step.Change(context.Answers, 1);

        void Show()
        {
            var number = context.Answers.GetNumber(step.Id) ?? step.Minimum;
            value.Text = step.Format(number);
            less.IsEnabled = number > step.Minimum;
            more.IsEnabled = number < step.Maximum;
            less.Opacity = less.IsEnabled ? 1 : .4;
            more.Opacity = more.IsEnabled ? 1 : .4;
        }

        Show();
        context.Answers.Changed += (_, _) => Show();
        var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(64), new ColumnDefinition(GridLength.Star), new ColumnDefinition(64)] };
        grid.Add(less);
        grid.Add(value, 1);
        grid.Add(more, 2);
        return grid;
    }

    private static Entry Input(TextStep step, StepContext context)
    {
        var entry = new Entry
        {
            Text = context.Answers.Get(step.Id),
            Placeholder = step.Placeholder.Value,
            MaxLength = step.MaximumLength,
            TextColor = context.Theme.Text,
            PlaceholderColor = context.Theme.SecondaryText,
            FontSize = context.Theme.TextSize,
            FontFamily = context.Theme.FontFamily,
        };
        SemanticProperties.SetDescription(entry, step.Title.Value);
        entry.TextChanged += (_, change) => context.Answers.Set(step.Id, new[] { change.NewTextValue ?? string.Empty });
        return entry;
    }

    private static VerticalStackLayout Action(ActionStep step, StepContext context)
    {
        var button = SecondaryButton(step.ActionText.Value, context.Theme);
        var outcome = Text(string.Empty, context.Theme, isSmall: true);
        button.Clicked += async (_, _) =>
        {
            button.IsEnabled = false;
            await step.RunAsync(context.Answers);
            button.IsEnabled = true;
        };

        void Show()
        {
            var worked = step.Outcome(context.Answers);
            button.IsVisible = worked != true;
            outcome.Text = worked is null ? string.Empty : (worked.Value ? step.SucceededText : step.FailedText).Value;
            outcome.IsVisible = outcome.Text.Length > 0;
        }

        Show();
        context.Answers.Changed += (_, _) => Show();
        return new VerticalStackLayout { Spacing = context.Theme.Spacing, Children = { button, outcome } };
    }

    private static Button Button(string text, OnboardingTheme theme, Color background, Color color) => new()
    {
        Text = text,
        TextColor = color,
        BackgroundColor = background,
        BorderWidth = 0,
        CornerRadius = theme.CornerRadius,
        MinimumHeightRequest = SmallestTarget,
        Padding = new Thickness(16, 10),
        FontSize = theme.TextSize,
        FontFamily = theme.TitleFontFamily ?? theme.FontFamily,
        FontAttributes = theme.TitleFontFamily is null ? FontAttributes.Bold : FontAttributes.None,
    };
}
