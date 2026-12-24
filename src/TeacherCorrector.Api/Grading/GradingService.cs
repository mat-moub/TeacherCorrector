using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Guides;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>Proposes the grading of a dictation, then keeps what the teacher changes in it.</summary>
public sealed partial class GradingService(AppDbContext db, SchoolAccess access, IMistakeClassifier classifier, IOptions<FoundryOptions> options,
    CreditService credits, GradingLock approved, ILogger<GradingService> logger)
{
    /// <summary>The grading of a copy, prepared the first time.</summary>
    public async Task<GradingDto> ProposeAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await db.CopyGradings.SingleOrDefaultAsync(g => g.SubmissionId == copy.Id, ct) ?? await StartAsync(copy, ct);
        return ToDto(grading, copy.Assignment!.MaxScore);
    }

    /// <summary>Completes the categories still unknown. The teacher goes on working meanwhile: what they chose is kept.</summary>
    public async Task<GradingDto> ClassifyAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await FindGradingAsync(copy, ct);
        var classified = await AskCategoriesAsync(copy.Assignment!.Classroom!, Read(grading).Words, ct);

        db.Entry(grading).State = EntityState.Detached;
        grading = await FindGradingAsync(copy, ct);
        var current = Read(grading);
        Write(grading, current with { Words = [.. current.Words.Select((word, i) => WithCategory(word, classified.ElementAtOrDefault(i)))] });
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment!.MaxScore);
    }

    public async Task<GradingDto> SaveAsync(int assignmentId, int studentId, GradingRequest request, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await FindGradingAsync(copy, ct);
        if (grading.IsApproved) throw SchoolException.Conflict("Cette note est validée. Choisissez « Modifier la note » pour la changer.");
        var dictation = Read(grading);
        if (request.Length > TextWords(dictation)) throw SchoolException.Invalid("La longueur demandée dépasse celle du texte dicté.");

        var words = dictation.Words.ToList();
        foreach (var change in request.Mistakes)
        {
            if (change.Position < 0 || change.Position >= words.Count || words[change.Position].Mistake is null)
                throw SchoolException.Invalid("Cette erreur n'existe pas dans la copie.");
            words[change.Position] = words[change.Position] with { Mistake = new(change.Category, change.IsCounted) };
        }

        grading.Length = request.Length;
        grading.HasCareBonus = request.HasCareBonus;
        Write(grading, dictation with { Words = words });
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment!.MaxScore);
    }

    /// <summary>
    /// Corrects what was read for a word, without leaving the grading: the copy is compared again, and the teacher's choices
    /// on the other words are kept.
    /// </summary>
    public async Task<GradingDto> RewriteWordAsync(int assignmentId, int studentId, int position, WordRewriteRequest request, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        await approved.CheckAsync(g => g.SubmissionId == copy.Id, ct);
        var grading = await FindGradingAsync(copy, ct);
        var former = Read(grading);
        // A correction moves the words after it: a position alone could name another word by now.
        if (former.Words.ElementAtOrDefault(position) is not { Spot: { } spot, Reading: { } reading } || reading.Text != request.FormerText) throw TextChanged();

        var pages = await PagesAsync(copy, ct);
        var pageReading = pages.Single(p => p.Id == spot.PageId).Reading!;
        pageReading.Lines = ReadingText.Rewrite(pageReading.Lines, reading.Numbers, request.Text);
        Write(grading, Compare(pages, copy.Assignment!.ReferenceText).WithChoicesOf(former));
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment.MaxScore);
    }

    /// <summary>Forgets what the teacher changed in the grading: the next one is prepared anew. The checked text stays.</summary>
    public async Task RestartAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        await approved.RemoveAsync(g => g.SubmissionId == copy.Id, ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Makes the score final, or opens it again.</summary>
    public async Task<GradingDto> SetApprovalAsync(int assignmentId, int studentId, bool isApproved, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await FindGradingAsync(copy, ct);
        grading.IsApproved = isApproved;
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment!.MaxScore);
    }

    /// <summary>A dictation whose every page was approved: a score must not rest on a text nobody checked.</summary>
    private async Task<Submission> FindCopyAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var copy = await access.Submissions.Include(s => s.Assignment!.Classroom).Include(s => s.Pages)
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct) ?? throw SchoolException.NotFound();
        if (copy.Assignment!.Kind != AssignmentKind.Dictation) throw SchoolException.Conflict("Seules les dictées peuvent être corrigées pour l'instant.");
        if (copy.Pages.Exists(p => p.ReadingStatus != ReadingStatus.Checked)) throw SchoolException.Conflict("Vérifiez d'abord la lecture de toutes les pages de cette copie.");
        return copy;
    }

    private async Task<CopyGrading> FindGradingAsync(Submission copy, CancellationToken ct) =>
        await db.CopyGradings.SingleOrDefaultAsync(g => g.SubmissionId == copy.Id, ct)
            ?? throw TextChanged();

    private static SchoolException TextChanged() => SchoolException.Conflict("Le texte a changé depuis cette correction. Rechargez la page.");

    private async Task<CopyGrading> StartAsync(Submission copy, CancellationToken ct)
    {
        var grading = await CompareAsync(copy, ct);
        db.CopyGradings.Add(grading);
        try
        {
            await db.SaveChangesAsync(ct);
            return grading;
        }
        catch (DbUpdateException)
        {
            // Asked twice at the same moment: the first grading saved is the good one.
            db.Entry(grading).State = EntityState.Detached;
            return await FindGradingAsync(copy, ct);
        }
    }

    private async Task<CopyGrading> CompareAsync(Submission copy, CancellationToken ct)
    {
        var length = DictationText.CountWords(copy.Assignment!.ReferenceText);
        if (length == 0) throw SchoolException.Conflict("Ajoutez d'abord le texte dicté au devoir.");
        var grading = new CopyGrading { SubmissionId = copy.Id, Dictation = "", Length = length };
        Write(grading, Compare(await PagesAsync(copy, ct), copy.Assignment.ReferenceText));
        return grading;
    }

    private Task<List<SubmissionPage>> PagesAsync(Submission copy, CancellationToken ct) =>
        db.SubmissionPages.Include(p => p.Reading).Where(p => p.SubmissionId == copy.Id).OrderBy(p => p.Number).ToListAsync(ct);

    private static ComparedDictation Compare(IEnumerable<SubmissionPage> pages, string referenceText)
    {
        var dictation = DictationComparison.Compare(WrittenPart.Split(pages.Select(p => (p.Id, p.Reading!.Lines))), referenceText);

        // Forgotten words do not count: without this, an empty copy would get the best score.
        if (!dictation.Words.Any(w => w.Written is not null && w.Expected is not null))
            throw SchoolException.Conflict("Aucun mot de cette copie ne correspond au texte dicté. Vérifiez le texte du devoir et la lecture de la copie.");
        return dictation;
    }

    /// <summary>Without an answer the categories stay empty: the teacher can choose them, and the score is the same.</summary>
    private async Task<IReadOnlyList<GradedWord>> AskCategoriesAsync(Classroom classroom, IReadOnlyList<GradedWord> words, CancellationToken ct)
    {
        if (classroom.IsExample) return ExampleDictation.Classify(words);
        if (!options.Value.IsConfigured || !words.Any(w => w.Mistake is { Category: null })) return words;
        try
        {
            return await FoundryCall.LimitAsync(
                limit => credits.SpendAsync(classroom.TeacherId, () => classifier.ClassifyAsync(words, limit), ct), options.Value.ChatTimeoutSeconds, ct);
        }
        catch (Exception e) when (FoundryCall.IsUnanswered(e, ct))
        {
            LogNotClassified(e.GetType().Name, (e as HttpRequestException)?.StatusCode);
            return words;
        }
    }

    /// <summary>Unless the teacher chose one, or the text changed while the model was answering.</summary>
    private static GradedWord WithCategory(GradedWord word, GradedWord? classified) =>
        word.Mistake is { Category: null } mistake && classified is not null && word.HasSameTextAs(classified)
            ? word with { Mistake = mistake with { Category = classified.Mistake?.Category } }
            : word;

    private static void Write(CopyGrading grading, ComparedDictation dictation)
    {
        grading.Dictation = dictation.Format();
        grading.Points = DictationScore.Points(grading.Length, DictationScore.CountedMistakes(dictation.Words, grading.Length), grading.HasCareBonus);
    }

    private static ComparedDictation Read(CopyGrading grading) => ComparedDictation.Parse(grading.Dictation);

    private static int TextWords(ComparedDictation dictation) => dictation.Words.Sum(w => w.Expected is null ? 0 : DictationText.CountWords(w.Expected));

    private static GradingDto ToDto(CopyGrading grading, int maxScore)
    {
        var dictation = Read(grading);
        var words = dictation.Words.Zip(DictationScore.WithinLength(dictation.Words, grading.Length), (w, within) => new GradedWordDto(w.Written, w.Expected, w.Mistake, within, w.Spot, w.Reading));
        return new([.. words], dictation.Outside, TextWords(dictation), grading.Length, grading.HasCareBonus,
            DictationScore.CountedMistakes(dictation.Words, grading.Length), DictationScore.Score(grading.Points, grading.Length, maxScore),
            maxScore, DictationScore.Percent(grading.Points, grading.Length), grading.IsApproved);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The mistakes of a copy were not classified: {Error} ({Status})")]
    private partial void LogNotClassified(string error, System.Net.HttpStatusCode? status);
}
