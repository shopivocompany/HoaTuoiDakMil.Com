using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    public class IndexModel : SitePageModel
    {
        public IndexModel(AppDbContext db, SiteService site) : base(db, site) { }

        public List<Slide> Slides { get; private set; } = new();
        public Page? Home { get; private set; }
        public List<Category> Styles { get; private set; } = new();
        public List<Category> Colors { get; private set; } = new();
        public List<Product> Featured { get; private set; } = new();
        public List<Product> Latest { get; private set; } = new();
        public List<Post> Meanings { get; private set; } = new();

        public async Task OnGetAsync()
        {
            Slides = await Db.Slides.AsNoTracking().Where(s => s.IsActive && s.ImagePath != null).OrderBy(s => s.SortOrder).ToListAsync();
            Home = await Db.Pages.AsNoTracking().FirstOrDefaultAsync(p => p.Slug == "trang-chu");
            var cats = await Site.CategoriesAsync();
            Styles = cats.Where(c => c.Type == CategoryTypes.Style).ToList();
            Colors = cats.Where(c => c.Type == CategoryTypes.Color).ToList();
            int n = Math.Clamp(S.GetInt(SettingKeys.HomeProductCount, 12), 4, 48);
            Featured = await Db.Products.AsNoTracking().Where(p => p.IsActive && p.IsFeatured).OrderBy(p => p.SortOrder).ThenByDescending(p => p.ProductId).Take(n).ToListAsync();
            Latest = await Db.Products.AsNoTracking().Where(p => p.IsActive && !p.IsFeatured).OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.ProductId).Take(n).ToListAsync();
            Meanings = await Db.Posts.AsNoTracking().Where(p => p.IsActive && p.Type == PostTypes.Meaning).OrderBy(p => p.SortOrder).Take(8).ToListAsync();

            Seo.Title = S.Get(SettingKeys.HomeTitle);
            Seo.TitleIsFull = true;
            Seo.Description = S.Get(SettingKeys.MetaDescription);
            Seo.MenuKey = "home";
            Canonical("/");
            string baseUrl = Site.BaseUrl(Request);
            Seo.JsonLd.Add(new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org", ["@type"] = "WebSite", ["name"] = S.Get(SettingKeys.SiteName), ["url"] = baseUrl + "/",
                ["potentialAction"] = new Dictionary<string, object> { ["@type"] = "SearchAction", ["target"] = baseUrl + "/tim-kiem?q={search_term_string}", ["query-input"] = "required name=search_term_string" }
            });
        }
    }
}
