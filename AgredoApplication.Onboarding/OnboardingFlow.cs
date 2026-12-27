namespace AgredoApplication.Onboarding;

/// <summary>A list of steps with a name and a version. An app can have several, for example one per feature.</summary>
public sealed class OnboardingFlow
{
    public OnboardingFlow(string id, params IReadOnlyList<OnboardingStep> steps)
    {
        if (steps.Count == 0 || steps.Select(step => step.Id).Distinct().Count() != steps.Count)
        {
            throw new ArgumentException("A flow needs at least one step, and every step its own id.", nameof(steps));
        }

        Id = id;
        Steps = steps;
    }

    public string Id { get; }

    public IReadOnlyList<OnboardingStep> Steps { get; }

    /// <summary>Raise it together with <see cref="OnboardingStep.Since"/> of new steps to show them to existing users.</summary>
    public int Version { get; init; } = 1;

    /// <summary>Offers to leave the whole onboarding at any time.</summary>
    public bool CanSkip { get; init; } = true;
}

/// <param name="IsCompleted">False when the user skipped the rest.</param>
/// <param name="Answers">Only answers of steps that were part of the way through the flow.</param>
public sealed record OnboardingResult(bool IsCompleted, OnboardingAnswers Answers);
