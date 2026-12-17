using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The real application on an in-memory SQLite database, which enforces foreign keys and unique indexes.</summary>
public sealed class SchoolApp : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@ecole.test";
    public const string Password = "mot-de-passe-de-test";
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public FakeReader MainReader { get; } = new();
    public FakeReader SecondReader { get; } = new();
    public FakeClassifier Classifier { get; } = new();
    public TestClock Clock { get; } = new();

    /// <summary>Empty to run the application without the reading, as before its setup.</summary>
    public string ReadingKey { get; init; } = "test-key";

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

    /// <summary>Creates a teacher account and returns a client signed in with it.</summary>
    public async Task<HttpClient> TeacherAsync(string email)
    {
        using var admin = await ClientAsync(AdminEmail);
        (await admin.PostAsJsonAsync("/api/teachers", new { firstName = "Anne", lastName = "Martin", email, password = Password })).EnsureSuccessStatusCode();
        return await ClientAsync(email);
    }

    /// <summary>Reads the next waiting page, as the background worker does. It is not started: tests choose the moment.</summary>
    public async Task<bool> ReadNextAsync(CancellationToken ct = default)
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PageReadingQueue>().ReadNextAsync(ct);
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
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
            services.Remove(services.Single(s => s.ServiceType == typeof(IHostedService) && s.ImplementationType == typeof(PageReadingWorker)));
            services.AddSingleton<TimeProvider>(Clock);
            services.AddKeyedSingleton<IPageReader>(ReaderRole.Main, MainReader);
            services.AddKeyedSingleton<IPageReader>(ReaderRole.Second, SecondReader);
            services.AddSingleton<IMistakeClassifier>(Classifier);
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

/// <summary>Answers with made-up lines instead of calling Azure.</summary>
public sealed class FakeReader : IPageReader
{
    public string[] Lines { get; set; } = [];
    public Exception? Failure { get; set; }
    public int Calls { get; private set; }

    /// <summary>What happens while the page is being read.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Calls++;
        if (Meanwhile is not null) await Meanwhile();
        if (Failure is not null) throw Failure;
        return [.. Lines.Select(l => l.Split(' '))];
    }
}

/// <summary>Calls every mistake a homophone instead of asking the chat model.</summary>
public sealed class FakeClassifier : IMistakeClassifier
{
    public Exception? Failure { get; set; }

    /// <summary>What happens while the model is answering.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public async Task<IReadOnlyList<GradedWord>> ClassifyAsync(IReadOnlyList<GradedWord> words, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (Meanwhile is not null) await Meanwhile();
        if (Failure is not null) throw Failure;
        return [.. words.Select(w => w.Mistake is { Category: null } mistake ? w with { Mistake = mistake with { Category = MistakeCategory.Homophone } } : w)];
    }
}

/// <summary>The real time, which a test can move forward.</summary>
public sealed class TestClock : TimeProvider
{
    private TimeSpan offset;

    public void Advance(TimeSpan by) => offset += by;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + offset;
}

internal static class SchoolRequests
{
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3];

    public static async Task<JsonElement> JsonAsync(this HttpClient client, string path) => await client.GetFromJsonAsync<JsonElement>(path);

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

    public static async Task<HttpResponseMessage> SendPageAsync(this HttpClient client, int assignmentId, int studentId, byte[] content)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "photo.jpg");
        return await client.PostAsync($"/api/assignments/{assignmentId}/students/{studentId}/pages", form);
    }
}
