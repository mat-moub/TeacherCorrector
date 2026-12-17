using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Tests;

public sealed class DictationRulesTests
{
    private const string Text = "Le chat dort. Il a quatorze ans, d'abord.";

    [Fact]
    public void Dictation_WithoutAMistake_HasNone()
    {
        Assert.Empty(Mistakes("Le chat dort. Il a quatorze ans, d’abord.", Text));
        Assert.Equal(8, DictationText.CountWords(Text));
    }

    [Theory]
    [InlineData("Le cha dort. Il a quatorze ans, d'abord.", "cha>chat ?")]
    [InlineData("le chat dort. Il a quatorze ans, d'abord.", "le>Le Capital")]
    [InlineData("Le chat dort Il a quatorze ans, d'abord.", ">. Punctuation*")]
    [InlineData("Le chat dort, Il a quatorze ans, d'abord.", ",>. Punctuation*")]
    [InlineData("Le chat noir dort. Il a quatorze ans, d'abord.", "noir> Spelling")]
    [InlineData("Le chat dort. Il à quatorze ans, d'abord.", "à>a ?")]
    [InlineData("Le chat dort. Il a quatorzan, d'abord.", "quatorzan>quatorze ans ?")]
    [InlineData("Le chat dort. Il a quatorze ans, dabord.", "dabord>d'abord ?")]
    [InlineData("Le lapin dort. Il a quatorze ans, d'abord.", "lapin>chat ?")]
    public void Mistake_IsFound_OnlyOnce(string copy, string mistake) => Assert.Equal([mistake], Mistakes(copy, Text));

    [Fact]
    public void ForgottenWords_AreReported_WithoutCounting_LikeTheirPunctuation()
    {
        Assert.Equal([">a Missing*", ">quatorze Missing*", ">ans Missing*", ">, Punctuation*"], Mistakes("Le chat dort. Il d'abord.", Text));
        Assert.Equal([">d'abord Missing*", ">. Punctuation*"], Mistakes("Le chat dort. Il a quatorze ans,", Text));
    }

    [Fact]
    public void MistakeAfterALongForgottenPassage_IsStillFound() =>
        Assert.Equal("dor>dort ?", Mistakes("Le chat dor.", "Le vieux monsieur promène son chien dans la rue pendant que le chat dort.")[^1]);

    [Fact]
    public void ForgottenWord_IsNotTakenForAJoinedOne() =>
        Assert.Equal(["année>années ?", ">plus Missing*", ">tard Missing*"], Mistakes("Des année dabord", "Des années plus tard dabord"));

    [Fact]
    public void TitleAndNotes_AroundTheDictation_AreNotMistakes()
    {
        var dictation = DictationComparison.Compare("Lundi 13\nDictée du chat\nLe chat dort.\nBravo", "Le chat dort.");
        Assert.Equal(["Lundi", "13", "Dictée", "du", "chat", "Bravo"], dictation.Outside);
        Assert.DoesNotContain(dictation.Words, w => w.Mistake is not null);
    }

    [Fact]
    public void WordCutAtTheEndOfALine_IsPutBackTogether() => Assert.Empty(Mistakes("Le cha-\nton dort.", "Le chaton dort."));

    [Fact]
    public void EmptyCopy_HasNoWordOfTheText() =>
        Assert.DoesNotContain(DictationComparison.Compare("", Text).Words, w => w.Written is not null);

    [Fact]
    public void MistakeAfterTheLengthAsked_DoesNotCount()
    {
        var words = DictationComparison.Compare("Le cha dor. Ile a quatorze ans, d'abord.", Text).Words;
        Assert.Equal(3, DictationScore.CountedMistakes(words, 8));
        Assert.Equal(2, DictationScore.CountedMistakes(words, 3));
        Assert.Equal(1, DictationScore.CountedMistakes(words, 2));
    }

    /// <summary>The marks a teacher gave on paper: words, counted mistakes, care, percentage.</summary>
    [Theory]
    [InlineData(58, 9, false, 84)]
    [InlineData(32, 14, true, 59)]
    [InlineData(10, 12, false, 0)]
    [InlineData(10, 0, true, 100)]
    public void Score_FollowsTheTeachersScale(int length, int mistakes, bool care, int percent) =>
        Assert.Equal(percent, DictationScore.Percent(DictationScore.Points(length, mistakes, care), length));

    [Fact]
    public void Score_IsRoundedToATenth() => Assert.Equal(16.9m, DictationScore.Score(49, 58, 20));

    /// <summary>"written>expected category", with a star when the mistake does not count.</summary>
    private static string[] Mistakes(string copy, string text) => [.. DictationComparison.Compare(copy, text).Words.Where(w => w.Mistake is not null)
        .Select(w => $"{w.Written}>{w.Expected} {w.Mistake!.Category?.ToString() ?? "?"}{(w.Mistake.IsCounted ? "" : "*")}")];
}
