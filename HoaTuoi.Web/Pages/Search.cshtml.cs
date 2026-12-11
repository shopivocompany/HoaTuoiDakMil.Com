using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    public class SearchModel : SitePageModel
    {
        public SearchModel(AppDbContext db, SiteService site) : base(db, site) { }
        public string Q { get; private set; } = "";
        public List<Product> Products { get; private set; } = new();
        public List<Post> Posts { get; private set; } = new();

        public async Task<IActionResult> OnGetAsync(string? q)
        {
            Q = (q ?? "").Trim();
            if (Q.Length > 100) Q = Q[..100];
            Seo.Title = Q == "" ? "Tìm kiếm" : $"Tìm \"{Q}\"";
            Seo.NoIndex = true;   // trang kết quả tìm kiếm không cho Google lập chỉ mục
            Canonical("/tim-kiem");
            if (Q == "") return Page();

            // Gõ mã sản phẩm (vd "125", "MS125") -> mở thẳng sản phẩm
            string digits = Q.Replace("ms", "", StringComparison.OrdinalIgnoreCase).Trim();
            if (int.TryParse(digits, out int code))
            {
                var hit = await Db.Products.AsNoTracking().Where(p => p.ProductId == code && p.IsActive).Select(p => new { p.ProductId, p.Slug }).FirstOrDefaultAsync();
                if (hit != null) return Redirect(Urls.Product(hit.ProductId, hit.Slug));
            }

            // Tìm có dấu (theo tên) hoặc không dấu (theo đường dẫn đã bỏ dấu), mọi từ đều phải có
            var words = Slug.From(Q).Split('-', StringSplitOptions.RemoveEmptyEntries).Take(6).ToList();
            var pq = Db.Products.AsNoTracking().Where(p => p.IsActive);
            var poq = Db.Posts.AsNoTracking().Where(p => p.IsActive);
            if (words.Count > 0)
            {
                foreach (var w in words) { pq = pq.Where(p => p.Slug.Contains(w)); poq = poq.Where(p => p.Slug.Contains(w)); }
            }
            Products = await pq.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.ViewCount).Take(48).ToListAsync();
            Posts = await poq.OrderBy(p => p.SortOrder).Take(12).ToListAsync();
            if (Products.Count == 0 && words.Count > 1)
            {
                // Không có kết quả đủ từ -> thử từng từ
                string w0 = words.OrderByDescending(w => w.Length).First();
                var any = Db.Products.AsNoTracking().Where(p => p.IsActive && p.Slug.Contains(w0));
                Products = await any.OrderByDescending(p => p.ViewCount).Take(24).ToListAsync();
            }
            return Page();
        }
    }
}
