using EventNotificationService.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace EventNotificationService.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        //настройка индексов для производительности
        modelBuilder.Entity<Event>()
            .HasIndex(e => e.StartTime);

        modelBuilder.Entity<Subscriber>()
            .HasIndex(s => s.TelegramChatId)
            .IsUnique();
    }
}