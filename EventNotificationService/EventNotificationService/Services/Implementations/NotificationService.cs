using EventNotificationService.Data;
using EventNotificationService.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace EventNotificationService.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _context;
    private readonly ITelegramBotService _botService;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext context, ITelegramBotService botService, ILogger<NotificationService> logger)
    {
        _context = context;
        _botService = botService;
        _logger = logger;
    }

    public async Task SendDailyNotificationsAsync()
    {
        _logger.LogInformation("Запуск ежедневной рассылки уведомлений...");

        try
        {
            var today = DateTime.UtcNow.Date;
            var todaysEvents = await _context.Events
                .Where(e => e.StartTime.Date == today)
                .OrderBy(e => e.StartTime)
                .ToListAsync();

            if (!todaysEvents.Any())
            {
                _logger.LogInformation("На сегодня мероприятий не найдено");
                return;
            }

            var messageText = "🎉 <b>Мероприятия на сегодня:</b>\n\n";
            foreach (var eventItem in todaysEvents)
            {
                messageText += $"▪️ <b>{eventItem.StartTime:HH:mm}</b> - {eventItem.Title}";
                if (!string.IsNullOrEmpty(eventItem.Location))
                    messageText += $"\n   🗺 {eventItem.Location}";
                messageText += "\n\n";
            }

            var activeSubscribers = await _context.Subscribers
                .Where(s => s.IsActive)
                .ToListAsync();

            _logger.LogInformation("Отправка уведомлений {SubscriberCount} подписчикам", activeSubscribers.Count);

            // В методе SendDailyNotificationsAsync
            foreach (var subscriber in activeSubscribers)
            {
                try
                {
                    await _botService.SendMessageAsync(subscriber.TelegramChatId, messageText);
                }
                catch (Exception ex) when (ex.Message.Contains("Forbidden") || ex.Message.Contains("chat not found"))
                {
                    // Помечаем подписчика как неактивного
                    subscriber.IsActive = false;
                    await _context.SaveChangesAsync();
                    _logger.LogWarning("Подписчик {ChatId} деактивирован", subscriber.TelegramChatId);
                }
            }

            _logger.LogInformation("Ежедневная рассылка завершена успешно");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка в ежедневной рассылке уведомлений");
        }
    }
}