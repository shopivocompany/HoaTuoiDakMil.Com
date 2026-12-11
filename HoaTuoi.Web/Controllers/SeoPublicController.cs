using System.Text;
using System.Xml;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Controllers
{
    /// <summary>robots.txt và sitemap.xml tự sinh theo dữ liệu (không phải tạo tay như web cũ).</summary>
    [ApiExplorerSettings(IgnoreApi = true)]
    public class SeoPublicController : Controller
    {
        private readonly AppDbContext _db;
        private readonly SiteService _site;
        public SeoPublicController(AppDbContext db, SiteService site) { _db = db; _site = site; }

        [HttpGet("/robots.txt")]
        public IActionResult Robots()
        {
            var sb = new StringBuilder("User-agent: *\n");
            if (!_site.IsOfficialHost(Request))
                sb.Append("Disallow: /\n");   // tên miền tạm: chặn toàn bộ
            else
                sb.Append("Disallow: /admin/\nDisallow: /api/\nDisallow: /tim-kiem\nDisallow: /cai-dat\n\nSitemap: ").Append(_site.Absolute(Request, "/sitemap.xml")).Append('\n');
            return Content(sb.ToString(), "text/plain", Encoding.UTF8);
        }

        [HttpGet("/sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> Sitemap()
        {
            var urls = new List<(string Loc, DateTime? Mod, string Pri, string? Img)>
            {
                ("/", DateTime.UtcNow, "1.0", null), ("/san-pham", null, "0.9", null), ("/kieu-dang", null, "0.8", null),
                ("/mau-sac", null, "0.7", null), ("/y-nghia", null, "0.7", null), ("/bai-viet", null, "0.6", null)
            };
            foreach (var c in await _site.CategoriesAsync()) urls.Add((Urls.Category(c), c.UpdatedAt, c.Type == CategoryTypes.Style ? "0.8" : "0.7", c.ImagePath));
            foreach (var p in await _db.Pages.AsNoTracking().Where(p => p.IsActive && p.Slug != "trang-chu").ToListAsync()) urls.Add(("/" + p.Slug, p.UpdatedAt, "0.6", null));
            foreach (var p in await _db.Products.AsNoTracking().Where(p => p.IsActive).Select(p => new { p.ProductId, p.Slug, p.UpdatedAt, p.ImagePath }).ToListAsync())
                urls.Add((Urls.Product(p.ProductId, p.Slug), p.UpdatedAt, "0.7", p.ImagePath));
            foreach (var p in await _db.Posts.AsNoTracking().Where(p => p.IsActive).ToListAsync()) urls.Add((Urls.Post(p), p.UpdatedAt, "0.6", p.ImagePath));

            var ms = new MemoryStream();
            using (var w = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, Async = true }))
            {
                w.WriteStartDocument();
                w.WriteStartElement("urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");
                w.WriteAttributeString("xmlns", "image", null, "http://www.google.com/schemas/sitemap-image/1.1");
                foreach (var u in urls)
                {
                    w.WriteStartElement("url");
                    w.WriteElementString("loc", _site.Absolute(Request, u.Loc));
                    if (u.Mod != null) w.WriteElementString("lastmod", u.Mod.Value.ToString("yyyy-MM-dd"));
                    w.WriteElementString("priority", u.Pri);
                    if (!string.IsNullOrEmpty(u.Img))
                    {
                        w.WriteStartElement("image", "image", "http://www.google.com/schemas/sitemap-image/1.1");
                        w.WriteElementString("image", "loc", "http://www.google.com/schemas/sitemap-image/1.1", _site.Absolute(Request, u.Img));
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                w.WriteEndDocument();
            }
            return File(ms.ToArray(), "application/xml; charset=utf-8");
        }
    }
}
