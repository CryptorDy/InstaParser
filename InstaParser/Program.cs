using InstaParser.Data;
using Microsoft.EntityFrameworkCore;
using InstaParser.Services;
using InstaParser.Models;
using AutoMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Создаем фабрику логгеров, которая отключает EF логирование
var loggerFactory = LoggerFactory.Create(builder => 
{
    builder.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
    builder.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None);
});

// Add services to the container.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"), 
                    npgsqlOptions => {
                        // Увеличиваем таймауты для предотвращения ошибок при длительных операциях
                        npgsqlOptions.CommandTimeout(180); // 3 минуты для команд
                        npgsqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(30),
                            errorCodesToAdd: null);
                    })
           .UseLoggerFactory(loggerFactory));

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Регистрация AutoMapper
builder.Services.AddAutoMapper(typeof(Program));

// Регистрация сервисов для парсинга
builder.Services.AddHttpClient<ApifyService>();
builder.Services.AddScoped<ApifyTokenService>();
builder.Services.AddSingleton<IBackgroundTaskQueue>(ctx => new BackgroundTaskQueue(100)); // Емкость очереди
builder.Services.AddScoped<IInstagramWorker, InstagramWorker>();
builder.Services.AddScoped<IInstagramPersistenceService, InstagramPersistenceService>();
builder.Services.AddHostedService<QueuedHostedService>();
builder.Services.AddTransient<ProxyHttpClientHandler>();

// Сервис для работы с OpenRouter
builder.Services.Configure<OpenRouterSettings>(builder.Configuration.GetSection("OpenRouter"));
builder.Services.AddScoped<IAccountAnalysisWorker, AccountAnalysisWorker>();

// Регистрация сервисов для индексации аккаунтов
builder.Services.AddHttpClient<IAccountIndexerService, AccountIndexerService>();
builder.Services.AddSingleton<AccountIndexerWorker>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<AccountIndexerWorker>());

builder.Services.AddHttpClient<OpenRouterService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(5);
}).ConfigurePrimaryHttpMessageHandler<ProxyHttpClientHandler>();

var app = builder.Build();

// Инициализация БД
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();
        logger.LogInformation("База данных успешно инициализирована.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Произошла ошибка при инициализации базы данных.");
        // Можно добавить логику для остановки приложения, если БД критична
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Добавляем простой маршрут для проверки работоспособности
app.MapGet("/", () => "InstaParser API is running!");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
