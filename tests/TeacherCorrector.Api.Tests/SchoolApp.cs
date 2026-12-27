using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Mail;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Tests;

/// <summary>The real application on an in-memory SQLite database, which enforces foreign keys and unique indexes.</summary>
public sealed class SchoolApp : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@ecole.test";
    public const string Password = "mot-de-passe-de-test";
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public FakeReader MainReader { get; } = new();
    public FakeReader SecondReader { get; } = new();
    public FakeSorter Sorter { get; } = new();
    public FakeZoneFinder ZoneFinder { get; } = new();
    public FakeMathsReader MathsReader { get; } = new();
    public FakeReader MathsSecondReader { get; } = new();
    public FakeClassifier Classifier { get; } = new();
    public FakeTextFinder TextFinder { get; } = new();
    public FakeDeducer Deducer { get; } = new();
    public FakeExerciseReader ExerciseReader { get; } = new();
    public TestClock Clock { get; } = new();
    public UnsavedReadings UnsavedReadings { get; } = new();

    /// <summary>Empty to run the application without the reading, as before its setup.</summary>
    public string ReadingKey { get; init; } = "test-key";

    /// <summary>The messages sent, instead of Brevo.</summary>
    public FakeMailbox Mailbox { get; } = new();

    /// <summary>Empty to run the application before its messages are set up.</summary>
    public string MailKey { get; init; } = "mail-key";

    /// <summary>Whether teachers can sign up themselves.</summary>
    public bool IsRegistrationOpen { get; init; } = true;

    /// <summary>What the teachers without a school may spend together in a week, in euros. The default is the one of the application.</summary>
    public decimal CommonBudget { get; init; } = 20;

    /// <summary>What each teacher may spend on AI in a week, in euros. The default is the one of the application.</summary>
    public decimal WeeklyBudget { get; init; } = 5;

    /// <summary>Whether the application can be tried without an account.</summary>
    public bool IsDemoOpen { get; init; } = true;

    /// <summary>What the trials may spend together in a week, in euros. The default is the one of the application.</summary>
    public decimal CommonDemoBudget { get; init; } = 5;

    /// <summary>How many trials can exist at once. The default is the one of the application.</summary>
    public int MaxOpenTrials { get; init; } = 20;

    public string StoragePath { get; } = Path.Combine(Path.GetTempPath(), "teachercorrector-tests", Guid.NewGuid().ToString("N"));

    /// <summary>A client with its own cookies, signed in when an address is given.</summary>
    public async Task<HttpClient> ClientAsync(string? email = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(RequestHeaderProtection.HeaderName, "1");
        if (email is not null)
            (await client.PostAsJsonAsync("/api/session", new { email, password = Password, remember = false })).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Creates a teacher account, in the school the administrator heads or in none, and returns a client signed in with it.</summary>
    public async Task<HttpClient> TeacherAsync(string email, bool inSchool = true)
    {
        using var admin = await ClientAsync(AdminEmail);
        var headId = await admin.IdAsync();
        int? schoolId = inSchool
            ? (await admin.JsonAsync("/api/schools")).EnumerateArray().Single(s => s.GetProperty("headId").GetString() == headId).GetProperty("id").GetInt32()
            : null;
        (await admin.PostAsJsonAsync("/api/teachers", new { firstName = "Anne", lastName = "Martin", email, password = Password, schoolId })).EnsureSuccessStatusCode();
        return await ClientAsync(email);
    }

    /// <summary>Opens another school, headed by a new account, and returns a client signed in with it.</summary>
    public async Task<HttpClient> HeadAsync(string email)
    {
        var head = await TeacherAsync(email, inSchool: false);
        using var admin = await ClientAsync(AdminEmail);
        await admin.CreateAsync("/api/schools", new { name = "École des Tilleuls", headId = await head.IdAsync() });
        return head;
    }

    /// <summary>Reads the next waiting page, as the background worker does. It is not started: tests choose the moment.</summary>
    public async Task<bool> ReadNextAsync(CancellationToken ct = default)
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PageReadingQueue>().ReadNextAsync(ct);
    }

    /// <summary>Erases the trials that are over, as the background worker does.</summary>
    public async Task CleanDemoAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoCleaner>().DeleteEndedAsync(CancellationToken.None);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using (var db = new AppDbContext(options)) db.Database.EnsureCreated();

        builder.UseEnvironment("Testing");
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", Password);
        builder.UseSetting("Storage:Path", StoragePath);
        builder.UseSetting("OpenAI:Endpoint", "https://reading.test/openai/v1");
        builder.UseSetting("OpenAI:ApiKey", ReadingKey);
        builder.UseSetting("Credits:WeeklyBudgetInEuros", WeeklyBudget.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Credits:CommonBudgetWithoutSchoolInEuros", CommonBudget.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Credits:CommonDemoBudgetInEuros", CommonDemoBudget.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Demo:IsOpen", IsDemoOpen.ToString());
        builder.UseSetting("Demo:MaxOpenTrials", MaxOpenTrials.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Mail:ApiKey", MailKey);
        builder.UseSetting("Mail:SenderAddress", "bonjour@site.test");
        builder.UseSetting("Mail:ContactAddress", "contact@site.test");
        builder.UseSetting("Mail:SiteAddress", "https://site.test");
        builder.UseSetting("Registration:IsOpen", IsRegistrationOpen.ToString());
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection).AddInterceptors(UnsavedReadings));
            services.Remove(services.Single(s => s.ServiceType == typeof(IHostedService) && s.ImplementationType == typeof(PageReadingWorker)));
            services.Remove(services.Single(s => s.ServiceType == typeof(IHostedService) && s.ImplementationType == typeof(DemoCleaningWorker)));
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IMailSender>(Mailbox);
            // The fakes report their calls to the meter of the request, as the real clients do.
            services.AddKeyedTransient<IPageReader>(ReaderRole.Main, (provider, _) => MainReader.BilledBy(provider, meter => meter.AddDocumentIntelligencePage()));
            services.AddKeyedTransient<IPageReader>(ReaderRole.Second, (provider, _) => SecondReader.BilledBy(provider, meter => meter.AddMistralPage()));
            services.AddSingleton<IPageSorter>(Sorter);
            services.AddTransient<IZoneFinder>(ZoneFinder.BilledBy);
            services.AddTransient<IMathsReader>(MathsReader.BilledBy);
            services.AddKeyedTransient<IPageReader>(ReaderRole.MathsSecond, (provider, _) => MathsSecondReader.BilledBy(provider, meter => meter.AddMistralPage()));
            services.AddTransient<IMistakeClassifier>(Classifier.BilledBy);
            services.AddTransient<ITextReader>(provider => new FakeTextReader(SecondReader.BilledBy(provider, meter => meter.AddMistralPage())));
            services.AddTransient<ITextFinder>(TextFinder.BilledBy);
            services.AddTransient<ITextDeducer>(Deducer.BilledBy);
            services.AddTransient<IExerciseReader>(ExerciseReader.BilledBy);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        connection.Dispose();
        if (Directory.Exists(StoragePath)) Directory.Delete(StoragePath, recursive: true);
    }
}

