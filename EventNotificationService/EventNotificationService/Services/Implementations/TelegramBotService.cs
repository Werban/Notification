using EventNotificationService.Data;
using EventNotificationService.Data.Entities;
using EventNotificationService.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace EventNotificationService.Services.Implementations;

public class TelegramBotService : ITelegramBotService, IHostedService
{
    private readonly ILogger<TelegramBotService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private TelegramBotClient? _botClient;

    public TelegramBotService(ILogger<TelegramBotService> logger, IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _configuration = configuration;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var token = _configuration["TelegramBotToken"];
        if (string.IsNullOrEmpty(token))
        {
            _logger.LogError("TelegramBotToken не настроен в appsettings.json");
            return Task.CompletedTask;
        }

        _botClient = new TelegramBotClient(token);

        // Настройка получения обновлений
        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = Array.Empty<UpdateType>()
        };

        // Запуск получения обновлений
        _botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            pollingErrorHandler: HandlePollingErrorAsync,
            receiverOptions: receiverOptions,
            cancellationToken: cancellationToken
        );

        _logger.LogInformation("Telegram Bot Service запущен");
        return Task.CompletedTask;
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.Message is not { } message || message.Text is not { } messageText)
            return;

        var chatId = message.Chat.Id;
        _logger.LogInformation("Получено сообщение: {MessageText} от chat {ChatId}", messageText, chatId);

        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (messageText.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            var existingSub = await dbContext.Subscribers
                .FirstOrDefaultAsync(s => s.TelegramChatId == chatId, cancellationToken);

            if (existingSub == null)
            {
                var newSubscriber = new Subscriber
                {
                    TelegramChatId = chatId,
                    TelegramUsername = message.Chat.Username
                };

                dbContext.Subscribers.Add(newSubscriber);
                await dbContext.SaveChangesAsync(cancellationToken);

                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "✅ Вы подписались на ежедневные уведомления о мероприятиях! Каждое утро вы будете получать расписание событий на день.",
                    cancellationToken: cancellationToken);
            }
            else
            {
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "ℹ️ Вы уже подписаны на уведомления.",
                    cancellationToken: cancellationToken);
            }
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Ошибка polling Telegram Bot");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Telegram Bot Service остановлен");
        return Task.CompletedTask;
    }

    public async Task SendMessageAsync(long chatId, string message, CancellationToken cancellationToken = default)
    {
        if (_botClient == null)
            throw new InvalidOperationException("Bot client не инициализирован");

        await _botClient.SendTextMessageAsync(
            chatId: chatId,
            text: message,
            parseMode: ParseMode.Html,
            cancellationToken: cancellationToken);
    }
}