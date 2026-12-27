using System.ComponentModel;

namespace AgredoApplication.Onboarding;

/// <summary>
/// One way through a flow: where the user is, what was answered and what comes next. Saves after every
/// step, so closing the app loses nothing. Knows no user interface.
/// </summary>
public sealed class OnboardingSession : INotifyPropertyChanged
{
    private readonly IOnboardingStore store;
    private readonly int storedVersion;
    private readonly int seenVersion;
    private readonly TaskCompletionSource<OnboardingResult> completion = new();
    private bool isBusy;

    internal OnboardingSession(OnboardingFlow flow, OnboardingState state, IOnboardingStore store, bool isRepeated)
    {
        this.store = store;
        Flow = flow;
        storedVersion = state.SeenVersion;
        seenVersion = isRepeated ? 0 : storedVersion;
        Answers = new OnboardingAnswers(state.Answers);
        var steps = Steps;
        Current = steps.FirstOrDefault(step => !isRepeated && step.Id == state.StepId) ?? steps[0];
        Current.Enter(Answers);
        Answers.Changed += (_, _) => Notify();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public OnboardingFlow Flow { get; }

    public OnboardingAnswers Answers { get; }

    public OnboardingStep Current { get; private set; }

    /// <summary>The steps that apply with the present answers.</summary>
    public IReadOnlyList<OnboardingStep> Steps => Applicable(Flow, seenVersion, Answers);

    /// <summary>Starts at 1.</summary>
    public int Position => IndexOfCurrent + 1;

    public int Count => Steps.Count;

    public double Progress => (double)Position / Count;

    public bool CanGoBack => IndexOfCurrent > 0 && !IsBusy;

    public bool IsLast => Position == Count;

    public bool CanContinue => !IsBusy && Current.IsAnswered(Answers);

    /// <summary>True when the last move went backwards. Useful for the direction of an animation.</summary>
    public bool WentBack { get; private set; }

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            isBusy = value;
            Notify();
        }
    }

    /// <summary>Ends when the user finished or skipped the flow.</summary>
    public Task<OnboardingResult> Completion => completion.Task;

    private int IndexOfCurrent
    {
        get
        {
            var steps = Steps;
            for (var index = 0; index < steps.Count; index++)
            {
                if (steps[index] == Current)
                {
                    return index;
                }
            }

            return 0;
        }
    }

    public async Task NextAsync(CancellationToken cancellation = default)
    {
        if (!CanContinue || completion.Task.IsCompleted)
        {
            return;
        }

        IsBusy = true;
        try
        {
            if (await Current.LeaveAsync(Answers, cancellation))
            {
                await ForwardAsync();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Passes over an optional step. Its answer is forgotten.</summary>
    public async Task SkipStepAsync()
    {
        if (Current.IsOptional && !IsBusy && !completion.Task.IsCompleted)
        {
            Answers.Remove(Current.Id);
            await ForwardAsync();
        }
    }

    public async Task BackAsync()
    {
        if (CanGoBack && !completion.Task.IsCompleted)
        {
            WentBack = true;
            await MoveAsync(Steps[IndexOfCurrent - 1]);
        }
    }

    /// <summary>Leaves the whole flow, if it allows that.</summary>
    public async Task SkipAllAsync()
    {
        if (Flow.CanSkip && !IsBusy && !completion.Task.IsCompleted)
        {
            await FinishAsync(isCompleted: false);
        }
    }

    internal static IReadOnlyList<OnboardingStep> Applicable(OnboardingFlow flow, int seenVersion, OnboardingAnswers answers) =>
        flow.Steps.Where(step => step.Since > seenVersion && step.ShowWhen?.Invoke(answers) != false).ToList();

    private async Task ForwardAsync()
    {
        WentBack = false;
        if (IsLast)
        {
            await FinishAsync(isCompleted: true);
        }
        else
        {
            await MoveAsync(Steps[IndexOfCurrent + 1]);
        }
    }

    private async Task MoveAsync(OnboardingStep step)
    {
        Current = step;
        step.Enter(Answers);
        await store.SaveAsync(Flow.Id, new OnboardingState { SeenVersion = storedVersion, StepId = step.Id, Answers = Answers.ToDictionary() });
        Notify();
    }

    private async Task FinishAsync(bool isCompleted)
    {
        // Answers to steps that no longer apply would only mislead the app.
        var steps = Steps.Select(step => step.Id).ToHashSet();
        var valid = Answers.ToDictionary().Where(pair => steps.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        await store.SaveAsync(Flow.Id, new OnboardingState { SeenVersion = Flow.Version, Answers = valid });
        completion.TrySetResult(new OnboardingResult(isCompleted, new OnboardingAnswers(valid)));
    }

    /// <summary>An empty name means that everything may have changed.</summary>
    private void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}
