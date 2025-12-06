using EventNotificationService.Data;
using EventNotificationService.Data.Entities;
using EventNotificationService.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventNotificationService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestDataController : ControllerBase
{
    private readonly AppDbContext _context;

    public TestDataController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost("add-sample-events")]
    public async Task<IActionResult> AddSampleEvents()
    {
        var today = DateTime.Today;

        var sampleEvents = new List<Event>
        {
            new Event
            {
                Title = "Встреча клуба программирования",
                Description = "Обсуждение новых проектов и технологий",
                StartTime = today.AddHours(10), // Сегодня в 10:00
                Location = "Аудитория 301"
            },
            new Event
            {
                Title = "Спортивная тренировка",
                Description = "Футбол на стадионе",
                StartTime = today.AddHours(14), // Сегодня в 14:00
                Location = "Стадион главный"
            },
            new Event
            {
                Title = "Мастер-класс по дизайну",
                Description = "Основы графического дизайна для начинающих",
                StartTime = today.AddHours(16).AddMinutes(30), // Сегодня в 16:30
                Location = "Арт-студия"
            },
            new Event
            {
                Title = "Лекция по искусству",
                Description = "Современное искусство: тенденции и перспективы",
                StartTime = today.AddDays(1).AddHours(11), // Завтра в 11:00
                Location = "Лекционный зал"
            }
        };

        _context.Events.AddRange(sampleEvents);
        await _context.SaveChangesAsync();

        return Ok($"Добавлено {sampleEvents.Count} тестовых мероприятий");
    }

    [HttpPost("clear-events")]
    public async Task<IActionResult> ClearEvents()
    {
        var events = await _context.Events.ToListAsync();
        _context.Events.RemoveRange(events);
        await _context.SaveChangesAsync();

        return Ok("Все мероприятия удалены");
    }

    [HttpGet("list-events")]
    public async Task<IActionResult> ListEvents()
    {
        var events = await _context.Events
            .OrderBy(e => e.StartTime)
            .ToListAsync();

        return Ok(events);
    }

    [HttpPost("trigger-notifications")]
    public async Task<IActionResult> TriggerNotifications([FromServices] INotificationService notificationService)
    {
        try
        {
            await notificationService.SendDailyNotificationsAsync();
            return Ok("Уведомления успешно отправлены!");
        }
        catch (Exception ex)
        {
            return BadRequest($"Ошибка отправки: {ex.Message}");
        }
    }
}