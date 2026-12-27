namespace AgredoApplication.Onboarding;

/// <summary>Decides whether a flow has to be shown and opens it.</summary>
public interface IOnboardingService
{
    /// <summary>True when the user has not seen this version and it holds something new.</summary>
    Task<bool> IsDueAsync(OnboardingFlow flow);

    /// <param name="isRepeated">Starts at the first step again, with the old answers filled in.</param>
    Task<OnboardingSession> OpenAsync(OnboardingFlow flow, bool isRepeated = false);

    /// <summary>For people who used the app before it had an onboarding.</summary>
    Task MarkAsSeenAsync(OnboardingFlow flow);
}

public sealed class OnboardingService(IOnboardingStore store) : IOnboardingService
{
    public async Task<bool> IsDueAsync(OnboardingFlow flow)
    {
        var state = await store.LoadAsync(flow.Id);
        return state.SeenVersion < flow.Version
            && OnboardingSession.Applicable(flow, state.SeenVersion, new OnboardingAnswers(state.Answers)).Count > 0;
    }

    public async Task<OnboardingSession> OpenAsync(OnboardingFlow flow, bool isRepeated = false)
    {
        var state = await store.LoadAsync(flow.Id);
        return new OnboardingSession(flow, state, store, isRepeated || state.SeenVersion >= flow.Version);
    }

    public async Task MarkAsSeenAsync(OnboardingFlow flow)
    {
        var state = await store.LoadAsync(flow.Id);
        state.SeenVersion = flow.Version;
        state.StepId = null;
        await store.SaveAsync(flow.Id, state);
    }
}

/// <summary>Shows a flow. View models use this; the MAUI package brings the implementation.</summary>
public interface IOnboardingPresenter
{
    Task<OnboardingResult> ShowAsync(OnboardingFlow flow, bool isRepeated = false);

    /// <returns>Null when there was nothing to show.</returns>
    Task<OnboardingResult?> ShowIfDueAsync(OnboardingFlow flow);
}
