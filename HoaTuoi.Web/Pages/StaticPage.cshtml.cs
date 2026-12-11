using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    /// <summary>Trang tĩnh /{slug}: giới thiệu, liên hệ, chính sách... (quản trị tự thêm được).</summary>
    public class StaticPageModel : SitePageModel
    {
        public StaticPageModel(AppDbContext db, SiteService site) : base(db, site) { }
        public Page Item { get; private set; } = null!;
        public List<Support_Contact> Contacts { get; private set; } = new();
        public bool IsContact => Item.Slug == "lien-he";

        public async Task<IActionResult> OnGetAsync(string slug)
        {
            if (slug == "trang-chu") return RedirectPermanent("/");
            var p = await Db.Pages.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug && x.IsActive);
            if (p == null) return NotFound();
            Item = p;
            if (IsContact) Contacts = await Site.ContactsAsync();
            string title = S.Tokens(p.Title);
            Seo.Title = !string.IsNullOrWhiteSpace(p.SeoTitle) ? S.Tokens(p.SeoTitle) : title;
            Seo.Description = Desc(p.SeoDescription, p.Content);
            Seo.MenuKey = p.Slug;
            Crumb(title);
            Canonical("/" + p.Slug);
            return Page();
        }
    }
}
