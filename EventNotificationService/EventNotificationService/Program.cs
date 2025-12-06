using EventNotificationService.Data;
using EventNotificationService.Services.Implementations;
using EventNotificationService.Services.Interfaces;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Конфигурация
builder.Configuration.AddEnvironmentVariables();

// Добавление сервисов
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Сервисы приложения
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSingleton<ITelegramBotService, TelegramBotService>();
builder.Services.AddHostedService(provider => (TelegramBotService)provider.GetRequiredService<ITelegramBotService>());

// НАСТРОЙКА HANGFIRE
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))));

builder.Services.AddHangfireServer(); // Добавляем сервер Hangfire

var app = builder.Build();

// АВТОМАТИЧЕСКОЕ СОЗДАНИЕ БАЗЫ ДАННЫХ (без миграций)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Создаем базу если не существует (автоматически создаст все таблицы)
    await dbContext.Database.EnsureCreatedAsync();
    Console.WriteLine("Database created successfully!");

    // Проверяем, что таблицы создались
    var eventsCount = await dbContext.Events.CountAsync();
    var subscribersCount = await dbContext.Subscribers.CountAsync();
    Console.WriteLine($"Events table: {eventsCount} records");
    Console.WriteLine($"Subscribers table: {subscribersCount} records");
}

// НАСТРОЙКА ПАНЕЛИ УПРАВЛЕНИЯ HANGFIRE (для мониторинга)
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    // Для пет-проекта можно отключить авторизацию
    Authorization = new[] { new HangfireAllowAllAuthorizationFilter() },
    DashboardTitle = "Event Notifications Jobs"
});

// НАСТРОЙКА ПОВТОРЯЮЩЕЙСЯ ЗАДАЧИ 
using (var scope = app.Services.CreateScope())
{
    var recurringJobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

    //// ТЕСТОВАЯ РАССЫЛКА КАЖДУЮ МИНУТУ
    //recurringJobManager.AddOrUpdate<INotificationService>(
    //    "test-minute-notifications",
    //    service => service.SendDailyNotificationsAsync(),
    //    "* * * * *"); // Каждую минуту

    // Рассылка по будням в 09:00 UTC 
    recurringJobManager.AddOrUpdate<INotificationService>(
        "weekdays-morning-notifications",
        service => service.SendDailyNotificationsAsync(),
        "0 9 * * 1-5"); // Только по будням (пн-пт) в 09:00 UTC
}

// Конфигурация middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

// Фильтр авторизации, разрешающий всем доступ к панели Hangfire
public class HangfireAllowAllAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        // Разрешаем доступ всем
        return true;
    }
}