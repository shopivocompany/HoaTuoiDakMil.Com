using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.DTOs;
using HoaTuoi.Web.Middlewares;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace HoaTuoi.Web.Controllers
{
    public record LoginRequest([Required(ErrorMessage = "Nhập tên đăng nhập")] string Username, [Required(ErrorMessage = "Nhập mật khẩu")] string Password);
    public record ChangePasswordRequest([Required] string OldPassword, [Required, MinLength(8, ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự")] string NewPassword);
    public record ProfileRequest([Required, MaxLength(100)] string FullName, [MaxLength(150)] string? Email, [MaxLength(20)] string? Phone);

    // =====================================================================
    // ĐĂNG NHẬP QUẢN TRỊ
    // =====================================================================
    [ApiController, Route("api/admin/auth")]
    public class AdminAuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _cfg;
        private readonly SettingsService _settings;
        public AdminAuthController(AppDbContext db, IConfiguration cfg, SettingsService settings) { _db = db; _cfg = cfg; _settings = settings; }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest req)
        {
            string key = "ADMIN_LOGIN_" + req.Username.Trim().ToLowerInvariant();
            int locked = LoginThrottle.MinutesLocked(key);
            if (locked > 0) return StatusCode(429, ApiResponse<object>.Fail($"Sai mật khẩu quá nhiều lần. Thử lại sau {locked} phút.", ErrorCodes.AccountLocked));

            var admin = await _db.Admins.FirstOrDefaultAsync(a => a.Username == req.Username.Trim() && !a.IsDeleted);
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            string ua = Request.Headers.UserAgent.ToString();
            if (ua.Length > 300) ua = ua[..300];

            if (admin == null || !SecurityHelper.VerifyPassword(req.Password, admin.PasswordHash))
            {
                _db.Login_Histories.Add(new Login_History { AdminId = admin?.AdminId, Username = req.Username.Trim(), IsSuccess = false, IpAddress = ip, UserAgent = ua });
                await _db.SaveChangesAsync();
                bool lockedNow = LoginThrottle.Fail(key, _settings.GetInt(SettingKeys.LoginFailsLock, 5), _settings.GetInt(SettingKeys.LoginLockMinutes, 15));
                return Unauthorized(ApiResponse<object>.Fail(lockedNow ? "Sai quá nhiều lần, tài khoản bị tạm khóa." : "Tên đăng nhập hoặc mật khẩu không đúng."));
            }
            if (!admin.IsActive) return StatusCode(403, ApiResponse<object>.Fail("Tài khoản đã bị khóa."));

            LoginThrottle.Reset(key);
            await _db.Database.ExecuteSqlRawAsync("UPDATE Admins SET LastLoginAt = {0} WHERE AdminId = {1}", DateTime.UtcNow, admin.AdminId);
            _db.Login_Histories.Add(new Login_History { AdminId = admin.AdminId, Username = admin.Username, IsSuccess = true, IpAddress = ip, UserAgent = ua });
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đăng nhập thành công!", new { token = Token(admin), profile = await ProfileAsync(admin) }));
        }

        [HttpGet("me"), Authorize(Policy = "Admin")]
        public async Task<IActionResult> Me()
        {
            var admin = await _db.Admins.FindAsync(User.GetAdminId());
            return admin == null ? Unauthorized() : Ok(ApiResponse<object>.Ok("OK", await ProfileAsync(admin)));
        }

        [HttpPost("change-password"), Authorize(Policy = "Admin")]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest req)
        {
            var admin = await _db.Admins.FindAsync(User.GetAdminId());
            if (admin == null) return Unauthorized();
            if (!SecurityHelper.VerifyPassword(req.OldPassword, admin.PasswordHash))
                throw new BusinessException(400, "Mật khẩu hiện tại không đúng.") { Field = "oldPassword" };
            if (req.NewPassword == req.OldPassword) throw new BusinessException(400, "Mật khẩu mới phải khác mật khẩu cũ.") { Field = "newPassword" };
            admin.PasswordHash = SecurityHelper.HashPassword(req.NewPassword);
            admin.MustChangePassword = false;
            admin.TokenVersion++;   // đăng xuất mọi thiết bị khác
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã đổi mật khẩu.", new { token = Token(admin) }));
        }

        [HttpPut("profile"), Authorize(Policy = "Admin")]
        public async Task<IActionResult> UpdateProfile(ProfileRequest req)
        {
            var admin = await _db.Admins.FindAsync(User.GetAdminId());
            if (admin == null) return Unauthorized();
            admin.FullName = req.FullName.Trim(); admin.Email = req.Email?.Trim(); admin.Phone = req.Phone?.Trim();
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", await ProfileAsync(admin)));
        }

        private async Task<object> ProfileAsync(Admin a) => new
        {
            a.AdminId, a.Username, a.FullName, a.Email, a.Phone, a.RoleId, a.MustChangePassword,
            isSuperAdmin = a.RoleId == AppConstants.SuperAdminRoleId,
            roleName = await _db.Roles.Where(r => r.RoleId == a.RoleId).Select(r => r.RoleName).FirstOrDefaultAsync(),
            permissions = await PermissionQueries.ListAsync(_db, a.RoleId),
            siteName = _settings.Get(SettingKeys.SiteName)
        };

        private string Token(Admin a)
        {
            var jwt = _cfg.GetSection("Jwt");
            var claims = new[]
            {
                new Claim("AdminId", a.AdminId.ToString()),
                new Claim(ClaimTypes.Name, a.Username),
                new Claim("RoleId", a.RoleId.ToString()),
                new Claim("TokenVersion", a.TokenVersion.ToString())
            };
            var desc = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(Math.Max(1, _settings.GetInt(SettingKeys.AdminSessionHours, 12))),
                Issuer = jwt["Issuer"], Audience = jwt["Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Secret"]!)), SecurityAlgorithms.HmacSha256Signature)
            };
            var h = new JwtSecurityTokenHandler();
            return h.WriteToken(h.CreateToken(desc));
        }
    }

    // =====================================================================
    // TÀI KHOẢN QUẢN TRỊ + VAI TRÒ (chỉ Superadmin)
    // =====================================================================
    public record AdminSaveRequest([Required, MaxLength(50), RegularExpression("^[a-zA-Z0-9._]{3,50}$", ErrorMessage = "Tên đăng nhập 3-50 ký tự: chữ, số, dấu chấm, gạch dưới")] string Username,
        [Required, MaxLength(100)] string FullName, [MaxLength(150)] string? Email, [MaxLength(20)] string? Phone, int RoleId, bool IsActive, string? Password);
    public record RoleSaveRequest([Required, MaxLength(100)] string RoleName, [MaxLength(300)] string? Description, List<string> PermissionIds);

    [ApiController, Route("api/admin/admins"), Authorize(Policy = "Admin"), SadOnly]
    public class AdminsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public AdminsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var roles = await _db.Roles.ToDictionaryAsync(r => r.RoleId, r => r.RoleName);
            var list = await _db.Admins.Where(a => !a.IsDeleted).OrderBy(a => a.RoleId).ThenBy(a => a.Username).ToListAsync();
            return Ok(ApiResponse<object>.Ok("OK", list.Select(a => new
            {
                a.AdminId, a.Username, a.FullName, a.Email, a.Phone, a.RoleId, a.IsActive, a.LastLoginAt, a.CreatedAt,
                roleName = roles.GetValueOrDefault(a.RoleId), isSuperAdmin = a.RoleId == AppConstants.SuperAdminRoleId
            })));
        }

        [HttpPost]
        public async Task<IActionResult> Create(AdminSaveRequest req)
        {
            await ValidateRole(req.RoleId);
            if (string.IsNullOrEmpty(req.Password) || req.Password.Length < 8) throw new BusinessException(400, "Mật khẩu tối thiểu 8 ký tự.") { Field = "password" };
            if (await _db.Admins.AnyAsync(a => a.Username == req.Username)) throw new BusinessException(409, "Tên đăng nhập đã có.") { Field = "username" };
            var a = new Admin
            {
                Username = req.Username.Trim(), FullName = req.FullName.Trim(), Email = req.Email?.Trim(), Phone = req.Phone?.Trim(),
                RoleId = req.RoleId, IsActive = req.IsActive, PasswordHash = SecurityHelper.HashPassword(req.Password), MustChangePassword = true
            };
            _db.Admins.Add(a);
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã tạo tài khoản. Người dùng phải đổi mật khẩu khi đăng nhập lần đầu.", new { a.AdminId }));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, AdminSaveRequest req)
        {
            var a = await _db.Admins.FirstOrDefaultAsync(x => x.AdminId == id && !x.IsDeleted);
            if (a == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            if (a.RoleId == AppConstants.SuperAdminRoleId)
            {
                // Superadmin: chỉ sửa họ tên / liên hệ / mật khẩu, không đổi vai trò, không khóa
                a.FullName = req.FullName.Trim(); a.Email = req.Email?.Trim(); a.Phone = req.Phone?.Trim();
            }
            else
            {
                await ValidateRole(req.RoleId);
                if (a.Username != req.Username.Trim() && await _db.Admins.AnyAsync(x => x.Username == req.Username.Trim()))
                    throw new BusinessException(409, "Tên đăng nhập đã có.") { Field = "username" };
                bool roleOrLock = a.RoleId != req.RoleId || a.IsActive != req.IsActive;
                a.Username = req.Username.Trim(); a.FullName = req.FullName.Trim(); a.Email = req.Email?.Trim(); a.Phone = req.Phone?.Trim();
                a.RoleId = req.RoleId; a.IsActive = req.IsActive;
                if (roleOrLock) a.TokenVersion++;
            }
            if (!string.IsNullOrEmpty(req.Password))
            {
                if (req.Password.Length < 8) throw new BusinessException(400, "Mật khẩu tối thiểu 8 ký tự.") { Field = "password" };
                a.PasswordHash = SecurityHelper.HashPassword(req.Password);
                a.MustChangePassword = a.AdminId != User.GetAdminId();
                a.TokenVersion++;
            }
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", null));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var a = await _db.Admins.FirstOrDefaultAsync(x => x.AdminId == id && !x.IsDeleted);
            if (a == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            if (a.RoleId == AppConstants.SuperAdminRoleId) return BadRequest(ApiResponse<object>.Fail("Không xóa được Superadmin."));
            a.IsDeleted = true; a.IsActive = false; a.TokenVersion++;
            a.Username = $"{a.Username}#xoa{a.AdminId}";   // nhả tên đăng nhập để dùng lại
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã xóa tài khoản.", null));
        }

        private async Task ValidateRole(int roleId)
        {
            if (roleId == AppConstants.SuperAdminRoleId) throw new BusinessException(400, "Chỉ có 1 Superadmin. Hãy chọn vai trò khác.") { Field = "roleId" };
            if (!await _db.Roles.AnyAsync(r => r.RoleId == roleId && !r.IsDeleted)) throw new BusinessException(400, "Vai trò không tồn tại.") { Field = "roleId" };
        }
    }

    [ApiController, Route("api/admin/roles"), Authorize(Policy = "Admin"), SadOnly]
    public class RolesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public RolesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var perms = await _db.Permissions.OrderBy(p => p.SortOrder).ToListAsync();
            var rp = await _db.Role_Permissions.ToListAsync();
            var roles = await _db.Roles.Where(r => !r.IsDeleted && r.RoleId != AppConstants.SuperAdminRoleId).OrderBy(r => r.SortOrder).ToListAsync();
            var counts = await _db.Admins.Where(a => !a.IsDeleted).GroupBy(a => a.RoleId).Select(g => new { g.Key, n = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.n);
            return Ok(ApiResponse<object>.Ok("OK", new
            {
                permissions = perms.Select(p => new { p.PermissionId, p.PermissionName, p.Module }),
                roles = roles.Select(r => new
                {
                    r.RoleId, r.RoleName, r.Description, adminCount = counts.GetValueOrDefault(r.RoleId),
                    permissionIds = rp.Where(x => x.RoleId == r.RoleId).Select(x => x.PermissionId)
                })
            }));
        }

        [HttpPost]
        public async Task<IActionResult> Create(RoleSaveRequest req)
        {
            var r = new Role { RoleName = req.RoleName.Trim(), Description = req.Description?.Trim(), SortOrder = await _db.Roles.CountAsync() };
            _db.Roles.Add(r);
            await _db.SaveChangesAsync();
            await SetPerms(r.RoleId, req.PermissionIds);
            return Ok(ApiResponse<object>.Ok("Đã tạo vai trò.", new { r.RoleId }));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, RoleSaveRequest req)
        {
            var r = await _db.Roles.FirstOrDefaultAsync(x => x.RoleId == id && !x.IsDeleted && x.RoleId != AppConstants.SuperAdminRoleId);
            if (r == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            r.RoleName = req.RoleName.Trim(); r.Description = req.Description?.Trim();
            await SetPerms(id, req.PermissionIds);
            return Ok(ApiResponse<object>.Ok("Đã lưu. Quyền mới có hiệu lực ngay.", null));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var r = await _db.Roles.FirstOrDefaultAsync(x => x.RoleId == id && !x.IsDeleted && x.RoleId != AppConstants.SuperAdminRoleId);
            if (r == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            if (await _db.Admins.AnyAsync(a => a.RoleId == id && !a.IsDeleted))
                return BadRequest(ApiResponse<object>.Fail("Còn tài khoản đang dùng vai trò này. Chuyển họ sang vai trò khác trước."));
            r.IsDeleted = true;
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã xóa vai trò.", null));
        }

        private async Task SetPerms(int roleId, List<string>? ids)
        {
            var valid = await _db.Permissions.Select(p => p.PermissionId).ToListAsync();
            var want = (ids ?? new()).Where(valid.Contains).Distinct().ToList();
            var cur = await _db.Role_Permissions.Where(x => x.RoleId == roleId).ToListAsync();
            _db.Role_Permissions.RemoveRange(cur.Where(c => !want.Contains(c.PermissionId)));
            foreach (var p in want.Where(p => cur.All(c => c.PermissionId != p)))
                _db.Role_Permissions.Add(new Role_Permission { RoleId = roleId, PermissionId = p });
            await _db.SaveChangesAsync();
        }
    }

    // =====================================================================
    // NHẬT KÝ
    // =====================================================================
    [ApiController, Route("api/admin/logs"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.LogView)]
    public class LogsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public LogsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(int page = 1, int pageSize = 50, string? table = null, int? adminId = null, string? q = null)
        {
            pageSize = Math.Clamp(pageSize, 10, 200);
            var query = _db.Admin_Logs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrEmpty(table)) query = query.Where(l => l.TableName == table);
            if (adminId != null) query = query.Where(l => l.AdminId == adminId);
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(l => l.RecordId == q || l.NewValues!.Contains(q) || l.OldValues!.Contains(q));
            int total = await query.CountAsync();
            var names = await _db.Admins.ToDictionaryAsync(a => a.AdminId, a => a.FullName + " (" + a.Username + ")");
            var rows = await query.OrderByDescending(l => l.LogId).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return Ok(ApiResponse<object>.Ok("OK", new
            {
                total, page, pageSize,
                items = rows.Select(l => new { l.LogId, l.ActionType, l.TableName, l.RecordId, l.OldValues, l.NewValues, l.IpAddress, l.CreatedAt, l.AdminId, adminName = l.AdminId == null ? "Hệ thống" : names.GetValueOrDefault(l.AdminId.Value) })
            }));
        }

        [HttpGet("logins")]
        public async Task<IActionResult> Logins(int page = 1, int pageSize = 50)
        {
            pageSize = Math.Clamp(pageSize, 10, 200);
            var q = _db.Login_Histories.AsNoTracking();
            return Ok(ApiResponse<object>.Ok("OK", new
            {
                total = await q.CountAsync(), page, pageSize,
                items = await q.OrderByDescending(l => l.LoginId).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync()
            }));
        }
    }

    // =====================================================================
    // CẤU HÌNH WEBSITE
    // =====================================================================
    [ApiController, Route("api/admin/settings"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.SettingEdit)]
    public class SettingsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly SettingsService _settings;
        public SettingsController(AppDbContext db, SettingsService settings) { _db = db; _settings = settings; }

        [HttpGet]
        public IActionResult Get()
        {
            bool sad = User.IsSad();
            var values = _settings.AllValues();
            return Ok(ApiResponse<object>.Ok("OK", new
            {
                groups = SettingCatalog.Groups,
                items = SettingCatalog.All.Select(s => new
                {
                    s.Key, s.Group, s.Label, s.Type, s.Hint, s.SadOnly, s.Default,
                    value = values.GetValueOrDefault(s.Key, s.Default),
                    canEdit = sad || !s.SadOnly
                })
            }));
        }

        [HttpPut]
        public async Task<IActionResult> Save(Dictionary<string, string?> values)
        {
            await _settings.SaveAsync(_db, values, User.IsSad());
            return Ok(ApiResponse<object>.Ok("Đã lưu cấu hình. Trang web cập nhật ngay.", null));
        }
    }
}
