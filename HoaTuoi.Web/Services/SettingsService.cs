using System.Collections.Concurrent;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Utils;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Services
{
    /// <summary>
    /// Đọc cấu hình website (bảng System_Configs) có bộ nhớ đệm: trang công khai đọc rất nhiều lần mỗi request
    /// nên giữ trong RAM, lưu ở Admin là xóa bộ đệm ngay.
    /// </summary>
    public class SettingsService
    {
        private readonly IServiceScopeFactory _scopes;
        private volatile Dictionary<string, string>? _cache;
        private readonly object _lock = new();

        public SettingsService(IServiceScopeFactory scopes) => _scopes = scopes;

        private Dictionary<string, string> Load()
        {
            var c = _cache;
            if (c != null) return c;
            lock (_lock)
            {
                if (_cache != null) return _cache;
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var d = SettingCatalog.All.ToDictionary(s => s.Key, s => s.Default);
                foreach (var row in db.System_Configs.AsNoTracking().ToList()) d[row.ConfigKey] = row.ConfigValue;
                _cache = d;
                return d;
            }
        }

        public void Invalidate() => _cache = null;

        public string Get(string key) => Load().TryGetValue(key, out var v) ? v : "";
        public bool GetBool(string key) => string.Equals(Get(key), "true", StringComparison.OrdinalIgnoreCase);
        public int GetInt(string key, int fallback = 0) => int.TryParse(Get(key), out int n) ? n : fallback;
        public IReadOnlyDictionary<string, string> AllValues() => Load();

        /// <summary>
        /// Thay các mã {{TEN_WEB}}, {{TEN_SHOP}}... trong nội dung bằng giá trị cấu hình hiện tại.
        /// Nhờ vậy đổi tên web / tên miền ở Admin là mọi trang tự đổi, không phải sửa từng bài.
        /// </summary>
        public string Tokens(string? html)
        {
            if (string.IsNullOrEmpty(html) || !html.Contains("{{")) return html ?? "";
            var hotline = Get(SettingKeys.Hotline);
            return html
                .Replace("{{TEN_WEB}}", Get(SettingKeys.SiteName))
                .Replace("{{TEN_SHOP}}", Get(SettingKeys.ShopName))
                .Replace("{{TEN_MIEN}}", Get(SettingKeys.Domain))
                .Replace("{{HOTLINE}}", hotline)
                .Replace("{{HOTLINE_SO}}", PhoneText.Digits(hotline))
                .Replace("{{DIA_CHI}}", Get(SettingKeys.Address))
                .Replace("{{EMAIL}}", Get(SettingKeys.Email))
                .Replace("{{NAM}}", DateTime.Now.Year.ToString());
        }

        /// <summary>Lưu nhiều cấu hình (Admin). Trả về các khóa không được phép sửa.</summary>
        public async Task SaveAsync(AppDbContext db, Dictionary<string, string?> values, bool isSad)
        {
            var existing = await db.System_Configs.ToDictionaryAsync(c => c.ConfigKey);
            foreach (var (key, raw) in values)
            {
                var def = SettingCatalog.Find(key);
                if (def == null) continue;
                if (def.SadOnly && !isSad) throw new BusinessException(403, $"Chỉ Superadmin được sửa \"{def.Label}\".");
                string value = (raw ?? "").Trim();
                if (def.Type == "html") value = HtmlText.Clean(value) ?? "";
                if (def.Type == "number" && !int.TryParse(value, out _)) throw new BusinessException(400, $"\"{def.Label}\" phải là số.") { Field = key };
                if (def.Type == "bool") value = value.Equals("true", StringComparison.OrdinalIgnoreCase) ? "true" : "false";
                if (existing.TryGetValue(key, out var row))
                {
                    if (row.ConfigValue != value) { row.ConfigValue = value; row.UpdatedAt = DateTime.UtcNow; }
                }
                else db.System_Configs.Add(new System_Config { ConfigKey = key, ConfigValue = value });
            }
            await db.SaveChangesAsync();
            Invalidate();
        }
    }

    /// <summary>Bộ đếm sai mật khẩu trong RAM (bóc từ CorePlatform, bỏ Captcha cho gọn).</summary>
    public static class LoginThrottle
    {
        private sealed class Rec { public int Fails; public DateTime? LockedUntil; }
        private static readonly ConcurrentDictionary<string, Rec> _map = new();

        public static int MinutesLocked(string key)
        {
            if (!_map.TryGetValue(key, out var r) || r.LockedUntil == null) return 0;
            if (r.LockedUntil > DateTime.UtcNow) return (int)Math.Ceiling((r.LockedUntil.Value - DateTime.UtcNow).TotalMinutes);
            _map.TryRemove(key, out _);
            return 0;
        }

        public static bool Fail(string key, int maxFails, int lockMinutes)
        {
            var r = _map.GetOrAdd(key, _ => new Rec());
            lock (r)
            {
                r.Fails++;
                if (r.Fails >= maxFails) { r.LockedUntil = DateTime.UtcNow.AddMinutes(lockMinutes); return true; }
                return false;
            }
        }

        public static void Reset(string key) => _map.TryRemove(key, out _);
    }
}
