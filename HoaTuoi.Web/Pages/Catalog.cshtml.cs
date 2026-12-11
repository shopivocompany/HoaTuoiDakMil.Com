using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    /// <summary>
    /// Danh sách sản phẩm: /san-pham (lọc ?kieu-dang=&mau-sac=&gia=&sap-xep=)
    /// và trang danh mục /kieu-dang/{slug}, /mau-sac/{slug}.
    /// </summary>
    public class CatalogModel : SitePageModel
    {
        public CatalogModel(AppDbContext db, SiteService site) : base(db, site) { }

        public Category? Category { get; private set; }
        public List<Category> Styles { get; private set; } = new();
        public List<Category> Colors { get; private set; } = new();
        public List<Product> Products { get; private set; } = new();
        public PagerInfo Pager { get; private set; } = PagerInfo.Create(1, 0, 1, "/");
        public string Heading { get; private set; } = "";
        public string? StyleSlug { get; private set; }
        public string? ColorSlug { get; private set; }
        public string Sort { get; private set; } = "";
        public string BasePath { get; private set; } = "/san-pham";

        public async Task<IActionResult> OnGetAsync(string? zone, string? slug, [FromQuery(Name = "page")] int page = 1,
            [FromQuery(Name = "kieu-dang")] string? kieuDang = null, [FromQuery(Name = "mau-sac")] string? mauSac = null, [FromQuery(Name = "sap-xep")] string? sapXep = null)
        {
            var cats = await Site.CategoriesAsync();
            Styles = cats.Where(c => c.Type == CategoryTypes.Style).ToList();
            Colors = cats.Where(c => c.Type == CategoryTypes.Color).ToList();
            page = Math.Max(1, page);

            if (zone != null)
            {
                string type = zone == "kieu-dang" ? CategoryTypes.Style : CategoryTypes.Color;
                Category = cats.FirstOrDefault(c => c.Type == type && c.Slug == slug);
                if (Category == null) return NotFound();
                if (type == CategoryTypes.Style) kieuDang = slug; else mauSac = slug;
                BasePath = Urls.Category(Category);
            }

            var style = Styles.FirstOrDefault(c => c.Slug == kieuDang);
            var color = Colors.FirstOrDefault(c => c.Slug == mauSac);
            StyleSlug = style?.Slug; ColorSlug = color?.Slug;
            Sort = sapXep is "gia-tang" or "gia-giam" or "xem-nhieu" ? sapXep : "";

            var q = Db.Products.AsNoTracking().Where(p => p.IsActive);
            if (style != null) q = q.Where(p => p.StyleId == style.CategoryId);
            if (color != null) q = q.Where(p => p.ColorId == color.CategoryId);
            q = Sort switch
            {
                "gia-tang" => q.OrderBy(p => p.Price == null).ThenBy(p => p.Price),
                "gia-giam" => q.OrderBy(p => p.Price == null).ThenByDescending(p => p.Price),
                "xem-nhieu" => q.OrderByDescending(p => p.ViewCount),
                _ => q.OrderByDescending(p => p.IsFeatured).ThenBy(p => p.SortOrder).ThenByDescending(p => p.ProductId)
            };
            int size = Math.Clamp(S.GetInt(SettingKeys.ProductsPerPage, 24), 8, 96);
            int total = await q.CountAsync();
            Products = await q.Skip((page - 1) * size).Take(size).ToListAsync();
            if (page > 1 && Products.Count == 0) return NotFound();

            // Tham số lọc giữ lại khi chuyển trang (trang danh mục thì không cần lọc chính nó)
            var extra = new List<string>();
            if (Category?.Type != CategoryTypes.Style && style != null) extra.Add("kieu-dang=" + style.Slug);
            if (Category?.Type != CategoryTypes.Color && color != null) extra.Add("mau-sac=" + color.Slug);
            if (Sort != "") extra.Add("sap-xep=" + Sort);
            Pager = PagerInfo.Create(page, total, size, BasePath, extra.Count > 0 ? string.Join("&", extra) : null);

            // ---- SEO ----
            if (Category != null)
            {
                Heading = Category.Type == CategoryTypes.Color ? $"Hoa {Category.Name.ToLowerInvariant()}" : Category.Name;
                if (color != null && Category.Type == CategoryTypes.Style) Heading += " " + color.Name.ToLowerInvariant();
                if (style != null && Category.Type == CategoryTypes.Color) Heading = style.Name + " " + Category.Name.ToLowerInvariant();
                Seo.Title = !string.IsNullOrEmpty(Category.SeoTitle) && extra.Count == 0 ? Category.SeoTitle : $"{Heading} đẹp, giao tận nơi";
                Seo.Description = Desc(Category.SeoDescription, Category.Description) is var d && d != S.Get(SettingKeys.MetaDescription)
                    ? d : $"{Heading} tại {S.Get(SettingKeys.ShopName)}: {total} mẫu đẹp, cắm theo yêu cầu, giao hoa tận nơi. Gọi / Zalo {S.Get(SettingKeys.Hotline)}.";
                Seo.MenuKey = Category.Type == CategoryTypes.Color ? "mau-sac" : "kieu-dang";
                Crumb(Category.Type == CategoryTypes.Color ? "Màu sắc" : "Kiểu dáng", Category.Type == CategoryTypes.Color ? "/mau-sac" : "/kieu-dang");
                Crumb(Category.Name);
                Seo.Image = Category.ImagePath;
            }
            else
            {
                Heading = style != null || color != null ? string.Join(" ", new[] { style?.Name ?? "Hoa", color?.Name.ToLowerInvariant() }.Where(x => x != null)) : "Tất cả mẫu hoa";
                Seo.Title = Heading;
                Seo.Description = $"{Heading} tại {S.Get(SettingKeys.ShopName)}: bó hoa, giỏ hoa, lẵng hoa, kệ khai trương, vòng hoa. Giao hoa tận nơi, tư vấn qua Zalo.";
                Seo.MenuKey = "san-pham";
                Crumb("Mẫu hoa", style != null || color != null ? "/san-pham" : null);
                if (style != null || color != null) Crumb(Heading);
                // Trang lọc nhiều tham số: không lập chỉ mục (tránh trùng nội dung), link chuẩn về trang danh mục
                if (style != null && color == null) { Seo.Canonical = Site.Absolute(Request, Urls.Category(style)); }
                else if (color != null && style == null) { Seo.Canonical = Site.Absolute(Request, Urls.Category(color)); }
                else if (style != null && color != null) Seo.NoIndex = true;
            }
            if (Sort != "") Seo.NoIndex = true;
            if (Seo.Canonical == null) Seo.Canonical = Site.Absolute(Request, Pager.Url(page));
            if (page > 1) Seo.Title += $" - Trang {page}";
            if (page > 1) Seo.PrevUrl = Site.Absolute(Request, Pager.Url(page - 1));
            if (page < Pager.TotalPages) Seo.NextUrl = Site.Absolute(Request, Pager.Url(page + 1));

            Seo.JsonLd.Add(new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org", ["@type"] = "ItemList",
                ["itemListElement"] = Products.Select((p, i) => new Dictionary<string, object>
                    { ["@type"] = "ListItem", ["position"] = (page - 1) * size + i + 1, ["url"] = Site.Absolute(Request, Urls.Product(p)), ["name"] = p.Name }).ToList()
            });
            return Page();
        }

        /// <summary>Link bộ lọc: giữ các lựa chọn khác, đổi 1 lựa chọn.</summary>
        public string FilterUrl(string? style, string? color, string? sort)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(style)) parts.Add("kieu-dang=" + style);
            if (!string.IsNullOrEmpty(color)) parts.Add("mau-sac=" + color);
            if (!string.IsNullOrEmpty(sort)) parts.Add("sap-xep=" + sort);
            // 1 lựa chọn duy nhất -> dùng link danh mục đẹp
            if (parts.Count == 1 && style != null && sort == null) return "/kieu-dang/" + style;
            if (parts.Count == 1 && color != null && sort == null) return "/mau-sac/" + color;
            return "/san-pham" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
        }
    }
}
