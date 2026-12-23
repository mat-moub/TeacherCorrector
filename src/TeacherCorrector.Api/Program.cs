using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Guides;
using TeacherCorrector.Api.Mail;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlServer(
        services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection") is { Length: > 0 } connection
            ? connection
            : throw new InvalidOperationException("Connection string 'DefaultConnection' not found."),
        // Two people writing at the same moment can block each other: one of them then starts again.
        server => server.EnableRetryOnFailure()));
builder.Services.AddSchoolIdentity(builder.Configuration);
builder.Services.AddMail(builder.Configuration);
builder.Services.AddSchoolServices(builder.Configuration);
builder.Services.AddFoundry(builder.Configuration);
builder.Services.AddAiCredits(builder.Configuration);
builder.Services.AddPageReading();
builder.Services.AddGrading();
builder.Services.AddGuides();
builder.Services.AddDemo(builder.Configuration);

builder.Services.AddExceptionHandler<SchoolExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(new ProblemDetails
    {
        Status = StatusCodes.Status400BadRequest,
        Detail = "Certains champs sont vides ou incorrects. Vérifiez le formulaire."
    }));

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    // The tests run on SQLite, created from the model: the migrations are written for SQL Server.
    var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
    if (database.IsSqlServer()) await database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<AdministratorSeeder>().SeedAsync();
}

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRequestHeaderProtection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Map("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
