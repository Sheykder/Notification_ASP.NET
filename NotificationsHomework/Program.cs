using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationsHomework;
using NotificationsHomework.Data;
using NotificationsHomework.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("NotificationsDb"));

builder.Services.AddSingleton<NotificationBroadcaster>();

var app = builder.Build();

app.MapGet("/api/notifications/{userId}/unread", async (AppDbContext db, int userId) =>
{
    var notifications = await db.Notifications
        .Where(n => n.UserId == userId && !n.IsRead)
        .OrderByDescending(n => n.CreatedAt)
        .ToListAsync();

    return Results.Ok(notifications);
});

app.MapPost("/api/notifications/{userId}/mark-read", async (AppDbContext db, int userId) =>
{
    var updatedCount = await db.Notifications
        .Where(n => n.UserId == userId && !n.IsRead)
        .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));

    return Results.Ok(new { Updated = updatedCount });
});

app.MapGet("/api/notifications/{userId}/long-poll", async (AppDbContext db, int userId, CancellationToken ct) =>
{
    try
    {
        while (!ct.IsCancellationRequested)
        {
            var unreadNotifications = await db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync(ct);

            if (unreadNotifications.Any())
            {
                return Results.Ok(unreadNotifications);
            }

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
    }
    catch (OperationCanceledException)
    {
        // Client disconnected or request timed out.
    }

    return Results.NoContent();
});

app.MapGet("/api/notifications/stream", async (HttpContext ctx, NotificationBroadcaster broadcaster, CancellationToken ct) =>
{
    ctx.Response.Headers.Append("Content-Type", "text/event-stream");

    try
    {
        await foreach (var message in broadcaster.SubscribeAsync(ct))
        {
            await ctx.Response.WriteAsync($"data: {message}\n\n", ct);
            await ctx.Response.Body.FlushAsync(ct);
        }
    }
    catch (OperationCanceledException)
    {
        // Client disconnected.
    }
});

app.MapPost("/api/notifications/{userId}", async (AppDbContext db, NotificationBroadcaster broadcaster, int userId, Notification input) =>
{
    var notification = new Notification
    {
        UserId = userId,
        Message = input.Message,
        IsRead = false,
        CreatedAt = DateTime.UtcNow
    };

    db.Notifications.Add(notification);
    await db.SaveChangesAsync();

    var payload = JsonSerializer.Serialize(notification);
    await broadcaster.BroadcastAsync(payload);

    return Results.Created($"/api/notifications/{userId}/{notification.Id}", notification);
});

app.Run();
