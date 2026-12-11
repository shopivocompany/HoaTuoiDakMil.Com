using System.Security.Cryptography;
using System.Text.Json;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Utils;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Services
{
    /// <summary>
    /// Trang cài đặt lần đầu (/cai-dat): nhập thông tin CSDL tạo trên Plesk -> web tự ghi appsettings.Local.json
    /// (kèm khóa bí mật ngẫu nhiên), khởi động lại, tự tạo bảng và nạp dữ liệu web cũ.
    /// Sau khi cài xong, trang này tự khóa.
    /// </summary>
    public static class SetupService
    {
        public static string? StartupError { get; set; }

        public static bool IsConfigured(IConfiguration cfg) =>
            !string.IsNullOrWhiteSpace(cfg.GetConnectionString("DefaultConnection")) && (cfg["Jwt:Secret"]?.Length ?? 0) >= 32;

        public static string BuildConnectionString(string server, string database, string user, string password) =>
            new SqlConnectionStringBuilder
            {
                DataSource = server.Trim(), InitialCatalog = database.Trim(), UserID = user.Trim(), Password = password,
                TrustServerCertificate = true, MultipleActiveResultSets = false, ConnectTimeout = 15
            }.ConnectionString;

        public static async Task<string?> TestAsync(string cs)
        {
            try
            {
                await using var cn = new SqlConnection(cs);
                await cn.OpenAsync();
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        public static async Task WriteLocalSettingsAsync(string contentRoot, string connectionString, string superAdminPassword)
        {
            var obj = new
            {
                ConnectionStrings = new { DefaultConnection = connectionString },
                Jwt = new { Secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)) },
                Setup = new { SuperAdminPassword = superAdminPassword }
            };
            await File.WriteAllTextAsync(Path.Combine(contentRoot, "appsettings.Local.json"),
                JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    /// <summary>Dữ liệu dùng chung cho trang công khai: menu, danh mục, người hỗ trợ, link chuẩn.</summary>
    public class SiteService
    {
        private readonly AppDbContext _db;
        public SettingsService S { get; }
        public SiteService(AppDbContext db, SettingsService s) { _db = db; S = s; }

        private List<Category>? _cats;
        public async Task<List<Category>> CategoriesAsync() =>
            _cats ??= await _db.Categories.AsNoTracking().Where(c => c.IsActive && c.Type != CategoryTypes.Occasion).OrderBy(c => c.SortOrder).ToListAsync();

        private List<Page>? _pages;
        public async Task<List<Page>> PagesAsync() =>
            _pages ??= await _db.Pages.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.SortOrder).Select(p => new Page { PageId = p.PageId, Slug = p.Slug, Title = p.Title, ShowInMenu = p.ShowInMenu, ShowInFooter = p.ShowInFooter, SortOrder = p.SortOrder }).ToListAsync();

        private List<Support_Contact>? _contacts;
        public async Task<List<Support_Contact>> ContactsAsync() =>
            _contacts ??= await _db.Support_Contacts.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync();

        public string SiteName => S.Get(SettingKeys.SiteName);

        /// <summary>Địa chỉ gốc chuẩn (https://hoatuoidakmil.com) - trống thì dùng tên miền đang truy cập.</summary>
        public string BaseUrl(HttpRequest req)
        {
            string u = S.Get(SettingKeys.SiteUrl).Trim().TrimEnd('/');
            return u != "" && IsOfficialHost(req) ? u : $"{req.Scheme}://{req.Host}";
        }

        public string Absolute(HttpRequest req, string? path)
        {
            if (string.IsNullOrEmpty(path)) return BaseUrl(req);
            if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
            return BaseUrl(req) + (path.StartsWith('/') ? path : "/" + path);
        }

        /// <summary>
        /// Đang chạy trên tên miền chính thức? Không phải (tên miền tạm khi chạy thử) -> chặn Google lập chỉ mục,
        /// tránh Google coi là trang trùng lặp với web thật.
        /// </summary>
        public bool IsOfficialHost(HttpRequest req)
        {
            string u = S.Get(SettingKeys.SiteUrl).Trim();
            if (u == "" || !Uri.TryCreate(u, UriKind.Absolute, out var uri)) return true;
            string host = req.Host.Host.ToLowerInvariant();
            string official = uri.Host.ToLowerInvariant();
            return host == official || host == "www." + official || "www." + host == official;
        }

        /// <summary>Chuyển www <-> không www theo SITE_URL, và http -> https khi bật FORCE_HTTPS. "" = không chuyển.</summary>
        public static string CanonicalRedirect(HttpContext ctx, SettingsService s)
        {
            var req = ctx.Request;
            if (req.Path.StartsWithSegments("/api") || req.Path.StartsWithSegments("/cai-dat") || req.Path.StartsWithSegments("/health")) return "";
            string u = s.Get(SettingKeys.SiteUrl).Trim();
            string host = req.Host.Host.ToLowerInvariant();
            string scheme = req.Scheme;
            bool change = false;
            if (Uri.TryCreate(u, UriKind.Absolute, out var uri))
            {
                string official = uri.Host.ToLowerInvariant();
                if (host != official && (host == "www." + official || "www." + host == official)) { host = official; change = true; }
            }
            if (s.GetBool(SettingKeys.ForceHttps) && !req.IsHttps && host != "localhost" && host != "127.0.0.1") { scheme = "https"; change = true; }
            if (!change) return "";
            string port = req.Host.Port is int p && p != 80 && p != 443 ? ":" + p : "";
            return $"{scheme}://{host}{port}{req.PathBase}{req.Path}{req.QueryString}";
        }

        public string Price(Product p)
        {
            if (!S.GetBool(SettingKeys.ShowPrice) || p.Price == null) return S.Get(SettingKeys.PriceEmptyText);
            return Money.Vnd(p.Price);
        }

        public string ZaloDefault => PhoneText.Digits(S.Get(SettingKeys.ZaloPhone));
        public string HotlineDigits => PhoneText.Digits(S.Get(SettingKeys.Hotline));
        public string MessengerUrl(string? text = null)
        {
            string u = S.Get(SettingKeys.MessengerUsername).Trim();
            if (u == "") return "";
            return "https://m.me/" + Uri.EscapeDataString(u) + (string.IsNullOrEmpty(text) ? "" : "?text=" + Uri.EscapeDataString(text));
        }

        public static string ImageOr(string? path, string fallback = "/img/no-image.svg") => string.IsNullOrEmpty(path) ? fallback : path;
    }
}
