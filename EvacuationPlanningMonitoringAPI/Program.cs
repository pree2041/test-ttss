using EvacuationPlanningMonitoringAPI.Infrastructure;
using StackExchange.Redis;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
var options = ConfigurationOptions.Parse(redisConnection);
options.AllowAdmin = true;

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(options)
);

var app = builder.Build();
app.UseExceptionHandler();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Logger.LogInformation("EvacuationPlanningMonitoringAPI is starting...");
app.Run();