using System.Globalization;

namespace AgredoApplication.Maui.Onboarding;

/// <summary>
/// The texts of the buttons. German and English are built in and follow the language of the app. Set
/// the functions to use your own resources.
/// </summary>
public sealed class OnboardingLabels
{
    public Func<string> Next { get; set; } = () => Pick("Weiter", "Next");
    public Func<string> Back { get; set; } = () => Pick("Zurück", "Back");
    public Func<string> Finish { get; set; } = () => Pick("Los geht’s", "Get started");
    public Func<string> SkipStep { get; set; } = () => Pick("Überspringen", "Skip");
    public Func<string> SkipAll { get; set; } = () => Pick("Einführung überspringen", "Skip intro");
    public Func<string> Chosen { get; set; } = () => Pick("ausgewählt", "selected");
    public Func<string> Less { get; set; } = () => Pick("Weniger", "Less");
    public Func<string> More { get; set; } = () => Pick("Mehr", "More");
    public Func<int, int, string> Position { get; set; } = (step, count) => Pick($"{step} von {count}", $"{step} of {count}");

    private static string Pick(string german, string english) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? german : english;
}
