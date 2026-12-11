using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    public class CategoryListModel : SitePageModel
    {
        public CategoryListModel(AppDbContext db, SiteService site) : base(db, site) { }
        public List<Category> Items { get; private set; } = new();
        public Dictionary<int, int> Counts { get; private set; } = new();

        public async Task OnGetAsync(string zone)
        {
            bool style = zone == "kieu-dang";
            string type = style ? CategoryTypes.Style : CategoryTypes.Color;
            Items = (await Site.CategoriesAsync()).Where(c => c.Type == type).ToList();
            var ids = Items.Select(c => c.CategoryId).ToList();
            Counts = style
                ? await Db.Products.Where(p => p.IsActive && p.StyleId != null && ids.Contains(p.StyleId.Value)).GroupBy(p => p.StyleId!.Value).ToDictionaryAsync(g => g.Key, g => g.Count())
                : await Db.Products.Where(p => p.IsActive && p.ColorId != null && ids.Contains(p.ColorId.Value)).GroupBy(p => p.ColorId!.Value).ToDictionaryAsync(g => g.Key, g => g.Count());
            Seo.Title = style ? "Kiểu dáng hoa" : "Màu sắc hoa";
            Seo.Description = style
                ? $"Các kiểu hoa tại {S.Get(Utils.SettingKeys.ShopName)}: " + string.Join(", ", Items.Select(i => i.Name.ToLowerInvariant())) + ". Giao hoa tận nơi."
                : $"Chọn hoa theo màu sắc: " + string.Join(", ", Items.Select(i => i.Name.ToLowerInvariant())) + $". {S.Get(Utils.SettingKeys.ShopName)} giao hoa tận nơi.";
            Seo.MenuKey = zone;
            Crumb(Seo.Title);
            Canonical("/" + zone);
        }
    }
}
