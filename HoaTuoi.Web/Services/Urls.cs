using System.Text.RegularExpressions;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Utils;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Services
{
    /// <summary>
    /// Quy tắc đường dẫn (SEO URL) của web mới. Đặt ở 1 chỗ để trang, sitemap, Admin dùng chung.
    ///   /                         trang chủ
    ///   /san-pham                 tất cả mẫu hoa (lọc ?kieu-dang=&mau-sac=&page=)
    ///   /kieu-dang  /kieu-dang/{slug}
    ///   /mau-sac    /mau-sac/{slug}
    ///   /hoa/{slug}-{id}          chi tiết sản phẩm (id = mã sản phẩm MS, giữ như web cũ)
    ///   /y-nghia    /y-nghia/{slug}
    ///   /bai-viet   /bai-viet/{slug}
    ///   /{slug}                   trang tĩnh (gioi-thieu, lien-he...)
    /// </summary>
    public static class Urls
    {
        public static string Product(Product p) => $"/hoa/{p.Slug}-{p.ProductId}";
        public static string Product(int id, string slug) => $"/hoa/{slug}-{id}";
        public static string Category(Category c) => c.Type == CategoryTypes.Color ? $"/mau-sac/{c.Slug}" : $"/kieu-dang/{c.Slug}";
        public static string Post(Post p) => p.Type == PostTypes.Meaning ? $"/y-nghia/{p.Slug}" : $"/bai-viet/{p.Slug}";
        public static string PostList(string type) => type == PostTypes.Meaning ? "/y-nghia" : "/bai-viet";
        public static string Page(Page p) => p.Slug == "trang-chu" ? "/" : $"/{p.Slug}";
    }

    /// <summary>
    /// Chuyển hướng 301:
    /// 1. Link .aspx của web cũ (Google đã lập chỉ mục) -> link mới tương ứng, theo ID cũ.
    /// 2. Bảng Url_Redirects (quản trị tự thêm, hoặc tự sinh khi đổi đường dẫn bài / sản phẩm).
    /// Ảnh /upload/... giữ nguyên đường dẫn nên không cần chuyển.
    /// </summary>
    public class RedirectService
    {
        private static readonly Regex OldIdUrl = new(@"^/(kieu-dang|mau-sac|y-nghia|bai-viet|hoa)/(.*?)(\d+)\.aspx$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex OldPage = new(@"^/kim-oanh/([a-z0-9\-]+)\.aspx$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Normalize(string path)
        {
            path = Uri.UnescapeDataString(path).Trim().ToLowerInvariant();
            if (path.Length > 1) path = path.TrimEnd('/');
            return path.Length > 400 ? path[..400] : path;
        }

        /// <summary>Tìm link mới cho đường dẫn cũ. null = không phải link cũ.</summary>
        public static async Task<string?> ResolveAsync(AppDbContext db, string rawPath, IQueryCollection query)
        {
            string path = Normalize(rawPath);

            // --- Link .aspx của web cũ ---
            if (path is "/kim-oanh" or "/default.aspx" or "/home/default.aspx" or "/index.aspx") return "/";
            if (path is "/kieu-dang/default.aspx") return "/kieu-dang";

            var mp = OldPage.Match(path);
            if (mp.Success) return mp.Groups[1].Value == "trang-chu" ? "/" : "/" + mp.Groups[1].Value;

            var m = OldIdUrl.Match(path);
            if (m.Success && int.TryParse(m.Groups[3].Value, out int oldId))
            {
                string zone = m.Groups[1].Value;
                // Trang danh mục cũ có ?p=2 -> ?page=2
                string pageQ = int.TryParse(query["p"], out int pg) && pg > 1 ? $"?page={pg}" : "";
                switch (zone)
                {
                    case "hoa":
                        var p = await db.Products.AsNoTracking().Where(x => x.ProductId == oldId).Select(x => new { x.ProductId, x.Slug }).FirstOrDefaultAsync();
                        return p == null ? "/san-pham" : Urls.Product(p.ProductId, p.Slug);
                    case "kieu-dang":
                    case "mau-sac":
                        string type = zone == "kieu-dang" ? CategoryTypes.Style : CategoryTypes.Color;
                        var c = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Type == type && x.OldId == oldId);
                        return c == null ? "/" + zone : Urls.Category(c) + pageQ;
                    default:
                        string ptype = zone == "y-nghia" ? PostTypes.Meaning : PostTypes.Article;
                        var post = await db.Posts.AsNoTracking().FirstOrDefaultAsync(x => x.Type == ptype && x.OldId == oldId);
                        return post == null ? "/" + zone : Urls.Post(post);
                }
            }

            // --- Bảng chuyển hướng ---
            var r = await db.Url_Redirects.FirstOrDefaultAsync(x => x.FromPath == path);
            if (r != null)
            {
                r.HitCount++;
                r.LastHitAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return r.ToPath;
            }

            // Link .aspx cũ khác (không còn) -> trang chủ thay vì báo lỗi
            if (path.EndsWith(".aspx")) return "/";
            return null;
        }

        /// <summary>Khi đổi đường dẫn 1 nội dung: tự thêm chuyển hướng link cũ -> link mới (và gỡ vòng lặp).</summary>
        public static async Task AddAutoAsync(AppDbContext db, string oldUrl, string newUrl)
        {
            string from = Normalize(oldUrl), to = Normalize(newUrl);
            if (from == to) return;
            // link mới trùng 1 "from" cũ -> bỏ dòng đó để không chuyển vòng
            var loop = await db.Url_Redirects.Where(x => x.FromPath == to).ToListAsync();
            db.Url_Redirects.RemoveRange(loop);
            // các dòng đang trỏ về link cũ -> trỏ thẳng link mới
            foreach (var x in await db.Url_Redirects.Where(x => x.ToPath == from).ToListAsync()) x.ToPath = to;
            var exist = await db.Url_Redirects.FirstOrDefaultAsync(x => x.FromPath == from);
            if (exist != null) exist.ToPath = to;
            else db.Url_Redirects.Add(new Url_Redirect { FromPath = from, ToPath = to, IsAuto = true });
        }
    }
}
