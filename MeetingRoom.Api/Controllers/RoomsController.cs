using MeetingRoom.Api.Data;
using MeetingRoom.Api.Models;
using MeetingRoom.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoom.Api.Controllers;

public record RoomRequest(string Name, int Capacity, string Location, bool IsActive = true);

[ApiController]
[Authorize]
[Route("api/rooms")]
public class RoomsController(AppDbContext db) : ControllerBase
{
    // Tìm phòng: mọi tham số đều không bắt buộc
    [HttpGet]
    public async Task<IActionResult> Search(int? capacity, string? location, DateTime? start, DateTime? end)
    {
        if (start.HasValue != end.HasValue)
            return BadRequest(new { message = "Cần nhập cả giờ bắt đầu và giờ kết thúc." });
        if (end <= start)
            return BadRequest(new { message = "Giờ kết thúc phải sau giờ bắt đầu." });

        var rooms = db.Rooms.AsNoTracking();

        // Nhân viên chỉ thấy phòng đang hoạt động; Admin thấy tất cả
        if (!User.IsInRole("Admin"))
            rooms = rooms.Where(r => r.IsActive);
        if (capacity.HasValue)
            rooms = rooms.Where(r => r.Capacity >= capacity);
        if (!string.IsNullOrWhiteSpace(location))
            rooms = rooms.Where(r => EF.Functions.Like(r.Location, $"%{location.Trim()}%"));

        // Tìm phòng trống: bỏ phòng ngừng hoạt động và phòng đã có lịch trùng
        if (start.HasValue && end.HasValue)
        {
            var busy = db.Bookings.Overlapping(start.Value, end.Value).Select(b => b.RoomId);
            rooms = rooms.Where(r => r.IsActive && !busy.Contains(r.Id));
        }

        return Ok(await rooms.OrderBy(r => r.Name).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public Task<IActionResult> Create(RoomRequest req) => Save(new Room(), req);

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RoomRequest req)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound(new { message = "Không tìm thấy phòng." });
        return await Save(room, req);
    }

    // Không xóa hẳn để giữ lịch sử đặt phòng, chỉ ngừng hoạt động
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound(new { message = "Không tìm thấy phòng." });
        room.IsActive = false;
        await db.SaveChangesAsync();
        return Ok(room);
    }

    // Dùng chung cho thêm mới và sửa
    private async Task<IActionResult> Save(Room room, RoomRequest req)
    {
        var name = req.Name.Trim();
        var location = req.Location.Trim();
        if (name == "" || location == "")
            return BadRequest(new { message = "Vui lòng nhập tên phòng và vị trí." });
        if (req.Capacity <= 0)
            return BadRequest(new { message = "Sức chứa phải lớn hơn 0." });
        if (await db.Rooms.AnyAsync(r => r.Name == name && r.Id != room.Id))
            return Conflict(new { message = "Tên phòng đã tồn tại." });

        room.Name = name;
        room.Capacity = req.Capacity;
        room.Location = location;
        room.IsActive = req.IsActive;
        if (room.Id == 0) db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return Ok(room);
    }
}
