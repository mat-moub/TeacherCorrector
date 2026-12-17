using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlServer(services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection") is { Length: > 0 } connection
        ? connection
        : throw new InvalidOperationException("Connection string 'DefaultConnection' not found.")));
builder.Services.AddSchoolIdentity();
builder.Services.AddSchoolServices(builder.Configuration);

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
    // Production applies its migrations before a deployment, not while the application starts.
    if (app.Environment.IsDevelopment()) await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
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
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Map("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
