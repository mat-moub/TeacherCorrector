using Microsoft.Extensions.Options;

namespace TeacherCorrector.Api.Credits;

/// <summary>
/// Adds up what the AI calls of one request, or of one page reading, cost. The clients report to it; the amounts are in
/// millionths of a euro.
/// </summary>
public sealed class AiMeter(IOptions<CreditOptions> options)
{
    private long total;

    public void AddDocumentIntelligencePage() => Add(options.Value.DocumentIntelligenceEurosPerThousandPages * 1000);

    public void AddMistralPage() => Add(options.Value.MistralEurosPerThousandPages * 1000);

    /// <summary>A price per million tokens in euros is also the price of one token in millionths of a euro.</summary>
    public void AddChat(int inputTokens, int outputTokens) =>
        Add((inputTokens * options.Value.ChatEurosPerMillionInputTokens) + (outputTokens * options.Value.ChatEurosPerMillionOutputTokens));

    /// <summary>The cost not charged yet, which is then forgotten.</summary>
    public long Take() => Interlocked.Exchange(ref total, 0);

    // The two readers of a page report at the same time.
    private void Add(decimal microEuros) => Interlocked.Add(ref total, (long)Math.Ceiling(microEuros));
}