/// <summary>Makes the database refuse what was read on the pages, as when two changes collide.</summary>
public sealed class UnsavedReadings : SaveChangesInterceptor
{
    public bool IsOn { get; set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (IsOn && eventData.Context!.ChangeTracker.Entries<PageReading>().Any(r => r.State == EntityState.Added)) throw new DbUpdateException("refused");
        return ValueTask.FromResult(result);
    }
}

/// <summary>Keeps the messages instead of sending them.</summary>
public sealed class FakeMailbox : IMailSender
{
    private readonly ConcurrentQueue<Message> messages = new();

    public IReadOnlyCollection<Message> Messages => messages;
    public bool IsDown { get; set; }

    public Task SendAsync(Message message, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (IsDown) throw SchoolException.Unavailable("L'e-mail n'a pas pu partir.");
        messages.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>What the link of the last message sent to an address carries.</summary>
    public (string UserId, string Token) LastLink(string address)
    {
        var fragment = Regex.Match(messages.Last(m => m.To == address).Text, "#compte=(?<id>[^&]+)&jeton=(?<token>[^\\s]+)");
        return (Uri.UnescapeDataString(fragment.Groups["id"].Value), Uri.UnescapeDataString(fragment.Groups["token"].Value));
    }
}

/// <summary>Answers with made-up lines instead of calling Azure.</summary>
public sealed class FakeReader : IPageReader
{
    public string[] Lines { get; set; } = [];

    /// <summary>The place given to every word.</summary>
    public WordPlace? Place { get; set; }
    public Exception? Failure { get; set; }
    public int Calls { get; private set; }

    /// <summary>The last photo received.</summary>
    public byte[] Photo { get; private set; } = [];

    /// <summary>What happens while the page is being read.</summary>
    public Func<Task>? Meanwhile { get; set; }

    private Action? bill;

