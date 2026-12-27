using AgredoApplication.Onboarding;
using Xunit;

namespace AgredoApplication.Onboarding.Tests;

public class OnboardingTests
{
    private readonly MemoryOnboardingStore store = new();
    private readonly OnboardingService service;

    private readonly OnboardingFlow flow = new(
        "start",
        new InfoStep("welcome") { Title = "Hello" },
        new ChoiceStep("goal", new ChoiceOption("strong", "Strong"), new ChoiceOption("calm", "Calm")),
        new ChoiceStep("tools", new ChoiceOption("bar", "Bar"), new ChoiceOption("bench", "Bench"))
        {
            IsMultiple = true,
            Minimum = 0,
            ShowWhen = answers => answers.IsChosen("goal", "strong"),
        },
        new NumberStep("days", 2, 5, start: 3),
        new TextStep("name") { IsOptional = true, IsRequired = true });

    public OnboardingTests() => service = new OnboardingService(store);

    [Fact]
    public async Task The_way_depends_on_the_answers()
    {
        var session = await service.OpenAsync(flow);
        Assert.Equal((1, 4), (session.Position, session.Count));
        await session.NextAsync();
        Assert.False(session.CanContinue);
        await session.NextAsync();
        Assert.Equal("goal", session.Current.Id);

        Choose(session, "strong");
        Assert.Equal(5, session.Count);
        await session.NextAsync();
        Choose(session, "bar");
        Choose(session, "bench");
        Choose(session, "bar");
        Assert.Equal(new[] { "bench" }, session.Answers.All("tools"));

        // Going back and choosing something else drops the step and its answer.
        await session.BackAsync();
        Assert.True(session.WentBack);
        Choose(session, "calm");
        await session.NextAsync();
        Assert.Equal(("days", 3), (session.Current.Id, session.Answers.GetNumber("days")!.Value));
        ((NumberStep)session.Current).Change(session.Answers, 9);
        await session.NextAsync();
        Assert.True(session.IsLast);
        Assert.False(session.CanContinue);
        await session.SkipStepAsync();

        var result = await session.Completion;
        Assert.True(result.IsCompleted);
        Assert.Equal(new[] { "days", "goal" }, result.Answers.ToDictionary().Keys.Order());
        Assert.Equal(5, result.Answers.GetNumber("days"));
        Assert.False(await service.IsDueAsync(flow));
    }

    [Fact]
    public async Task Closing_the_app_loses_nothing()
    {
        var session = await service.OpenAsync(flow);
        await session.NextAsync();
        Choose(session, "calm");
        await session.NextAsync();

        var later = await new OnboardingService(store).OpenAsync(flow);
        Assert.Equal(("days", "calm"), (later.Current.Id, later.Answers.Get("goal")));
        Assert.True(await service.IsDueAsync(flow));
    }

    [Fact]
    public async Task Skipping_counts_as_seen()
    {
        var session = await service.OpenAsync(flow);
        await session.SkipAllAsync();
        Assert.False((await session.Completion).IsCompleted);
        Assert.False(await service.IsDueAsync(flow));

        var again = await service.OpenAsync(flow, isRepeated: true);
        Assert.Equal("welcome", again.Current.Id);
        await again.NextAsync();
        Assert.False(await service.IsDueAsync(flow)); // Leaving a repeated run halfway does not bring it back.
    }

    [Fact]
    public async Task An_update_only_shows_what_is_new()
    {
        await service.MarkAsSeenAsync(flow);
        var update = new OnboardingFlow("start", [.. flow.Steps, new InfoStep("news") { Since = 2 }]) { Version = 2 };
        Assert.True(await service.IsDueAsync(update));
        var session = await service.OpenAsync(update);
        Assert.Equal(("news", 1), (session.Current.Id, session.Count));

        // A new version without new steps has nothing to show.
        Assert.False(await service.IsDueAsync(new OnboardingFlow("start", flow.Steps) { Version = 3 }));
    }

    [Fact]
    public async Task An_action_keeps_its_outcome()
    {
        var step = new ActionStep("permission", _ => Task.FromResult(false));
        var session = await service.OpenAsync(new OnboardingFlow("action", step));
        Assert.Null(step.Outcome(session.Answers));
        await step.RunAsync(session.Answers, TestContext.Current.CancellationToken);
        Assert.False(step.Outcome(session.Answers));
        await session.NextAsync();
        Assert.Equal(ActionStep.Failed, (await session.Completion).Answers.Get("permission"));
    }

    [Fact]
    public async Task A_step_can_refuse_to_be_left()
    {
        var session = await service.OpenAsync(new OnboardingFlow("strict", new StubbornStep(), new InfoStep("end")));
        await session.NextAsync();
        Assert.Equal("stubborn", session.Current.Id);
        Assert.False(session.IsBusy);
    }

    [Fact]
    public async Task Options_that_are_gone_are_no_longer_chosen()
    {
        var plan = new ChoiceStep("plan", answers => answers.IsChosen("goal", "a") ? [new ChoiceOption("one", "1")] : [new ChoiceOption("two", "2")]);
        var session = await service.OpenAsync(new OnboardingFlow("plans", new ChoiceStep("goal", new ChoiceOption("a", "A"), new ChoiceOption("b", "B")), plan));
        Choose(session, "a");
        await session.NextAsync();
        Choose(session, "one");
        await session.BackAsync();
        Choose(session, "b");
        await session.NextAsync();
        Assert.False(session.CanContinue);
    }

    [Fact]
    public void Texts_follow_the_language()
    {
        var language = "en";
        var step = new InfoStep("a") { Title = new StepText(() => language) };
        language = "de";
        Assert.Equal("de", step.Title.Value);
        Assert.True(step.Text.IsEmpty);
        Assert.Throws<ArgumentException>(() => new OnboardingFlow("twice", new InfoStep("a"), new InfoStep("a")));
    }

    private static void Choose(OnboardingSession session, string option) => ((ChoiceStep)session.Current).Toggle(session.Answers, option);

    private sealed class StubbornStep() : OnboardingStep("stubborn")
    {
        public override Task<bool> LeaveAsync(OnboardingAnswers answers, CancellationToken cancellation = default) => Task.FromResult(false);
    }
}
