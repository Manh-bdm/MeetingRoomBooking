using System.Data;
using System.Data.Common;
using MeetingRoom.Api.Data;
using MeetingRoom.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoom.Api.Controllers;

public record BookingRequest(int RoomId, string Title, DateTime StartTime, DateTime EndTime);

[ApiController]
[Route("api/bookings")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public BookingsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Active)
            .OrderBy(b => b.StartTime)
            .Select(b => new
            {
                b.Id,
                b.RoomId,
                b.Title,
                b.StartTime,
                b.EndTime,
                Status = b.Status.ToString()
            })
            .ToListAsync());

    [HttpGet("/api/rooms")]
    public async Task<IActionResult> GetRooms() =>
        Ok(await _db.Rooms.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new { r.Id, r.Name, r.IsActive })
            .ToListAsync());

    [HttpPost]
    public Task<IActionResult> Create(BookingRequest req) => Save(null, req);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, BookingRequest req) => Save(id, req);

    [HttpPost("/api/bookings/reset")]
    public async Task<IActionResult> Reset()
    {
        await _db.Bookings.ExecuteDeleteAsync();
        return Ok(new { message = "Đã xóa toàn bộ lịch đặt." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking == null) return NotFound(new { message = "Không tìm thấy lịch." });

        _db.Bookings.Remove(booking);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Đã xóa lịch." });
    }

    // Dùng chung cho đặt mới (id = null) và sửa lịch
    private async Task<IActionResult> Save(int? id, BookingRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { message = "Vui lòng nhập tiêu đề." });
        if (req.EndTime <= req.StartTime)
            return BadRequest(new { message = "Giờ kết thúc phải sau giờ bắt đầu." });

        try
        {
            // Kiểm tra và lưu trong cùng một transaction.
            // Serializable: hai người đặt cùng lúc không thể cùng lọt qua bước kiểm tra.
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            Booking? booking;
            if (id == null)
            {
                var userId = await _db.Users.Select(u => u.Id).FirstAsync();
                booking = new Booking
                {
                    UserId = userId,
                    Status = BookingStatus.Active
                };
                _db.Bookings.Add(booking);
            }
            else
            {
                booking = await _db.Bookings.FindAsync(id.Value);
                if (booking == null) return NotFound(new { message = "Không tìm thấy lịch." });
                if (booking.Status == BookingStatus.Cancelled)
                    return BadRequest(new { message = "Lịch đã hủy, không sửa được." });
            }

            if (!await _db.Rooms.AnyAsync(r => r.Id == req.RoomId && r.IsActive))
                return BadRequest(new { message = "Phòng không tồn tại hoặc đã ngừng hoạt động." });

            // Dùng < và > (không có dấu =) nên 9–10h và 10–11h không bị coi là trùng
            var overlap = await _db.Bookings
                .AsNoTracking()
                .Where(b =>
                    b.RoomId == req.RoomId &&
                    b.Status == BookingStatus.Active &&
                    b.Id != (id ?? 0) &&
                    b.StartTime < req.EndTime &&
                    b.EndTime > req.StartTime)
                .Select(b => new { b.Title, b.StartTime, b.EndTime })
                .FirstOrDefaultAsync();
            if (overlap != null)
                return Conflict(new
                {
                    message = $"Phòng đã có lịch '{overlap.Title}' từ {overlap.StartTime:dd/MM/yyyy HH:mm} đến {overlap.EndTime:dd/MM/yyyy HH:mm}."
                });

            booking.RoomId = req.RoomId;
            booking.Title = req.Title.Trim();
            booking.StartTime = req.StartTime;
            booking.EndTime = req.EndTime;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return Ok(new { message = id == null ? "Đặt lịch thành công." : "Cập nhật lịch thành công.", booking.Id });
        }
        catch (Exception ex) when (ex is DbException || ex is DbUpdateException || ex.InnerException is DbException)
        {
            // Thường gặp khi hai transaction tranh nhau (deadlock)
            Console.Error.WriteLine(ex);
            return Conflict(new { message = "Không lưu được lịch, vui lòng thử lại." });
        }
    }
}
