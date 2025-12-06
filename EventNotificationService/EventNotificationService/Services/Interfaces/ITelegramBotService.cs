namespace EventNotificationService.Services.Interfaces;

public interface ITelegramBotService
{
    Task SendMessageAsync(long chatId, string message, CancellationToken cancellationToken = default);
}