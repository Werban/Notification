namespace EventNotificationService.Services.Interfaces;

public interface INotificationService
{
    Task SendDailyNotificationsAsync();
}