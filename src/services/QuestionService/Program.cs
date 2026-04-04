using FluentValidation;
using Microsoft.EntityFrameworkCore;
using QuestionService.Data;
using QuestionService.Endpoints;
using QuestionService.Validators;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddValidatorsFromAssemblyContaining<CreateQuotationDtoValidator>();
builder.Services.AddOpenApi();
builder.AddServiceDefaults();
builder.Services.AddAuthentication()
    .AddKeycloakJwtBearer(serviceName: "keycloak", realm: "atur", options =>
    {
        options.RequireHttpsMetadata = false;
        options.Audience = "atur";
    });
builder.Services.AddAuthorization();

var connString = builder.Configuration.GetConnectionString("questionDb");

builder.Services.AddDbContext<QuestionDbContext>(options =>
{
    options.UseNpgsql(connString);
}, optionsLifetime: ServiceLifetime.Singleton);

// builder.AddNpgsqlDbContext<QuestionDbContext>("questiondb");

builder.Services.AddTransient<QuestionEndpoints>();
builder.Services.AddTransient<TagEndpoints>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();

using var scope = app.Services.CreateScope();
var services = scope.ServiceProvider;
try
{
    var context = services.GetRequiredService<QuestionDbContext>();
    await context.Database.MigrateAsync();
}
catch (Exception ex)
{
    var logger = services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "An error occurred while migrating or seeding the database.");
}

// Map endpoint groups
app.MapWeatherEndpoints();
var questionEndpoints = app.Services.GetRequiredService<QuestionEndpoints>();
var tagEndpoints = app.Services.GetRequiredService<TagEndpoints>();
questionEndpoints.MapQuestionEndpoints(app);
tagEndpoints.MapTagEndpoints(app);

app.Run();
