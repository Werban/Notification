namespace EventNotificationService.Data.Entities;

public class Subscriber
{
    public int Id { get; set; }
    public long TelegramChatId { get; set; }
    public string? TelegramUsername { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;
}