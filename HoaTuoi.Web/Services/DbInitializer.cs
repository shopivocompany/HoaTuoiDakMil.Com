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
    /// 3. Chưa có sản phẩm nào và có tệp seed/old_data.json -> tự nạp toàn bộ dữ liệu web cũ.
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

            if (!await _db.Products.AnyAsync())
            {
                string file = Path.Combine(_env.ContentRootPath, "seed", "old_data.json");
                if (File.Exists(file))
                {
                    var r = await ImportOldDataAsync(file);
                    _log.LogWarning("Đã nạp dữ liệu web cũ: {Result}", r);
                }
            }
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

        // =====================================================================
        // NẠP DỮ LIỆU WEB CŨ (tệp do tools/OldDataExporter xuất từ bản sao lưu .bak)
        // =====================================================================
        public record OldRow(int ID, string? cTitle, string? cContent, string? cIntro, string? cImage, int? cSort, bool? cStatus, int? cMauSac, int? cKieuDang, string? cZone);
        public record OldPack(List<OldRow> KieuDang, List<OldRow> MauSac, List<OldRow> ChuDe, List<OldRow> SanPham, List<OldRow> YNghia, List<OldRow> BaiViet, List<OldRow> Slide, List<OldRow> Page);

        /// <summary>Thay tên thương hiệu cứng trong nội dung cũ bằng mã để đổi được ở Admin.</summary>
        internal static string? Brandify(string? html)
        {
            if (string.IsNullOrEmpty(html)) return html;
            return html
                .Replace("Shop Hoa Tươi Kim Oanh Dakmil", "{{TEN_SHOP}}")
                .Replace("Shop Hoa Kim Oanh Dakmil", "{{TEN_SHOP}}")
                .Replace("www.hoatuoidakmil.com", "{{TEN_MIEN}}", StringComparison.OrdinalIgnoreCase);
        }

        internal static string? Img(string folder, string? file) =>
            string.IsNullOrWhiteSpace(file) ? null : $"/{AppConstants.UploadFolder}/{folder}/{file.Trim()}";

        public async Task<string> ImportOldDataAsync(string file)
        {
            var pack = JsonSerializer.Deserialize<OldPack>(await File.ReadAllTextAsync(file))
                       ?? throw new InvalidOperationException("Tệp dữ liệu cũ rỗng.");
            bool prevAudit = _db.AuditDisabled;
            _db.AuditDisabled = true;
            await using var tx = await _db.Database.BeginTransactionAsync();

            // --- Kiểu dáng, màu sắc, chủ đề -> Categories (giữ ID cũ ở OldId) ---
            var styleMap = new Dictionary<int, Category>();
            var colorMap = new Dictionary<int, Category>();
            async Task AddCats(List<OldRow> rows, string type, string folder, Dictionary<int, Category>? map, bool forceHidden)
            {
                var used = new HashSet<string>();
                foreach (var r in rows.OrderBy(r => r.cSort ?? r.ID))
                {
                    string name = (r.cTitle ?? "").Trim();
                    // Màu: "Màu Hồng" -> đường dẫn /mau-sac/mau-hong
                    string slug = Unique(Slug.From(name), used);
                    var c = new Category
                    {
                        Type = type, Name = name, Slug = slug,
                        Description = string.IsNullOrWhiteSpace(r.cContent) ? null : Brandify(r.cContent),
                        ImagePath = Img(folder, r.cImage), SortOrder = r.cSort ?? r.ID,
                        IsActive = !forceHidden && r.cStatus == true, OldId = r.ID
                    };
                    _db.Categories.Add(c);
                    if (map != null) map[r.ID] = c;
                }
                await _db.SaveChangesAsync();
            }
            await AddCats(pack.KieuDang, CategoryTypes.Style, "kieu-dang", styleMap, false);
            await AddCats(pack.MauSac, CategoryTypes.Color, "mau-sac", colorMap, false);
            // Chủ đề (tChuDe) web cũ chưa từng hiển thị -> giữ dữ liệu, để ẩn
            await AddCats(pack.ChuDe, CategoryTypes.Occasion, "chu-de", null, true);

            // --- Sản phẩm: GIỮ NGUYÊN ID = mã sản phẩm (MS) ---
            var products = new List<Product>();
            foreach (var r in pack.SanPham.OrderBy(r => r.ID))
            {
                styleMap.TryGetValue(r.cKieuDang ?? 0, out var st);
                colorMap.TryGetValue(r.cMauSac ?? 0, out var co);
                // Tên đầy đủ như web cũ hiển thị: Kiểu dáng + Tên + Màu
                string full = string.Join(" ", new[] { st?.Name, r.cTitle?.Trim(), co?.Name }.Where(x => !string.IsNullOrWhiteSpace(x)));
                products.Add(new Product
                {
                    ProductId = r.ID, Name = full, Slug = Slug.From(full),
                    StyleId = st?.CategoryId, ColorId = co?.CategoryId,
                    Summary = r.cTitle?.Trim(),
                    // Mô tả cũ chỉ là lặp lại tên -> bỏ trống để quản trị viết mô tả mới
                    Description = string.Equals(HtmlText.Plain(r.cContent), full, StringComparison.OrdinalIgnoreCase) ? null : Brandify(r.cContent),
                    ImagePath = Img("hoa", r.cImage), SortOrder = r.cSort ?? r.ID, IsActive = r.cStatus == true
                });
            }
            await InsertWithIdentityAsync("Products", products);

            // --- Ý nghĩa hoa, bài viết -> Posts ---
            async Task AddPosts(List<OldRow> rows, string type, string folder)
            {
                var used = new HashSet<string>();
                foreach (var r in rows.OrderBy(r => r.cSort ?? r.ID))
                {
                    string title = (r.cTitle ?? "").Trim();
                    if (title.Length > 0) title = char.ToUpper(title[0]) + title[1..];
                    _db.Posts.Add(new Post
                    {
                        Type = type, Title = title, Slug = Unique(Slug.From(title), used),
                        Summary = string.IsNullOrWhiteSpace(r.cIntro) ? null : HtmlText.Plain(r.cIntro),
                        Content = Brandify(r.cContent), ImagePath = Img(folder, r.cImage),
                        SortOrder = r.cSort ?? r.ID, IsActive = r.cStatus == true, OldId = r.ID
                    });
                }
                await _db.SaveChangesAsync();
            }
            await AddPosts(pack.YNghia, PostTypes.Meaning, "y-nghia");
            await AddPosts(pack.BaiViet, PostTypes.Article, "bai-viet");

            // --- Slide ---
            foreach (var r in pack.Slide)
                _db.Slides.Add(new Slide { Title = r.cTitle?.Trim() ?? "", ImagePath = Img("slide", r.cImage), SortOrder = r.cSort ?? r.ID, IsActive = r.cStatus == true });

            // --- Trang: thay nội dung trang hệ thống bằng nội dung cũ ---
            foreach (var r in pack.Page)
            {
                var page = await _db.Pages.FirstOrDefaultAsync(p => p.Slug == r.cZone);
                if (page == null) continue;
                page.Content = CleanContact(r.cZone, Brandify(r.cContent));
                if (r.cZone != "trang-chu") page.Title = r.cTitle?.Trim() ?? page.Title;
            }

            // --- Người hỗ trợ mặc định (số trên web cũ) ---
            if (!await _db.Support_Contacts.AnyAsync())
            {
                _db.Support_Contacts.Add(new Support_Contact { Name = "Kim Oanh", Title = "Chủ shop", Phone = "0909963345", ZaloPhone = "0909963345", SortOrder = 1 });
                _db.Support_Contacts.Add(new Support_Contact { Name = "Tư vấn", Title = "Hỗ trợ đặt hoa", Phone = "0909654372", ZaloPhone = "0909654372", SortOrder = 2 });
            }
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _db.AuditDisabled = prevAudit;
            return $"{pack.KieuDang.Count} kiểu dáng, {pack.MauSac.Count} màu, {pack.ChuDe.Count} chủ đề, {products.Count} sản phẩm, {pack.YNghia.Count} ý nghĩa hoa, {pack.BaiViet.Count} bài viết, {pack.Slide.Count} slide, {pack.Page.Count} trang";
        }

        /// <summary>
        /// Trang Liên hệ cũ chứa 6 số tài khoản ngân hàng: theo quyết định của chủ shop thì bỏ.
        /// Cắt từ dòng "Thanh toán qua ngân hàng" trở xuống.
        /// </summary>
        internal static string? CleanContact(string? zone, string? html)
        {
            if (zone != "lien-he" || string.IsNullOrEmpty(html)) return html;
            int i = html.IndexOf("Thanh toán qua ngân hàng", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return html;
            // lùi về đầu thẻ chứa dòng đó
            int tagStart = html.LastIndexOf('<', i);
            return html[..(tagStart > 0 ? tagStart : i)];
        }

        internal static string Unique(string slug, HashSet<string> used)
        {
            if (slug == "") slug = "muc";
            string s = slug; int n = 2;
            while (!used.Add(s)) s = $"{slug}-{n++}";
            return s;
        }

        /// <summary>Thêm dòng giữ nguyên ID (SET IDENTITY_INSERT) - dùng cho sản phẩm để mã MS không đổi.</summary>
#pragma warning disable EF1002 // tên bảng là hằng trong code, không phải dữ liệu người dùng
        private async Task InsertWithIdentityAsync<T>(string table, List<T> rows) where T : class
        {
            await _db.Database.OpenConnectionAsync();
            try
            {
                await _db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT [{table}] ON");
                _db.Set<T>().AddRange(rows);
                await _db.SaveChangesAsync();
                await _db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT [{table}] OFF");
            }
            finally { await _db.Database.CloseConnectionAsync(); }
        }
    }
}