    public FakeReader BilledBy(IServiceProvider provider, Action<AiMeter> price)
    {
        var meter = provider.GetRequiredService<AiMeter>();
        bill = () => price(meter);
        return this;
    }

    public async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Calls++;
        await using (var content = photo.Open())
        {
            Photo = new byte[content.Length];
            await content.ReadExactlyAsync(Photo, ct);
        }

        if (Meanwhile is not null) await Meanwhile();
        if (Failure is not null) throw Failure;
        bill?.Invoke();
        return [.. Lines.Select(l => l.Split(' ').Select(w => new SeenWord(w, Place)).ToList())];
    }
}

/// <summary>Finds made-up zones instead of asking the chat model.</summary>
public sealed class FakeZoneFinder : IZoneFinder
{
    public PageZones Zones { get; set; } = new(null, []);
    public Exception? Failure { get; set; }
    public int Calls { get; private set; }
    private AiMeter? meter;

    public FakeZoneFinder BilledBy(IServiceProvider provider)
    {
        meter = provider.GetRequiredService<AiMeter>();
        return this;
    }

    public Task<PageZones> FindAsync(PagePhoto photo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Calls++;
        if (Failure is not null) throw Failure;
        meter?.AddChat(0, SchoolRequests.TokensForOneCredit);
        return Task.FromResult(Zones);
    }
}

/// <summary>Answers with a made-up page of maths instead of asking the chat model.</summary>
public sealed class FakeMathsReader : IMathsReader
{
    public MathsPage Page { get; set; } = new(null, []);

    /// <summary>The answers to give before <see cref="Page"/>, one for each photo.</summary>
    public Queue<MathsPage> Parts { get; } = [];
    public int Calls { get; private set; }
    public Exception? Failure { get; set; }
    private AiMeter? meter;

    public FakeMathsReader BilledBy(IServiceProvider provider)
    {
        meter = provider.GetRequiredService<AiMeter>();
        return this;
    }

    public Task<MathsPage> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Calls++;
        if (Failure is not null) throw Failure;
        meter?.AddChat(0, SchoolRequests.TokensForOneCredit);
        return Task.FromResult(Parts.TryDequeue(out var part) ? part : Page);
    }
}

/// <summary>Finds a made-up name, and sets the given words aside, instead of asking the chat model.</summary>
public sealed class FakeSorter : IPageSorter
{
    public PupilName? Name { get; set; }
    public string[] Outside { get; set; } = [];
    public Exception? Failure { get; set; }

    public Task<PageParts> SortAsync(PagePhoto photo, IReadOnlyList<IReadOnlyList<ReadWord>> lines, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (Failure is not null) throw Failure;
        var outside = lines.SelectMany(line => line).Select((word, position) => (word, position)).Where(w => Outside.Contains(w.word.Text)).Select(w => w.position);
        return Task.FromResult(new PageParts(Name, outside.ToHashSet()));
    }
}

/// <summary>Answers with a made-up text, and keeps the copies received.</summary>
public sealed class FakeTextReader(FakeReader reader) : ITextReader
{
    public async Task<string> ReadAsync(PagePhoto photo, CancellationToken ct) =>
        string.Join('\n', (await reader.ReadAsync(photo, ct)).Select(line => string.Join(' ', line.Select(w => w.Text))));
}

public sealed class FakeTextFinder : ITextFinder
{
    public IReadOnlyList<WordPlace> Places { get; set; } = [];
    public Exception? Failure { get; set; }
    private AiMeter? meter;

    public FakeTextFinder BilledBy(IServiceProvider provider)
    {
        meter = provider.GetRequiredService<AiMeter>();
        return this;
    }

    public Task<IReadOnlyList<WordPlace>> FindAsync(PagePhoto photo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (Failure is not null) throw Failure;
        meter?.AddMistralPage();
        return Task.FromResult(Places);
    }
}

public sealed class FakeDeducer : ITextDeducer
{
    public IReadOnlyList<string> Copies { get; private set; } = [];
    public Exception? Failure { get; set; }
    private AiMeter? meter;

    public FakeDeducer BilledBy(IServiceProvider provider)
    {
        meter = provider.GetRequiredService<AiMeter>();
        return this;
    }

    public Task<string> DeduceAsync(IReadOnlyList<string> copies, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Copies = copies;
        meter?.AddChat(0, SchoolRequests.TokensForOneCredit);
        return Failure is null ? Task.FromResult("Le chat dort.") : throw Failure;
    }
}

