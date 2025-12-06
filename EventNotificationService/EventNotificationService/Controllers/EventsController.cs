using EventNotificationService.Data;
using EventNotificationService.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventNotificationService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<EventsController> _logger;

    public EventsController(AppDbContext context, ILogger<EventsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetTodaysEvents()
    {
        var today = DateTime.UtcNow.Date;
        var events = await _context.Events
            .Where(e => e.StartTime.Date == today)
            .OrderBy(e => e.StartTime)
            .ToListAsync();

        return Ok(events);
    }

    [HttpPost]
    public async Task<IActionResult> CreateEvent([FromBody] Event newEvent)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        _context.Events.Add(newEvent);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Создано новое мероприятие: {EventTitle}", newEvent.Title);
        return CreatedAtAction(nameof(GetTodaysEvents), new { id = newEvent.Id }, newEvent);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllEvents()
    {
        var events = await _context.Events
            .OrderBy(e => e.StartTime)
            .ToListAsync();
        return Ok(events);
    }
}