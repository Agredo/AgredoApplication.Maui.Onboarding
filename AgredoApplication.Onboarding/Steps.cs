using System.Globalization;

namespace AgredoApplication.Onboarding;

/// <summary>A picture, a title and a text.</summary>
public sealed class InfoStep(string id) : OnboardingStep(id);

/// <summary>For a view of your own. Everything about it is up to the app.</summary>
public class CustomStep(string id) : OnboardingStep(id)
{
    /// <summary>Decides whether the user can continue. Always possible when it is not set.</summary>
    public Func<OnboardingAnswers, bool>? AnsweredWhen { get; init; }

    public override bool IsAnswered(OnboardingAnswers answers) => AnsweredWhen?.Invoke(answers) ?? true;
}

/// <param name="Visual">Name of a picture, see <see cref="OnboardingStep.Visual"/>.</param>
public sealed record ChoiceOption(string Id, StepText Title, StepText Text = default, string? Visual = null);

/// <summary>One or several options to choose from.</summary>
public sealed class ChoiceStep(string id, Func<OnboardingAnswers, IReadOnlyList<ChoiceOption>> options) : OnboardingStep(id)
{
    public ChoiceStep(string id, params IReadOnlyList<ChoiceOption> options)
        : this(id, _ => options)
    {
    }

    public bool IsMultiple { get; init; }

    /// <summary>How many options have to be chosen. 0 also accepts no choice.</summary>
    public int Minimum { get; init; } = 1;

    /// <summary>The options can depend on earlier answers.</summary>
    public IReadOnlyList<ChoiceOption> OptionsFor(OnboardingAnswers answers) => options(answers);

    public void Toggle(OnboardingAnswers answers, string optionId)
    {
        if (!IsMultiple)
        {
            answers.Set(Id, optionId);
        }
        else if (answers.IsChosen(Id, optionId))
        {
            answers.Set(Id, answers.All(Id).Where(chosen => chosen != optionId).ToList());
        }
        else
        {
            answers.Set(Id, [.. answers.All(Id), optionId]);
        }
    }

    /// <summary>Forgets a choice that is no longer offered, because an earlier answer changed.</summary>
    public override void Enter(OnboardingAnswers answers)
    {
        var offered = OptionsFor(answers).Select(option => option.Id).ToHashSet();
        if (answers.All(Id).Any(chosen => !offered.Contains(chosen)))
        {
            answers.Set(Id, answers.All(Id).Where(offered.Contains).ToList());
        }
    }

    public override bool IsAnswered(OnboardingAnswers answers) => answers.All(Id).Count >= Minimum;
}

/// <summary>A whole number, chosen with minus and plus.</summary>
public sealed class NumberStep(string id, int minimum, int maximum, int start) : OnboardingStep(id)
{
    public int Minimum { get; } = minimum;

    public int Maximum { get; } = maximum;

    /// <summary>How much one press changes.</summary>
    public int Interval { get; init; } = 1;

    /// <summary>Writes the number with its unit.</summary>
    public Func<int, string> Format { get; init; } = number => number.ToString(CultureInfo.CurrentCulture);

    public override void Enter(OnboardingAnswers answers)
    {
        if (answers.GetNumber(Id) is null)
        {
            answers.Set(Id, Math.Clamp(start, Minimum, Maximum));
        }
    }

    public void Change(OnboardingAnswers answers, int steps) =>
        answers.Set(Id, Math.Clamp((answers.GetNumber(Id) ?? start) + (steps * Interval), Minimum, Maximum));
}

/// <summary>A short text, such as a name.</summary>
public sealed class TextStep(string id) : OnboardingStep(id)
{
    public StepText Placeholder { get; init; }

    public int MaximumLength { get; init; } = 100;

    public bool IsRequired { get; init; }

    public override bool IsAnswered(OnboardingAnswers answers) => !IsRequired || !string.IsNullOrWhiteSpace(answers.Get(Id));
}

/// <summary>
/// Explains something and then does it, for example ask for a permission. The system dialog only opens
/// after the user has read why. The outcome is stored as an answer: <see cref="Succeeded"/> or
/// <see cref="Failed"/>.
/// </summary>
/// <param name="action">Returns whether it worked.</param>
public sealed class ActionStep(string id, Func<CancellationToken, Task<bool>> action) : OnboardingStep(id)
{
    public const string Succeeded = "yes";
    public const string Failed = "no";

    public StepText ActionText { get; init; }

    public StepText SucceededText { get; init; }

    public StepText FailedText { get; init; }

    public bool? Outcome(OnboardingAnswers answers) => answers.Get(Id) is { } outcome ? outcome == Succeeded : null;

    public async Task RunAsync(OnboardingAnswers answers, CancellationToken cancellation = default) =>
        answers.Set(Id, await action(cancellation) ? Succeeded : Failed);
}
