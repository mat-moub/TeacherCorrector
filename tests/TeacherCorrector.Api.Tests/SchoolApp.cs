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
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Tests;

/// <summary>The real application on an in-memory SQLite database, which enforces foreign keys and unique indexes.</summary>
public sealed class SchoolApp : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@ecole.test";
    public const string Password = "mot-de-passe-de-test";
    private readonly SqliteConnection connection = new("DataSource=:memory:");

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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using (var db = new AppDbContext(options)) db.Database.EnsureCreated();

        builder.UseEnvironment("Testing");
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", Password);
        builder.UseSetting("Storage:Path", StoragePath);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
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
