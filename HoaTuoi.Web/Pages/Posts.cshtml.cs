using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    /// <summary>/y-nghia, /bai-viet (danh sách) và /y-nghia/{slug}, /bai-viet/{slug} (chi tiết).</summary>
    public class PostsModel : SitePageModel
    {
        public PostsModel(AppDbContext db, SiteService site) : base(db, site) { }

        public string Zone { get; private set; } = "";
        public string ListTitle { get; private set; } = "";
        public List<Post> Items { get; private set; } = new();
        public Post? Item { get; private set; }
        public List<Post> Others { get; private set; } = new();
        public List<Product> Suggest { get; private set; } = new();

        public async Task<IActionResult> OnGetAsync(string zone, string? slug)
        {
            Zone = zone;
            string type = zone == "y-nghia" ? PostTypes.Meaning : PostTypes.Article;
            ListTitle = type == PostTypes.Meaning ? "Ý nghĩa các loài hoa" : "Bài viết";
            Seo.MenuKey = zone;

            if (slug == null)
            {
                Items = await Db.Posts.AsNoTracking().Where(p => p.IsActive && p.Type == type).OrderBy(p => p.SortOrder).ThenByDescending(p => p.PostId).ToListAsync();
                Seo.Title = ListTitle;
                Seo.Description = type == PostTypes.Meaning
                    ? "Ý nghĩa các loài hoa: hoa hồng, hoa ly, hoa cúc, hoa lan, hướng dương... giúp bạn chọn hoa tặng đúng dịp, đúng người."
                    : "Truyền thuyết, sự tích và câu chuyện thú vị về các loài hoa.";
                Crumb(ListTitle);
                Canonical("/" + zone);
                return Page();
            }

            Item = await Db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Type == type && p.Slug == slug && p.IsActive);
            if (Item == null) return NotFound();
            await Db.Database.ExecuteSqlRawAsync("UPDATE Posts SET ViewCount = ViewCount + 1 WHERE PostId = {0}", Item.PostId);
            Others = await Db.Posts.AsNoTracking().Where(p => p.IsActive && p.Type == type && p.PostId != Item.PostId).OrderBy(p => p.SortOrder).Take(6).ToListAsync();
            // Gợi ý mẫu hoa nổi bật / mới để bài viết dẫn về sản phẩm
            Suggest = await Db.Products.AsNoTracking().Where(p => p.IsActive).OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.ViewCount).Take(4).ToListAsync();

            Seo.Title = !string.IsNullOrWhiteSpace(Item.SeoTitle) ? Item.SeoTitle : Item.Title;
            Seo.Description = Desc(Item.SeoDescription, string.IsNullOrWhiteSpace(Item.Summary) ? Item.Content : Item.Summary);
            Seo.Image = Item.ImagePath;
            Seo.OgType = "article";
            Crumb(ListTitle, "/" + zone);
            Crumb(Item.Title);
            Canonical(Urls.Post(Item));
            Seo.JsonLd.Add(new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org", ["@type"] = "Article", ["headline"] = Item.Title, ["description"] = Seo.Description,
                ["image"] = Item.ImagePath == null ? null : Site.Absolute(Request, Item.ImagePath),
                ["datePublished"] = Item.CreatedAt.ToString("yyyy-MM-dd"), ["dateModified"] = Item.UpdatedAt.ToString("yyyy-MM-dd"),
                ["author"] = new Dictionary<string, object> { ["@type"] = "Organization", ["name"] = S.Get(SettingKeys.ShopName) },
                ["publisher"] = new Dictionary<string, object> { ["@id"] = Site.BaseUrl(Request) + "/#shop" },
                ["mainEntityOfPage"] = Site.Absolute(Request, Urls.Post(Item))
            });
            return Page();
        }
    }
}
