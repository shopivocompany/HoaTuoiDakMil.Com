using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;

namespace HoaTuoi.Web.Utils
{
    public static class AppConstants
    {
        /// <summary>Superadmin: tài khoản duy nhất có RoleId = 1, toàn quyền, không sửa / khóa / xóa được.</summary>
        public const int SuperAdminRoleId = 1;
        /// <summary>Thư mục ảnh (giữ đúng tên "upload" như web cũ để link ảnh cũ trên Google vẫn sống).</summary>
        public const string UploadFolder = "upload";
    }

    public static class ClaimsExtensions
    {
        public static int? GetAdminId(this ClaimsPrincipal user) =>
            int.TryParse(user.FindFirst("AdminId")?.Value, out int id) ? id : null;

        public static bool IsSad(this ClaimsPrincipal user) =>
            user.FindFirst("RoleId")?.Value == AppConstants.SuperAdminRoleId.ToString();
    }

    /// <summary>Tạo đường dẫn thân thiện từ tiếng Việt: "Bó hoa Sinh nhật" -> "bo-hoa-sinh-nhat".</summary>
    public static class Slug
    {
        public static string From(string? text, int maxLength = 200)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string s = text.Trim().ToLowerInvariant().Replace('đ', 'd');
            s = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : '-');
            }
            s = Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
            if (s.Length > maxLength) s = s[..maxLength].Trim('-');
            return s;
        }

        /// <summary>Bỏ dấu để tìm kiếm không dấu.</summary>
        public static string Unsign(string? text) => From(text, 1000).Replace('-', ' ');
    }

    public static class HtmlText
    {
        private static readonly Regex Tags = new("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Spaces = new(@"\s{2,}", RegexOptions.Compiled);

        /// <summary>Bỏ thẻ HTML, rút gọn làm mô tả (meta description, đoạn tóm tắt).</summary>
        public static string Plain(string? html, int max = 0)
        {
            if (string.IsNullOrEmpty(html)) return "";
            string s = System.Net.WebUtility.HtmlDecode(Tags.Replace(html, " "));
            s = Spaces.Replace(s.Replace(' ', ' '), " ").Trim();
            if (max > 0 && s.Length > max)
            {
                int cut = s.LastIndexOf(' ', max);
                s = s[..(cut > max / 2 ? cut : max)].TrimEnd(',', '.', ' ') + "…";
            }
            return s;
        }

        // Nội dung do quản trị nhập: bỏ <script>, <iframe> lạ, thuộc tính on*, javascript: (chặn chèn mã độc).
        // Cho phép iframe của Google Maps / YouTube / Facebook để nhúng bản đồ, video.
        private static readonly Regex Script = new(@"<script\b[^>]*>[\s\S]*?</script\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex OnAttr = new(@"\s+on[a-z]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex JsUrl = new(@"(href|src)\s*=\s*([""'])\s*javascript:[^""']*\2", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Iframe = new(@"<iframe\b[^>]*src\s*=\s*[""']([^""']*)[""'][^>]*>[\s\S]*?</iframe\s*>|<iframe\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly string[] AllowedFrameHosts = { "www.google.com/maps", "google.com/maps", "maps.google.com", "www.youtube.com/embed", "www.youtube-nocookie.com/embed", "www.facebook.com/plugins" };

        public static string? Clean(string? html)
        {
            if (string.IsNullOrEmpty(html)) return html;
            string s = Script.Replace(html, "");
            s = OnAttr.Replace(s, "");
            s = JsUrl.Replace(s, "$1=\"#\"");
            s = Iframe.Replace(s, m =>
            {
                string src = m.Groups[1].Value.Replace("https://", "").Replace("http://", "").Replace("//", "");
                return AllowedFrameHosts.Any(h => src.StartsWith(h, StringComparison.OrdinalIgnoreCase)) ? m.Value : "";
            });
            return s;
        }
    }

    public static class Money
    {
        private static readonly CultureInfo Vi = new("vi-VN");
        public static string Vnd(decimal? v) => v == null ? "" : v.Value.ToString("#,##0", Vi) + " ₫";
    }

    public static class PhoneText
    {
        /// <summary>Chỉ giữ chữ số (dùng cho tel:, zalo.me).</summary>
        public static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());
    }
}
