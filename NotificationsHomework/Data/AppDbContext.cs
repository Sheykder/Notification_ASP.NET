using Microsoft.EntityFrameworkCore;
using NotificationsHomework.Models;

namespace NotificationsHomework.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Notification> Notifications => Set<Notification>();
}
