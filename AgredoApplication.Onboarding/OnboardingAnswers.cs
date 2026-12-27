using System.Globalization;

namespace AgredoApplication.Onboarding;

/// <summary>What the user chose or typed, by the id of the step. Values are strings, so they can be stored as they are.</summary>
public sealed class OnboardingAnswers
{
    private readonly Dictionary<string, List<string>> values = [];

    public OnboardingAnswers()
    {
    }

    public OnboardingAnswers(IReadOnlyDictionary<string, List<string>> values)
    {
        foreach (var (step, answer) in values)
        {
            this.values[step] = [.. answer];
        }
    }

    public event EventHandler? Changed;

    public bool Has(string stepId) => values.ContainsKey(stepId);

    /// <summary>The first or only answer, or null.</summary>
    public string? Get(string stepId) => All(stepId).FirstOrDefault();

    public IReadOnlyList<string> All(string stepId) => values.TryGetValue(stepId, out var answer) ? answer : [];

    public bool IsChosen(string stepId, string optionId) => All(stepId).Contains(optionId);

    public int? GetNumber(string stepId) =>
        int.TryParse(Get(stepId), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;

    public void Set(string stepId, params IEnumerable<string> answer)
    {
        values[stepId] = [.. answer];
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Set(string stepId, int number) => Set(stepId, number.ToString(CultureInfo.InvariantCulture));

    public void Remove(string stepId)
    {
        if (values.Remove(stepId))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public Dictionary<string, List<string>> ToDictionary() => values.ToDictionary(pair => pair.Key, pair => pair.Value.ToList());
}
