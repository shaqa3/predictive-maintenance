using System.Text.Json;
using PredictiveMaintenance;

var builder = WebApplication.CreateBuilder(args);

var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
var modelPath = Path.Combine(AppContext.BaseDirectory, "rul-model.zip");
var trainPath = Path.Combine(dataDir, "train_FD001.txt");
var testPath = Path.Combine(dataDir, "test_FD001.txt");
var rulPath = Path.Combine(dataDir, "RUL_FD001.txt");

// Train once and cache the model; subsequent starts load it and just re-score
// the test set for the metrics panel.
var model = new RulModel();
if (model.TryLoad(modelPath, testPath, rulPath, trainPath))
    Console.WriteLine("Loaded cached RUL model.");
else
{
    Console.WriteLine("Training RUL model…");
    model.TrainAndEvaluate(trainPath, testPath, rulPath, saveTo: modelPath);
}
var m = model.Metrics!;
Console.WriteLine($"Model ready — RMSE {m.Rmse:F2}, MAE {m.Mae:F2}, R2 {m.R2:F3} over {m.TestEngines} test engines.");

var fleet = new FleetSimulator(model, testPath, rulPath);

builder.Services.AddSingleton(model);
builder.Services.AddSingleton(fleet);
builder.Services.AddHostedService<ReplayService>();

builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

const string CorsPolicy = "frontend";
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicy, policy => policy
        .WithOrigins("http://localhost:5173", "http://localhost:4173")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var app = builder.Build();

app.UseCors(CorsPolicy);

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/model", (RulModel rm) => Results.Ok(rm.Metrics));
app.MapGet("/api/fleet", (FleetSimulator f) => Results.Ok(f.Latest));
app.MapHub<TelemetryHub>("/hubs/telemetry");

app.Run();
