namespace AgredoApplication.Maui.Onboarding;

public enum OnboardingTransition
{
    None,
    Fade,
    Slide,
}

public enum OnboardingIndicator
{
    None,
    Bar,
    Dots,

    /// <summary>For example "2 of 6".</summary>
    Text,
}

/// <summary>Colours, fonts and shapes. Copy one of the presets with <c>with { … }</c> and change what you need.</summary>
public sealed record OnboardingTheme
{
    public static OnboardingTheme Light { get; } = new();

    public static OnboardingTheme Dark { get; } = new()
    {
        Background = Color.FromArgb("#121212"),
        Surface = Color.FromArgb("#1E1E1E"),
        SelectedSurface = Color.FromArgb("#1D2B45"),
        Stroke = Color.FromArgb("#3A3A3A"),
        Text = Color.FromArgb("#F5F5F5"),
        SecondaryText = Color.FromArgb("#B5B5B5"),
        Accent = Color.FromArgb("#8AB4FF"),
        OnAccent = Color.FromArgb("#0B1730"),
    };

    public Color Background { get; init; } = Colors.White;
    public Color Surface { get; init; } = Color.FromArgb("#F5F6F8");
    public Color SelectedSurface { get; init; } = Color.FromArgb("#E3ECFF");
    public Color Stroke { get; init; } = Color.FromArgb("#D5D9E0");
    public Color Text { get; init; } = Color.FromArgb("#15181E");
    public Color SecondaryText { get; init; } = Color.FromArgb("#5A6270");
    public Color Accent { get; init; } = Color.FromArgb("#2457D6");
    public Color OnAccent { get; init; } = Colors.White;

    /// <summary>Null uses the font of the system.</summary>
    public string? FontFamily { get; init; }

    /// <summary>For titles and buttons. Null makes them bold instead.</summary>
    public string? TitleFontFamily { get; init; }

    public double TitleSize { get; init; } = 26;
    public double TextSize { get; init; } = 17;
    public double SmallTextSize { get; init; } = 14;
    public int CornerRadius { get; init; } = 14;
    public Thickness Padding { get; init; } = new(20, 12);
    public double Spacing { get; init; } = 12;

    /// <summary>Keeps lines readable on tablets and computers.</summary>
    public double MaximumWidth { get; init; } = 560;

    public double VisualHeight { get; init; } = 240;
    public OnboardingTransition Transition { get; init; } = OnboardingTransition.Slide;
    public uint TransitionMilliseconds { get; init; } = 220;
    public OnboardingIndicator Indicator { get; init; } = OnboardingIndicator.Bar;
}
