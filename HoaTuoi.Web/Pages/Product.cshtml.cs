using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    public class ProductModel : SitePageModel
    {
        public ProductModel(AppDbContext db, SiteService site) : base(db, site) { }

        public Product Item { get; private set; } = null!;
        public Category? Style { get; private set; }
        public Category? Color { get; private set; }
        public List<Product> Related { get; private set; } = new();
        public string OrderText { get; private set; } = "";
        public string AbsoluteUrl { get; private set; } = "";

        public async Task<IActionResult> OnGetAsync(string slugid)
        {
            // Đường dẫn dạng {slug}-{mã}: lấy mã ở cuối
            int dash = slugid.LastIndexOf('-');
            string idPart = dash >= 0 ? slugid[(dash + 1)..] : slugid;
            if (!int.TryParse(idPart, out int id)) return NotFound();
            var p = await Db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == id && x.IsActive);
            if (p == null) return NotFound();
            // Sai phần chữ (đổi tên sản phẩm, gõ tay) -> 301 về link đúng
            string canonicalPath = Urls.Product(p);
            if (!string.Equals(Request.Path.Value, canonicalPath, StringComparison.Ordinal)) return RedirectPermanent(canonicalPath);

            Item = p;
            await Db.Database.ExecuteSqlRawAsync("UPDATE Products SET ViewCount = ViewCount + 1 WHERE ProductId = {0}", id);
            var cats = await Site.CategoriesAsync();
            Style = cats.FirstOrDefault(c => c.CategoryId == p.StyleId);
            Color = cats.FirstOrDefault(c => c.CategoryId == p.ColorId);
            Related = await Db.Products.AsNoTracking()
                .Where(x => x.IsActive && x.ProductId != id && (x.StyleId == p.StyleId || x.ColorId == p.ColorId))
                .OrderByDescending(x => x.StyleId == p.StyleId && x.ColorId == p.ColorId).ThenByDescending(x => x.StyleId == p.StyleId).ThenByDescending(x => x.ProductId)
                .Take(8).ToListAsync();

            AbsoluteUrl = Site.Absolute(Request, canonicalPath);
            OrderText = $"Chào shop, tôi muốn đặt mẫu MS {p.ProductId} - {p.Name}. {AbsoluteUrl}";

            Seo.Title = !string.IsNullOrWhiteSpace(p.SeoTitle) ? p.SeoTitle : $"{p.Name} - MS {p.ProductId}";
            Seo.Description = Desc(p.SeoDescription, p.Description) is var d && d != S.Get(SettingKeys.MetaDescription) ? d
                : $"{p.Name} (mã {p.ProductId}) tại {S.Get(SettingKeys.ShopName)}. {(p.Price != null && S.GetBool(SettingKeys.ShowPrice) ? "Giá " + Money.Vnd(p.Price) + ". " : "")}Giao hoa tận nơi, đặt qua Zalo / điện thoại {S.Get(SettingKeys.Hotline)}.";
            Seo.Image = p.ImagePath;
            Seo.OgType = "product";
            Seo.MenuKey = "kieu-dang";
            Seo.Canonical = AbsoluteUrl;
            if (Style != null) Crumb(Style.Name, Urls.Category(Style)); else Crumb("Mẫu hoa", "/san-pham");
            Crumb($"MS {p.ProductId}");

            var ld = new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org", ["@type"] = "Product", ["name"] = p.Name, ["sku"] = "MS" + p.ProductId,
                ["image"] = p.ImagePath == null ? null : new[] { Site.Absolute(Request, p.ImagePath) },
                ["description"] = Seo.Description, ["category"] = Style?.Name,
                ["color"] = Color?.Name, ["brand"] = new Dictionary<string, object> { ["@type"] = "Brand", ["name"] = S.Get(SettingKeys.ShopName) }
            };
            if (p.Price != null && S.GetBool(SettingKeys.ShowPrice))
                ld["offers"] = new Dictionary<string, object>
                {
                    ["@type"] = "Offer", ["price"] = p.Price.Value, ["priceCurrency"] = "VND", ["availability"] = "https://schema.org/InStock", ["url"] = AbsoluteUrl,
                    ["seller"] = new Dictionary<string, object> { ["@id"] = Site.BaseUrl(Request) + "/#shop" }
                };
            Seo.JsonLd.Add(ld);
            return Page();
        }
    }
}
