namespace AgredoApplication.Onboarding;

/// <summary>
/// One screen. Derive from it for a kind of step of your own and give the MAUI layer a view for it.
/// </summary>
public abstract class OnboardingStep(string id)
{
    /// <summary>Unique within the flow. Answers are stored under it, so keep it stable.</summary>
    public string Id { get; } = id;

    public StepText Title { get; init; }

    public StepText Text { get; init; }

    /// <summary>Name of a picture or animation. The app decides what it stands for.</summary>
    public string? Visual { get; init; }

    /// <summary>
    /// The version of the flow that added this step. People who finished an older version only see the
    /// steps that are new to them.
    /// </summary>
    public int Since { get; init; } = 1;

    /// <summary>Shows the step only when the earlier answers call for it.</summary>
    public Func<OnboardingAnswers, bool>? ShowWhen { get; init; }

    /// <summary>Offers to pass over this step without an answer.</summary>
    public bool IsOptional { get; init; }

    /// <summary>Replaces the usual text of the continue button.</summary>
    public StepText NextText { get; init; }

    /// <summary>True when the user can continue.</summary>
    public virtual bool IsAnswered(OnboardingAnswers answers) => true;

    /// <summary>Runs once when the step is opened, for example to set a default.</summary>
    public virtual void Enter(OnboardingAnswers answers)
    {
    }

    /// <summary>Runs when the user continues. Return false to stay on the step.</summary>
    public virtual Task<bool> LeaveAsync(OnboardingAnswers answers, CancellationToken cancellation = default) => Task.FromResult(true);
}
