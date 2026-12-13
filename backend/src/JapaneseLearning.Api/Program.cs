using System.Text.Json.Serialization;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.Admin;
using JapaneseLearning.Api.Features.Grammar;
using JapaneseLearning.Api.Features.NewWords;
using JapaneseLearning.Api.Features.Sentences;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ExamImportService>();
builder.Services.AddScoped<VocabularyUpserter>();
builder.Services.AddScoped<VocabularyImportService>();
builder.Services.AddScoped<SentenceImportService>();
builder.Services.AddScoped<ContentSyncService>();
builder.Services.AddScoped<GrammarService>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // UI thử API tại /scalar
}

app.UseCors();
app.MapControllers();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    await DbSeeder.MigrateAndSeedAsync(app.Services);

app.Run();

public partial class Program;
