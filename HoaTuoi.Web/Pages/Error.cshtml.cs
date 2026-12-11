using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Pages
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ErrorModel : SitePageModel
    {
        public ErrorModel(AppDbContext db, SiteService site) : base(db, site) { }
        public int Code { get; private set; }
        public List<Product> Latest { get; private set; } = new();

        public async Task<IActionResult> OnGetAsync(int code)
        {
            // Truy cập thẳng /loi/404 (không phải do trang khác báo lỗi) -> trả 404 luôn
            var feature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            Code = feature != null ? code : 404;
            Response.StatusCode = Code;
            Seo.Title = Code == 404 ? "Không tìm thấy trang" : "Lỗi";
            Seo.NoIndex = true;
            try { Latest = await Db.Products.AsNoTracking().Where(p => p.IsActive).OrderByDescending(p => p.ProductId).Take(8).ToListAsync(); } catch { }
            return Page();
        }
    }
}
