using AgredoApplication.Onboarding;

namespace AgredoApplication.Maui.Onboarding;

/// <summary>Everything a view of a step needs.</summary>
public sealed record StepContext(OnboardingSession Session, OnboardingTheme Theme, OnboardingLabels Labels, OnboardingOptions Options, IServiceProvider Services)
{
    public OnboardingAnswers Answers => Session.Answers;
}

/// <summary>How the onboarding looks. Set in <c>UseAgredoOnboarding</c>.</summary>
public sealed class OnboardingOptions
{
    private readonly Dictionary<string, Func<OnboardingStep, StepContext, View>> viewsById = [];
    private readonly Dictionary<Type, Func<OnboardingStep, StepContext, View>> viewsByType = [];

    public OnboardingTheme Theme { get; set; } = OnboardingTheme.Light;

    /// <summary>Used while the app is dark. Set it to null to always use <see cref="Theme"/>.</summary>
    public OnboardingTheme? DarkTheme { get; set; } = OnboardingTheme.Dark;

    public OnboardingLabels Labels { get; } = new();

    /// <summary>
    /// Turns the name in <see cref="OnboardingStep.Visual"/> into a view. By default it is the name of
    /// an image. Return a Lottie view, a video or a control of your own instead.
    /// </summary>
    public Func<string, StepContext, View?> CreateVisual { get; set; } = (name, _) => new Image { Source = name, Aspect = Aspect.AspectFit };

    /// <summary>Replaces the view of one kind of step, or adds one for a kind of your own.</summary>
    public OnboardingOptions UseView<TStep>(Func<TStep, StepContext, View> create)
        where TStep : OnboardingStep
    {
        viewsByType[typeof(TStep)] = (step, context) => create((TStep)step, context);
        return this;
    }

    /// <summary>Replaces the view of a single step.</summary>
    public OnboardingOptions UseView(string stepId, Func<OnboardingStep, StepContext, View> create)
    {
        viewsById[stepId] = create;
        return this;
    }

    internal OnboardingTheme CurrentTheme =>
        DarkTheme is { } dark && Application.Current?.RequestedTheme == AppTheme.Dark ? dark : Theme;

    internal View CreateView(OnboardingStep step, StepContext context)
    {
        if (viewsById.TryGetValue(step.Id, out var create))
        {
            return create(step, context);
        }

        for (var type = step.GetType(); type is not null; type = type.BaseType)
        {
            if (viewsByType.TryGetValue(type, out create))
            {
                return create(step, context);
            }
        }

        return StepViews.Create(step, context);
    }
}
