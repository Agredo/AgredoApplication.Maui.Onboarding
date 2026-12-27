using System.ComponentModel;
using AgredoApplication.Onboarding;
using CommunityToolkit.Maui;
using Microsoft.Extensions.DependencyInjection;

namespace AgredoApplication.Maui.Onboarding;

/// <summary>
/// Shows a session: progress on top, the step in the middle, the buttons below. Put it on a page of
/// your own, or let <see cref="OnboardingPresenter"/> show it on a page.
/// </summary>
public partial class OnboardingView : ContentView
{
    private const double SlideDistance = 48;

    private OnboardingSession? shown;
    private OnboardingStep? step;
    private OnboardingOptions? options;
    private StepContext? context;
    private ScrollView? body;
    private Grid? indicator;
    private Button? back;
    private Button? next;
    private Button? skipStep;

    [BindableProperty(PropertyChangedMethodName = nameof(OnSessionChanged))]
    public partial OnboardingSession? Session { get; set; }

    /// <summary>Builds everything again, for example after the language changed.</summary>
    public void Refresh()
    {
        if (shown is not null)
        {
            shown.PropertyChanged -= OnSessionMoved;
            shown = null;
        }

        if (Session is not { } session || Handler?.MauiContext?.Services is not { } services)
        {
            return;
        }

        options = services.GetRequiredService<OnboardingOptions>();
        context = new StepContext(session, options.CurrentTheme, options.Labels, options, services);
        step = null;
        shown = session;
        BuildFrame(session, context.Theme, options.Labels);
        session.PropertyChanged += OnSessionMoved;
        Update();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        Refresh();
    }

    private static void OnSessionChanged(BindableObject bindable, object oldValue, object newValue) => ((OnboardingView)bindable).Refresh();

    private void OnSessionMoved(object? sender, PropertyChangedEventArgs e) => Update();

    private void BuildFrame(OnboardingSession session, OnboardingTheme theme, OnboardingLabels labels)
    {
        back = StepViews.QuietButton(labels.Back(), theme);
        back.HorizontalOptions = LayoutOptions.Start;
        back.Clicked += async (_, _) => await session.BackAsync();
        var skipAll = StepViews.QuietButton(labels.SkipAll(), theme);
        skipAll.HorizontalOptions = LayoutOptions.End;
        skipAll.IsVisible = session.Flow.CanSkip;
        skipAll.Clicked += async (_, _) => await session.SkipAllAsync();

        indicator = new Grid { HeightRequest = 24, IsVisible = theme.Indicator != OnboardingIndicator.None };
        body = new ScrollView();
        next = StepViews.PrimaryButton(labels.Next(), theme);
        next.Clicked += async (_, _) => await session.NextAsync();
        skipStep = StepViews.QuietButton(labels.SkipStep(), theme);
        skipStep.Clicked += async (_, _) => await session.SkipStepAsync();

        var top = new VerticalStackLayout { Children = { new Grid { Children = { back, skipAll } }, indicator } };
        var bottom = new VerticalStackLayout { Children = { next, skipStep } };
        var frame = new Grid
        {
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)],
            RowSpacing = theme.Spacing,
            Padding = theme.Padding,
            MaximumWidthRequest = theme.MaximumWidth,
        };
        frame.Add(top);
        frame.Add(body, 0, 1);
        frame.Add(bottom, 0, 2);
        BackgroundColor = theme.Background;
        Content = frame;
    }

    private void Update()
    {
        if (shown is not { } session || context is null || next is null || back is null || skipStep is null)
        {
            return;
        }

        if (step != session.Current)
        {
            step = session.Current;
            _ = ShowStepAsync(step, session.WentBack);
        }

        // Invisible instead of gone, so nothing jumps.
        back.Opacity = session.CanGoBack ? 1 : 0;
        back.IsEnabled = session.CanGoBack;
        next.IsEnabled = session.CanContinue;
        next.Opacity = session.CanContinue ? 1 : .4;
        next.Text = !session.Current.NextText.IsEmpty ? session.Current.NextText.Value
            : session.IsLast ? context.Labels.Finish()
            : context.Labels.Next();
        skipStep.IsVisible = session.Current.IsOptional;
        ShowProgress(session, context.Theme, context.Labels);
    }

    private async Task ShowStepAsync(OnboardingStep current, bool wentBack)
    {
        var theme = context!.Theme;
        var view = options!.CreateView(current, context);
        view.CancelAnimations();
        body!.Content = view;
        _ = body.ScrollToAsync(0, 0, false);
        if (theme.Transition != OnboardingTransition.None)
        {
            view.Opacity = 0;
            view.TranslationX = theme.Transition == OnboardingTransition.Slide ? (wentBack ? -SlideDistance : SlideDistance) : 0;
            await Task.WhenAll(
                view.FadeToAsync(1, theme.TransitionMilliseconds),
                view.TranslateToAsync(0, 0, theme.TransitionMilliseconds, Easing.CubicOut));
        }

        if (!current.Title.IsEmpty)
        {
            SemanticScreenReader.Announce(current.Title.Value);
        }
    }

    private void ShowProgress(OnboardingSession session, OnboardingTheme theme, OnboardingLabels labels)
    {
        indicator!.Children.Clear();
        SemanticProperties.SetDescription(indicator, labels.Position(session.Position, session.Count));
        switch (theme.Indicator)
        {
            case OnboardingIndicator.Bar:
                indicator.Add(new ProgressBar { Progress = session.Progress, ProgressColor = theme.Accent, VerticalOptions = LayoutOptions.Center });
                break;
            case OnboardingIndicator.Text:
                var text = StepViews.Text(labels.Position(session.Position, session.Count), theme, isSmall: true);
                text.HorizontalOptions = LayoutOptions.Center;
                indicator.Add(text);
                break;
            case OnboardingIndicator.Dots:
                var dots = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
                for (var position = 1; position <= session.Count; position++)
                {
                    dots.Add(new BoxView
                    {
                        Color = position == session.Position ? theme.Accent : theme.Stroke,
                        CornerRadius = 4,
                        HeightRequest = 8,
                        WidthRequest = position == session.Position ? 20 : 8,
                    });
                }

                indicator.Add(dots);
                break;
        }
    }
}
