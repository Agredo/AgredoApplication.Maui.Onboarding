using AgredoApplication.Onboarding;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgredoApplication.Maui.Onboarding;

public static class OnboardingExtensions
{
    /// <summary>
    /// Registers the onboarding. Services that are registered before this call win, for example an
    /// <see cref="IOnboardingStore"/> of your own.
    /// </summary>
    public static MauiAppBuilder UseAgredoOnboarding(this MauiAppBuilder builder, Action<OnboardingOptions>? configure = null)
    {
        var options = new OnboardingOptions();
        configure?.Invoke(options);
        builder.Services.AddSingleton(options);
        builder.Services.TryAddSingleton<IOnboardingStore>(_ => new PreferencesOnboardingStore(Preferences.Default));
        builder.Services.TryAddSingleton<IOnboardingService, OnboardingService>();
        builder.Services.TryAddSingleton<IOnboardingPresenter, OnboardingPresenter>();
        return builder;
    }
}
