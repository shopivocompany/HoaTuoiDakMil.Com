using System.Text.Json;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Utils;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Services
{
    /// <summary>
    /// Chạy mỗi lần web khởi động:
    /// 1. CSDL rỗng (vừa tạo trên Plesk) -> tự tạo toàn bộ bảng.
    /// 2. Nạp dữ liệu cố định: quyền, vai trò mẫu, Superadmin, trang hệ thống, cấu hình mặc định.
    /// Không cần chạy script SQL bằng tay.
    /// </summary>
    public class DbInitializer
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DbInitializer> _log;
        private readonly IConfiguration _cfg;

        public DbInitializer(AppDbContext db, IWebHostEnvironment env, ILogger<DbInitializer> log, IConfiguration cfg)
        {
            _db = db; _env = env; _log = log; _cfg = cfg;
        }

        public async Task RunAsync()
        {
            _db.AuditDisabled = true;
            bool created = await _db.Database.EnsureCreatedAsync();
            if (created) _log.LogWarning("Đã tạo mới toàn bộ bảng CSDL.");

            await SeedPermissionsAsync();
            await SeedSuperAdminAsync();
            await SeedPagesAsync();

            _db.AuditDisabled = false;
        }

        private async Task SeedPermissionsAsync()
        {
            var have = await _db.Permissions.Select(p => p.PermissionId).ToListAsync();
            int i = 0;
            foreach (var (id, name, module) in PermissionCatalog.All)
            {
                i++;
                if (!have.Contains(id)) _db.Permissions.Add(new Permission { PermissionId = id, PermissionName = name, Module = module, SortOrder = i });
            }
            if (!await _db.Roles.AnyAsync())
            {
                _db.Roles.Add(new Role { RoleName = "Superadmin", Description = "Toàn quyền (duy nhất 1 tài khoản)", SortOrder = 0 });
                await _db.SaveChangesAsync();   // RoleId = 1
                var editor = new Role { RoleName = "Biên tập nội dung", Description = "Đăng, sửa sản phẩm, bài viết, ảnh trình chiếu", SortOrder = 1 };
                var manager = new Role { RoleName = "Quản lý website", Description = "Mọi việc trừ quản lý tài khoản quản trị", SortOrder = 2 };
                _db.Roles.AddRange(editor, manager);
                await _db.SaveChangesAsync();
                foreach (var p in new[] { PermissionCatalog.ProductManage, PermissionCatalog.CategoryManage, PermissionCatalog.PostManage, PermissionCatalog.SlideManage })
                    _db.Role_Permissions.Add(new Role_Permission { RoleId = editor.RoleId, PermissionId = p });
                foreach (var p in PermissionCatalog.All)
                    _db.Role_Permissions.Add(new Role_Permission { RoleId = manager.RoleId, PermissionId = p.Id });
            }
            await _db.SaveChangesAsync();
        }

        private async Task SeedSuperAdminAsync()
        {
            if (await _db.Admins.AnyAsync(a => a.RoleId == AppConstants.SuperAdminRoleId)) return;
            // Mật khẩu đầu tiên lấy từ cấu hình (appsettings: Setup:SuperAdminPassword), bắt buộc đổi khi đăng nhập lần đầu
            string pass = _cfg["Setup:SuperAdminPassword"] is { Length: >= 8 } p ? p : "Admin@12345";
            _db.Admins.Add(new Admin
            {
                Username = "superadmin",
                PasswordHash = SecurityHelper.HashPassword(pass),
                FullName = "Superadmin",
                RoleId = AppConstants.SuperAdminRoleId,
                MustChangePassword = true
            });
            await _db.SaveChangesAsync();
        }

        private async Task SeedPagesAsync()
        {
            var have = await _db.Pages.Select(p => p.Slug).ToListAsync();
            void Add(string slug, string title, bool menu, bool footer, int sort, string content)
            {
                if (!have.Contains(slug))
                    _db.Pages.Add(new Page { Slug = slug, Title = title, ShowInMenu = menu, ShowInFooter = footer, IsSystem = true, SortOrder = sort, Content = content });
            }
            Add("trang-chu", "{{TEN_WEB}}", false, false, 0, "<p>{{TEN_SHOP}} nhận cung cấp sỉ và lẻ hoa tươi, phụ kiện cắm hoa.</p>");
            Add("gioi-thieu", "Giới thiệu", true, true, 1, "<p>{{TEN_SHOP}} xin gửi lời chào trân trọng nhất đến Quý khách hàng.</p>");
            Add("lien-he", "Liên hệ", true, true, 9, "<p>Mọi thông tin xin liên hệ {{TEN_SHOP}}.</p>");
            await _db.SaveChangesAsync();
        }
    }
}
