// The assistant's name: what a typed name is kept as, and how the prompts that introduce the assistant use it.

using HiKlickey.Core.Answers;
using HiKlickey.Core.Configuration;

namespace HiKlickey.Core.Tests.Configuration;

public class AssistantNameTests
{
    [Theory]
    [InlineData("Dyna", "Dyna")]
    [InlineData("  Professor   Pip ", "Professor Pip")]
    [InlineData("Dyna!!! <script>", "Dyna script")]
    [InlineData("", null)]
    [InlineData("???", null)]
    [InlineData(null, null)]
    public void ATypedNameIsKeptClean(string? typed, string? kept) => Assert.Equal(kept, AssistantName.Cleaned(typed));

    [Fact]
    public void ALongNameIsCut() => Assert.Equal(AssistantName.MaximumLength, AssistantName.Cleaned(new string('a', 80))!.Length);

    [Fact]
    public void TheDefaultNameLeavesPromptsAsTheyAre()
    {
        const string prompt = "you're HiKlickey, a friendly companion.";
        Assert.Equal(prompt, AssistantName.Introduce(prompt, "HiKlickey"));
        Assert.Equal(prompt, AssistantName.Introduce(prompt, "HiKlickey"));
    }

    [Fact]
    public void AChosenNameIsWhoTheModelIs()
    {
        var prompt = AssistantName.Introduce("you're HiKlickey, a friendly companion. You are HiKlickey, fast.", "Dyna");
        Assert.StartsWith("you're Dyna, a friendly companion. You are Dyna, fast.", prompt);
        Assert.Contains("your name is Dyna", prompt);

        var asked = AssistantName.Introduce(AskLanePrompts.CompanionVoiceResponseSystemPrompt, "Dyna");
        Assert.Contains("you're Dyna", asked);
        Assert.DoesNotContain("you're HiKlickey", asked);
    }
}
