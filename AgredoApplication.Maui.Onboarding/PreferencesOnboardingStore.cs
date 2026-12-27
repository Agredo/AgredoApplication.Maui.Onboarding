using System.Text.Json;
using System.Text.Json.Serialization;
using AgredoApplication.Onboarding;

namespace AgredoApplication.Maui.Onboarding;

/// <summary>Keeps the state in the preferences of the app.</summary>
public sealed class PreferencesOnboardingStore(IPreferences preferences) : IOnboardingStore
{
    private const string Prefix = "AgredoApplication.Onboarding.";

    public Task<OnboardingState> LoadAsync(string flowId)
    {
        var json = preferences.Get(Prefix + flowId, string.Empty);
        try
        {
            return Task.FromResult(json.Length == 0 ? new OnboardingState() : JsonSerializer.Deserialize(json, StateJson.Default.OnboardingState) ?? new OnboardingState());
        }
        catch (JsonException)
        {
            // Better to show the onboarding again than to keep the app from starting.
            return Task.FromResult(new OnboardingState());
        }
    }

    public Task SaveAsync(string flowId, OnboardingState state)
    {
        preferences.Set(Prefix + flowId, JsonSerializer.Serialize(state, StateJson.Default.OnboardingState));
        return Task.CompletedTask;
    }
}

[JsonSerializable(typeof(OnboardingState))]
internal sealed partial class StateJson : JsonSerializerContext;