/// <summary>Answers with a made-up exercise instead of asking the chat model.</summary>
public sealed class FakeExerciseReader : IExerciseReader
{
    public IReadOnlyList<ExerciseLine> Lines { get; set; } = [];
    public Exception? Failure { get; set; }

    /// <summary>The last photo received.</summary>
    public PagePhoto? Photo { get; private set; }
    private AiMeter? meter;

    public FakeExerciseReader BilledBy(IServiceProvider provider)
    {
        meter = provider.GetRequiredService<AiMeter>();
        return this;
    }

    public Task<IReadOnlyList<ExerciseLine>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (Failure is not null) throw Failure;
        Photo = photo;
        meter?.AddChat(0, SchoolRequests.TokensForOneCredit);
        return Task.FromResult(Lines);
    }
}

/// <summary>Calls every mistake a homophone instead of asking the chat model.</summary>
public sealed class FakeClassifier : IMistakeClassifier
{
    public Exception? Failure { get; set; }

    /// <summary>What happens while the model is answering.</summary>
    public Func<Task>? Meanwhile { get; set; }

    private AiMeter? meter;

    public FakeClassifier BilledBy(IServiceProvider provider)
    {
        meter = provider.GetRequiredService<AiMeter>();
        return this;
    }

    public async Task<IReadOnlyList<GradedWord>> ClassifyAsync(IReadOnlyList<GradedWord> words, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (Meanwhile is not null) await Meanwhile();
        if (Failure is not null) throw Failure;
        meter?.AddChat(0, SchoolRequests.TokensForOneCredit);
        return [.. words.Select(w => w.Mistake is { Category: null } mistake ? w with { Mistake = mistake with { Category = MistakeCategory.Homophone } } : w)];
    }
}

/// <summary>The real time, which a test can move forward.</summary>
public sealed class TestClock : TimeProvider
{
    private TimeSpan offset;

    public void Advance(TimeSpan by) => offset += by;

    public void MoveTo(DateTimeOffset moment) => offset = moment - base.GetUtcNow();

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + offset;
}

internal static class SchoolRequests
{
    /// <summary>Output tokens of the chat model worth one credit, at the prices of the application.</summary>
    public const int TokensForOneCredit = 10_000;

    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3];

    public static async Task<JsonElement> JsonAsync(this HttpClient client, string path) => await client.GetFromJsonAsync<JsonElement>(path);

    /// <summary>The account signed in.</summary>
    public static async Task<string> IdAsync(this HttpClient client) => (await client.JsonAsync("/api/session")).GetProperty("id").GetString()!;

    /// <summary>What teachers type to join the school of this head.</summary>
    public static async Task<string> SchoolCodeAsync(this HttpClient head) => (await head.JsonAsync("/api/school")).GetProperty("code").GetString()!;

    public static Task<HttpResponseMessage> JoinAsync(this HttpClient teacher, string code) => teacher.PutAsJsonAsync("/api/school", new { code });

    public static async Task<int> CreateAsync(this HttpClient client, string path, object body)
    {
        var response = await client.PostAsJsonAsync(path, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    /// <summary>A class of two students with one dictation.</summary>
    public static async Task<(int ClassroomId, int AssignmentId, int[] StudentIds)> ClassAsync(this HttpClient client)
    {
        var classroom = await client.CreateAsync("/api/classrooms", new { name = "CE2 A", level = "CE2" });
        (await client.PostAsJsonAsync($"/api/classrooms/{classroom}/students", new[]
        {
            new { firstName = "Zoé", lastName = "Bernard" },
            new { firstName = "Adam", lastName = "Petit" }
        })).EnsureSuccessStatusCode();
        var assignment = await client.CreateAsync("/api/assignments",
            new { title = "Dictée 1", kind = "Dictation", givenOn = "2026-12-01", referenceText = "Le chat dort.", maxScore = 20, classroomId = classroom });
        var students = await client.JsonAsync($"/api/students?classroomId={classroom}");
        return (classroom, assignment, [.. students.EnumerateArray().Select(s => s.GetProperty("id").GetInt32())]);
    }

    public static Task<HttpResponseMessage> SendPageAsync(this HttpClient client, int assignmentId, int studentId, byte[] content) =>
        client.SendPhotoAsync($"/api/assignments/{assignmentId}/students/{studentId}/pages", content);

    public static async Task<HttpResponseMessage> SendPhotoAsync(this HttpClient client, string path, byte[]? content = null)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(content ?? Jpeg);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "photo.jpg");
        return await client.PostAsync(path, form);
    }
}
