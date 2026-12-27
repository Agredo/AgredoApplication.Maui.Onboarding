namespace AgredoApplication.Onboarding;

/// <summary>What is remembered about one flow.</summary>
public sealed class OnboardingState
{
    /// <summary>The version the user finished or skipped, 0 for none.</summary>
    public int SeenVersion { get; set; }

    /// <summary>Where the user was when the app was closed.</summary>
    public string? StepId { get; set; }

    public Dictionary<string, List<string>> Answers { get; set; } = [];
}

/// <summary>Keeps the state. Replace it to store the state in a database or an account.</summary>
public interface IOnboardingStore
{
    Task<OnboardingState> LoadAsync(string flowId);

    Task SaveAsync(string flowId, OnboardingState state);
}

public sealed class MemoryOnboardingStore : IOnboardingStore
{
    private readonly Dictionary<string, OnboardingState> states = [];

    public Task<OnboardingState> LoadAsync(string flowId) => Task.FromResult(states.GetValueOrDefault(flowId) ?? new OnboardingState());

    public Task SaveAsync(string flowId, OnboardingState state)
    {
        states[flowId] = state;
        return Task.CompletedTask;
    }
}
