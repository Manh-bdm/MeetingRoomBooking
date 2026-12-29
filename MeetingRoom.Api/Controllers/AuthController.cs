using System.Security.Claims;
using MeetingRoom.Api.Data;
using MeetingRoom.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoom.Api.Controllers;

public record LoginRequest(string Username, string Password);

[ApiController]
[Route("api")]
public class AuthController(AppDbContext db) : ControllerBase
{
    [HttpPost("auth/login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == req.Username);
        if (user is null || new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, req.Password)
            == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Sai tài khoản hoặc mật khẩu" });

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return Ok();
    }

    [HttpPost("auth/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Ok();
    }

    [Authorize]
    [HttpGet("auth/me")]
    public IActionResult Me() => Ok(new
    {
        name = User.Identity!.Name,
        role = User.FindFirstValue(ClaimTypes.Role)
    });

    // Chỉ Admin: dùng để kiểm tra phân quyền
    [Authorize(Roles = "Admin")]
    [HttpGet("users")]
    public async Task<IActionResult> Users() =>
        Ok(await db.Users.Select(u => new { u.Id, u.Username, u.FullName, Role = u.Role.ToString() }).ToListAsync());
}
