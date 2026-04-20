using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using TFG.API.Middleware;
using TFG.Application.Interfaces.Predictions;
using TFG.Application.Interfaces.UseCases;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Application.Services;
using TFG.Application.UseCases;
using TFG.Application.UseCases.Surveys;
using TFG.Domain.Interfaces;
using TFG.Infrastructure.Commands;
using TFG.Infrastructure.Persistence;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.PredictionModels;



var builder = WebApplication.CreateBuilder(args);

// Add controllers to the container.
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//AppDbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(8, 0, 45)),
        mysqlOptions =>
        {
            mysqlOptions.EnableRetryOnFailure(
                10,
                TimeSpan.FromSeconds(5),
                null);
        }

    ));

//Use Cases
builder.Services.AddScoped<ICreateUserUseCase, CreateUserUseCase>();
builder.Services.AddScoped<IObtainAllMusicalGenresUseCase, ObtainAllMusicalGenresUseCase>();
builder.Services.AddScoped<IFindUserByIdUseCase, FindUserByIdUseCase>();
builder.Services.AddScoped<IUpdateUserUseCase, UpdateUserUseCase>();
builder.Services.AddScoped<IDeleteUserUseCase, DeleteUserUseCase>();
builder.Services.AddScoped<IGetNextComparisonUseCase, GetNextComparisonUseCase>();
builder.Services.AddScoped<IRecordChoiceUseCase, RecordChoiceUseCase>();
builder.Services.AddScoped<IGoBackUseCase, GoBackUseCase>();
builder.Services.AddScoped<ICancelProgressUseCase, CancelProgressUseCase>();
builder.Services.AddScoped<IGetUserSurveyStatusesUseCase, GetUserSurveyStatusesUseCase>();

// Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IMusicalGenreRepository, MusicalGenreRepository>();
builder.Services.AddScoped<ISurveyRepository, SurveyRepository>();
builder.Services.AddScoped<IUserSurveyRepository, UserSurveyRepository>();
builder.Services.AddScoped<IPredictionLogRepository, PredictionLogRepository>();
builder.Services.AddScoped<IGetSurveyAudioUrlsUseCase, GetSurveyAudioUrlsUseCase>();

// Prediction models 

// Truncated SVD variants (k = 1 to 5 singular values)
builder.Services.AddTransient<IPredictionModel>(_ => new SvdPredictionModel(k: 1));
builder.Services.AddTransient<IPredictionModel>(_ => new SvdPredictionModel(k: 2));
builder.Services.AddTransient<IPredictionModel>(_ => new SvdPredictionModel(k: 3));
builder.Services.AddTransient<IPredictionModel>(_ => new SvdPredictionModel(k: 4));
builder.Services.AddTransient<IPredictionModel>(_ => new SvdPredictionModel(k: 5));

// Full SVD: k = null → all non-zero singular values are kept.
// Acts as an upper-bound baseline for imputation-based SVD.
builder.Services.AddTransient<IPredictionModel>(_ => new SvdPredictionModel(k: null));

// Funk SVD
builder.Services.AddTransient<IPredictionModel, FunkSVDPredictionModel>();

// RankNET
builder.Services.AddTransient<IPredictionModel, RankNetPredictionModel>();

//Services
StaticFileUrlService.Configure(builder.Configuration);

builder.Services.AddScoped<ModelSnapshotService>();
builder.Services.AddScoped<SurveyStatsService>();
builder.Services.AddScoped<SvdMatrixService>();
builder.Services.AddScoped<BestRoomService>();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("ConfiguredPolicy", policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

var env = app.Environment;

if (!env.IsEnvironment("Testing"))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(
        Path.Combine(env.ContentRootPath, "../../audios")),
        RequestPath = "/api/v1/audios"
    });
}

// Add global exception handling middleware
app.UseMiddleware<GlobalExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ConfiguredPolicy");

app.UseAuthorization();

app.MapControllers();

if (!env.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

   
    if (db.Database.IsRelational())
    {
        db.Database.Migrate();
    }
    else
    {
        // For in memory database
        db.Database.EnsureCreated();
    }
}

if (args.Contains("--command"))
{
    await ConsoleCommandRunner.RunAsync(args, app);
    return;
}

app.Run();

public partial class Program { }