using AgredoApplication.Onboarding;

namespace AgredoApplication.Maui.Onboarding;

/// <summary>Shows a flow on a page above everything else and closes it at the end.</summary>
public sealed class OnboardingPresenter(IOnboardingService service, OnboardingOptions options) : IOnboardingPresenter
{
    private Task<OnboardingResult>? running;

    /// <summary>A second call while a flow is open waits for that one.</summary>
    public Task<OnboardingResult> ShowAsync(OnboardingFlow flow, bool isRepeated = false) =>
        running is { IsCompleted: false } ? running : running = RunAsync(flow, isRepeated);

    public async Task<OnboardingResult?> ShowIfDueAsync(OnboardingFlow flow) =>
        await service.IsDueAsync(flow) ? await ShowAsync(flow) : null;

    private async Task<OnboardingResult> RunAsync(OnboardingFlow flow, bool isRepeated)
    {
        var session = await service.OpenAsync(flow, isRepeated);
        var below = Application.Current?.Windows.FirstOrDefault()?.Page
            ?? throw new InvalidOperationException("The app needs a window before an onboarding can be shown.");
        await WaitUntilLoadedAsync(below);
        await below.Navigation.PushModalAsync(new OnboardingPage(session, options.CurrentTheme), animated: false);
        try
        {
            return await session.Completion;
        }
        finally
        {
            await below.Navigation.PopModalAsync(animated: true);
        }
    }

    /// <summary>Right after the start of the app the first page may not be on the screen yet.</summary>
    private static async Task WaitUntilLoadedAsync(Page page)
    {
        if (page.IsLoaded)
        {
            return;
        }

        var loaded = new TaskCompletionSource();
        void OnLoaded(object? sender, EventArgs e) => loaded.TrySetResult();
        page.Loaded += OnLoaded;
        await loaded.Task;
        page.Loaded -= OnLoaded;
    }
}

internal sealed class OnboardingPage : ContentPage
{
    private readonly OnboardingSession session;

    public OnboardingPage(OnboardingSession session, OnboardingTheme theme)
    {
        this.session = session;
        BackgroundColor = theme.Background;
        Shell.SetNavBarIsVisible(this, false);
        NavigationPage.SetHasNavigationBar(this, false);
        Content = new OnboardingView { Session = session };
    }

    /// <summary>The back button goes one step back and never closes the onboarding.</summary>
    protected override bool OnBackButtonPressed()
    {
        _ = session.BackAsync();
        return true;
    }
}
