using System.Text.Json;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HoaTuoi.Web.Pages
{
    /// <summary>Thông tin SEO của 1 trang: tiêu đề, mô tả, link chuẩn, ảnh chia sẻ, dữ liệu cấu trúc, đường dẫn breadcrumb.</summary>
    public class SeoInfo
    {
        public string Title { get; set; } = "";
        public bool TitleIsFull { get; set; }
        public string Description { get; set; } = "";
        public string? Canonical { get; set; }
        public string? Image { get; set; }
        public string OgType { get; set; } = "website";
        public bool NoIndex { get; set; }
        public string? MenuKey { get; set; }
        public List<(string Name, string? Url)> Breadcrumbs { get; } = new();
        public List<object> JsonLd { get; } = new();
        public string? PrevUrl { get; set; }
        public string? NextUrl { get; set; }
    }

    public abstract class SitePageModel : PageModel
    {
        protected readonly AppDbContext Db;
        public SiteService Site { get; }
        public SeoInfo Seo { get; } = new();

        protected SitePageModel(AppDbContext db, SiteService site) { Db = db; Site = site; }

        protected SettingsService S => Site.S;

        public override void OnPageHandlerExecuted(PageHandlerExecutedContext context)
        {
            ViewData["Seo"] = Seo;
            base.OnPageHandlerExecuted(context);
        }

        protected void Crumb(string name, string? url = null) => Seo.Breadcrumbs.Add((name, url));

        /// <summary>Link chuẩn: đường dẫn hiện tại (bỏ tham số không cần), trên tên miền chính.</summary>
        protected void Canonical(string path) => Seo.Canonical = Site.Absolute(Request, path);

        public static string Json(object o) => JsonSerializer.Serialize(o, new JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        }).Replace("</", "<\\/");

        protected string Desc(string? preferred, string? fallbackHtml, int max = 160)
        {
            if (!string.IsNullOrWhiteSpace(preferred)) return preferred.Trim();
            string d = HtmlText.Plain(S.Tokens(fallbackHtml), max);
            return d != "" ? d : S.Get(SettingKeys.MetaDescription);
        }
    }
}
