using MeetingRoom.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoom.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();
        b.Entity<Room>().HasIndex(r => r.Name).IsUnique();
        b.Entity<Booking>().HasIndex(x => new { x.RoomId, x.StartTime });
    }

    // Dữ liệu mẫu để test
    public void Seed()
    {
        if (!Users.Any())
        {
            var admin = new User { Username = "admin", FullName = "Quản trị viên", Role = UserRole.Admin };
            admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, "Admin@123");
            Users.Add(admin);
        }
        var defaultRooms = new[]
        {
            new Room { Name = "P101", Capacity = 8, Location = "Tầng 1" },
            new Room { Name = "P201", Capacity = 20, Location = "Tầng 2" },
            new Room { Name = "P301", Capacity = 12, Location = "Tầng 3" },
            new Room { Name = "P302", Capacity = 16, Location = "Tầng 3" },
            new Room { Name = "P303", Capacity = 10, Location = "Tầng 3" }
        };

        foreach (var room in defaultRooms)
        {
            if (!Rooms.Any(r => r.Name == room.Name))
                Rooms.Add(room);
        }

        SaveChanges();
    }
}
