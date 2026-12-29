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
        AddUser("admin", "Quản trị viên", UserRole.Admin, "Admin@123");
        AddUser("nhanvien", "Nhân viên mẫu", UserRole.Employee, "Nhanvien@123");
        if (!Rooms.Any())
            Rooms.AddRange(
                new Room { Name = "P101", Capacity = 8, Location = "Tầng 1" },
                new Room { Name = "P201", Capacity = 20, Location = "Tầng 2" });
        SaveChanges();
    }

    private void AddUser(string username, string fullName, UserRole role, string password)
    {
        if (Users.Any(u => u.Username == username)) return;
        var user = new User { Username = username, FullName = fullName, Role = role };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        Users.Add(user);
    }
}
