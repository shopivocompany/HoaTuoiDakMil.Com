using System.ComponentModel.DataAnnotations;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.DTOs;
using HoaTuoi.Web.Middlewares;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Controllers
{
    public record ProductSave([Required(ErrorMessage = "Nhập tên sản phẩm"), MaxLength(200)] string Name, [MaxLength(230)] string? Slug,
        int? StyleId, int? ColorId, decimal? Price, decimal? OldPrice, [MaxLength(300)] string? Summary, string? Description, [MaxLength(300)] string? ImagePath,
        int SortOrder, bool IsActive, bool IsFeatured, [MaxLength(200)] string? SeoTitle, [MaxLength(500)] string? SeoDescription);
    public record CategorySave([Required] string Type, [Required(ErrorMessage = "Nhập tên"), MaxLength(150)] string Name, [MaxLength(180)] string? Slug, string? Description,
        [MaxLength(300)] string? ImagePath, int SortOrder, bool IsActive, [MaxLength(200)] string? SeoTitle, [MaxLength(500)] string? SeoDescription);
    public record PostSave([Required] string Type, [Required(ErrorMessage = "Nhập tiêu đề"), MaxLength(200)] string Title, [MaxLength(230)] string? Slug, string? Summary, string? Content,
        [MaxLength(300)] string? ImagePath, int SortOrder, bool IsActive, [MaxLength(200)] string? SeoTitle, [MaxLength(500)] string? SeoDescription);
    public record PageSave([Required(ErrorMessage = "Nhập tiêu đề"), MaxLength(200)] string Title, [MaxLength(100)] string? Slug, string? Content, bool ShowInMenu, bool ShowInFooter,
        int SortOrder, bool IsActive, [MaxLength(200)] string? SeoTitle, [MaxLength(500)] string? SeoDescription);
    public record SlideSave([Required(ErrorMessage = "Nhập tiêu đề"), MaxLength(200)] string Title, [MaxLength(300)] string? ImagePath, [MaxLength(300)] string? LinkUrl, int SortOrder, bool IsActive);
    public record ContactSave([Required(ErrorMessage = "Nhập tên"), MaxLength(100)] string Name, [MaxLength(100)] string? Title, [MaxLength(20)] string? Phone, [MaxLength(20)] string? ZaloPhone,
        bool ShowInFloating, int SortOrder, bool IsActive);
    public record RedirectSave([Required, MaxLength(400)] string FromPath, [Required, MaxLength(400)] string ToPath);
    public record BulkRequest(List<int> Ids, string Action, int? Value);
    public record ReplaceRequest([Required] string Find, string Replace, bool Apply);

    /// <summary>Hàm dùng chung cho các màn nội dung.</summary>
    internal static class ContentRules
    {
        public static string MakeSlug(string? wanted, string fallbackTitle)
        {
            string s = Slug.From(string.IsNullOrWhiteSpace(wanted) ? fallbackTitle : wanted);
            if (s == "") throw new BusinessException(400, "Đường dẫn không hợp lệ.") { Field = "slug" };
            return s;
        }

        // Đường dẫn không được trùng route hệ thống
        public static readonly HashSet<string> Reserved = new() { "admin", "api", "upload", "img", "css", "js", "hoa", "san-pham", "kieu-dang", "mau-sac", "y-nghia", "bai-viet", "tim-kiem", "sitemap.xml", "robots.txt", "health", "lib" };
    }

    // =====================================================================
    // SẢN PHẨM
    // =====================================================================
    [ApiController, Route("api/admin/products"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.ProductManage)]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ProductsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(int page = 1, int pageSize = 30, string? q = null, int? styleId = null, int? colorId = null, string? status = null, string sort = "new")
        {
            pageSize = Math.Clamp(pageSize, 10, 200);
            var query = _db.Products.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                if (int.TryParse(q.Replace("MS", "", StringComparison.OrdinalIgnoreCase).Trim(), out int code)) query = query.Where(p => p.ProductId == code || p.Name.Contains(q));
                else { string slug = Slug.From(q); query = query.Where(p => p.Name.Contains(q) || p.Slug.Contains(slug)); }
            }
            if (styleId != null) query = query.Where(p => p.StyleId == styleId);
            if (colorId != null) query = query.Where(p => p.ColorId == colorId);
            if (status == "active") query = query.Where(p => p.IsActive);
            if (status == "hidden") query = query.Where(p => !p.IsActive);
            if (status == "featured") query = query.Where(p => p.IsFeatured);
            if (status == "noprice") query = query.Where(p => p.Price == null);
            if (status == "nodesc") query = query.Where(p => p.Description == null || p.Description == "");
            query = sort switch
            {
                "old" => query.OrderBy(p => p.ProductId),
                "view" => query.OrderByDescending(p => p.ViewCount),
                "sort" => query.OrderBy(p => p.SortOrder).ThenByDescending(p => p.ProductId),
                _ => query.OrderByDescending(p => p.ProductId)
            };
            int total = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
                .Select(p => new { p.ProductId, p.Name, p.Slug, p.ImagePath, p.Price, p.StyleId, p.ColorId, p.IsActive, p.IsFeatured, p.SortOrder, p.ViewCount, p.UpdatedAt })
                .ToListAsync();
            return Ok(ApiResponse<object>.Ok("OK", new { total, page, pageSize, items = items.Select(p => new { p.ProductId, p.Name, p.ImagePath, p.Price, p.StyleId, p.ColorId, p.IsActive, p.IsFeatured, p.SortOrder, p.ViewCount, p.UpdatedAt, url = Urls.Product(p.ProductId, p.Slug) }) }));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var p = await _db.Products.FindAsync(id);
            return p == null ? NotFound(ApiResponse<object>.Fail("Không tìm thấy.")) : Ok(ApiResponse<object>.Ok("OK", new { product = p, url = Urls.Product(p) }));
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProductSave req)
        {
            var p = new Product { Name = req.Name.Trim(), Slug = "" };
            await Apply(p, req);
            _db.Products.Add(p);
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok($"Đã thêm sản phẩm MS {p.ProductId}.", new { p.ProductId, url = Urls.Product(p) }));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, ProductSave req)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            string oldUrl = Urls.Product(p);
            await Apply(p, req);
            await RedirectService.AddAutoAsync(_db, oldUrl, Urls.Product(p));
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", new { url = Urls.Product(p) }));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            _db.Products.Remove(p);
            // Link sản phẩm đã xóa -> chuyển về danh mục kiểu dáng (không để Google gặp lỗi 404)
            var style = p.StyleId == null ? null : await _db.Categories.FindAsync(p.StyleId);
            await RedirectService.AddAutoAsync(_db, Urls.Product(p), style != null ? Urls.Category(style) : "/san-pham");
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã xóa sản phẩm.", null));
        }

        /// <summary>Thao tác nhiều sản phẩm: ẩn / hiện / nổi bật / bỏ nổi bật / đổi kiểu dáng / đổi màu.</summary>
        [HttpPost("bulk")]
        public async Task<IActionResult> Bulk(BulkRequest req)
        {
            var list = await _db.Products.Where(p => req.Ids.Contains(p.ProductId)).ToListAsync();
            foreach (var p in list)
            {
                switch (req.Action)
                {
                    case "show": p.IsActive = true; break;
                    case "hide": p.IsActive = false; break;
                    case "feature": p.IsFeatured = true; break;
                    case "unfeature": p.IsFeatured = false; break;
                    case "style": p.StyleId = req.Value; break;
                    case "color": p.ColorId = req.Value; break;
                    default: return BadRequest(ApiResponse<object>.Fail("Thao tác không hợp lệ."));
                }
                p.UpdatedAt = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok($"Đã cập nhật {list.Count} sản phẩm.", null));
        }

        private async Task Apply(Product p, ProductSave r)
        {
            if (r.StyleId != null && !await _db.Categories.AnyAsync(c => c.CategoryId == r.StyleId && c.Type == CategoryTypes.Style)) throw new BusinessException(400, "Kiểu dáng không hợp lệ.") { Field = "styleId" };
            if (r.ColorId != null && !await _db.Categories.AnyAsync(c => c.CategoryId == r.ColorId && c.Type == CategoryTypes.Color)) throw new BusinessException(400, "Màu không hợp lệ.") { Field = "colorId" };
            if (r.Price < 0 || r.OldPrice < 0) throw new BusinessException(400, "Giá không được âm.") { Field = r.Price < 0 ? "price" : "oldPrice" };
            p.Name = r.Name.Trim(); p.Slug = ContentRules.MakeSlug(r.Slug, r.Name);
            p.StyleId = r.StyleId; p.ColorId = r.ColorId; p.Price = r.Price; p.OldPrice = r.OldPrice;
            p.Summary = r.Summary?.Trim(); p.Description = HtmlText.Clean(r.Description); p.ImagePath = r.ImagePath;
            p.SortOrder = r.SortOrder; p.IsActive = r.IsActive; p.IsFeatured = r.IsFeatured;
            p.SeoTitle = r.SeoTitle?.Trim(); p.SeoDescription = r.SeoDescription?.Trim(); p.UpdatedAt = DateTime.UtcNow;
        }
    }

    // =====================================================================
    // KIỂU DÁNG / MÀU SẮC
    // =====================================================================
    [ApiController, Route("api/admin/categories"), Authorize(Policy = "Admin")]
    public class CategoriesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public CategoriesController(AppDbContext db) => _db = db;

        // Danh sách: mọi quản trị đều đọc được (màn sản phẩm cần để chọn)
        [HttpGet]
        public async Task<IActionResult> List(string? type = null)
        {
            var q = _db.Categories.AsNoTracking().AsQueryable();
            if (!string.IsNullOrEmpty(type)) q = q.Where(c => c.Type == type);
            var counts = await _db.Products.GroupBy(p => p.StyleId).Select(g => new { id = g.Key, n = g.Count() })
                .Concat(_db.Products.GroupBy(p => p.ColorId).Select(g => new { id = g.Key, n = g.Count() })).ToListAsync();
            var rows = await q.OrderBy(c => c.Type).ThenBy(c => c.SortOrder).ToListAsync();
            return Ok(ApiResponse<object>.Ok("OK", rows.Select(c => new
            {
                c.CategoryId, c.Type, c.Name, c.Slug, c.Description, c.ImagePath, c.SortOrder, c.IsActive, c.SeoTitle, c.SeoDescription,
                productCount = counts.Where(x => x.id == c.CategoryId).Sum(x => x.n), url = Urls.Category(c)
            })));
        }

        [HttpPost, CheckPermission(PermissionCatalog.CategoryManage)]
        public async Task<IActionResult> Create(CategorySave req)
        {
            var c = new Category { Type = req.Type, Name = "", Slug = "" };
            Apply(c, req);
            _db.Categories.Add(c);
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã thêm.", new { c.CategoryId }));
        }

        [HttpPut("{id:int}"), CheckPermission(PermissionCatalog.CategoryManage)]
        public async Task<IActionResult> Update(int id, CategorySave req)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            string old = Urls.Category(c);
            Apply(c, req with { Type = c.Type });
            await RedirectService.AddAutoAsync(_db, old, Urls.Category(c));
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", null));
        }

        [HttpDelete("{id:int}"), CheckPermission(PermissionCatalog.CategoryManage)]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            if (await _db.Products.AnyAsync(p => p.StyleId == id || p.ColorId == id))
                return BadRequest(ApiResponse<object>.Fail("Còn sản phẩm thuộc mục này. Chuyển sản phẩm sang mục khác hoặc ẩn mục thay vì xóa."));
            _db.Categories.Remove(c);
            await RedirectService.AddAutoAsync(_db, Urls.Category(c), c.Type == CategoryTypes.Color ? "/mau-sac" : "/kieu-dang");
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã xóa.", null));
        }

        private static void Apply(Category c, CategorySave r)
        {
            if (r.Type is not (CategoryTypes.Style or CategoryTypes.Color or CategoryTypes.Occasion)) throw new BusinessException(400, "Loại không hợp lệ.");
            c.Type = r.Type; c.Name = r.Name.Trim(); c.Slug = ContentRules.MakeSlug(r.Slug, r.Name);
            c.Description = HtmlText.Clean(r.Description); c.ImagePath = r.ImagePath; c.SortOrder = r.SortOrder; c.IsActive = r.IsActive;
            c.SeoTitle = r.SeoTitle?.Trim(); c.SeoDescription = r.SeoDescription?.Trim(); c.UpdatedAt = DateTime.UtcNow;
        }
    }

    // =====================================================================
    // Ý NGHĨA HOA / BÀI VIẾT
    // =====================================================================
    [ApiController, Route("api/admin/posts"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.PostManage)]
    public class PostsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public PostsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(string type, string? q = null)
        {
            var query = _db.Posts.AsNoTracking().Where(p => p.Type == type);
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.Title.Contains(q.Trim()));
            var rows = await query.OrderBy(p => p.SortOrder).ThenByDescending(p => p.PostId)
                .Select(p => new { p.PostId, p.Type, p.Title, p.Slug, p.ImagePath, p.SortOrder, p.IsActive, p.ViewCount, p.UpdatedAt }).ToListAsync();
            return Ok(ApiResponse<object>.Ok("OK", rows.Select(p => new { p.PostId, p.Title, p.ImagePath, p.SortOrder, p.IsActive, p.ViewCount, p.UpdatedAt, url = (p.Type == PostTypes.Meaning ? "/y-nghia/" : "/bai-viet/") + p.Slug })));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var p = await _db.Posts.FindAsync(id);
            return p == null ? NotFound(ApiResponse<object>.Fail("Không tìm thấy.")) : Ok(ApiResponse<object>.Ok("OK", new { post = p, url = Urls.Post(p) }));
        }

        [HttpPost]
        public async Task<IActionResult> Create(PostSave req)
        {
            var p = new Post { Type = req.Type, Title = "", Slug = "" };
            Apply(p, req);
            _db.Posts.Add(p);
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã thêm.", new { p.PostId, url = Urls.Post(p) }));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, PostSave req)
        {
            var p = await _db.Posts.FindAsync(id);
            if (p == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            string old = Urls.Post(p);
            Apply(p, req with { Type = p.Type });
            await RedirectService.AddAutoAsync(_db, old, Urls.Post(p));
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", new { url = Urls.Post(p) }));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Posts.FindAsync(id);
            if (p == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            _db.Posts.Remove(p);
            await RedirectService.AddAutoAsync(_db, Urls.Post(p), Urls.PostList(p.Type));
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã xóa.", null));
        }

        private static void Apply(Post p, PostSave r)
        {
            if (r.Type is not (PostTypes.Meaning or PostTypes.Article)) throw new BusinessException(400, "Loại bài không hợp lệ.");
            p.Type = r.Type; p.Title = r.Title.Trim(); p.Slug = ContentRules.MakeSlug(r.Slug, r.Title);
            p.Summary = r.Summary?.Trim(); p.Content = HtmlText.Clean(r.Content); p.ImagePath = r.ImagePath;
            p.SortOrder = r.SortOrder; p.IsActive = r.IsActive; p.SeoTitle = r.SeoTitle?.Trim(); p.SeoDescription = r.SeoDescription?.Trim(); p.UpdatedAt = DateTime.UtcNow;
        }
    }

    // =====================================================================
    // TRANG TĨNH
    // =====================================================================
    [ApiController, Route("api/admin/pages"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.PageManage)]
    public class PagesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public PagesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List() =>
            Ok(ApiResponse<object>.Ok("OK", (await _db.Pages.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync())
                .Select(p => new { p.PageId, p.Slug, p.Title, p.ShowInMenu, p.ShowInFooter, p.IsSystem, p.SortOrder, p.IsActive, p.UpdatedAt, url = Urls.Page(p) })));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var p = await _db.Pages.FindAsync(id);
            return p == null ? NotFound(ApiResponse<object>.Fail("Không tìm thấy.")) : Ok(ApiResponse<object>.Ok("OK", new { page = p, url = Urls.Page(p) }));
        }

        [HttpPost]
        public async Task<IActionResult> Create(PageSave req)
        {
            var p = new Page { Title = "", Slug = "" };
            Apply(p, req);
            _db.Pages.Add(p);
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã thêm trang.", new { p.PageId, url = Urls.Page(p) }));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, PageSave req)
        {
            var p = await _db.Pages.FindAsync(id);
            if (p == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            string old = Urls.Page(p);
            Apply(p, p.IsSystem ? req with { Slug = p.Slug, IsActive = true } : req);
            await RedirectService.AddAutoAsync(_db, old, Urls.Page(p));
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", null));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Pages.FindAsync(id);
            if (p == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            if (p.IsSystem) return BadRequest(ApiResponse<object>.Fail("Trang hệ thống không xóa được."));
            _db.Pages.Remove(p);
            await RedirectService.AddAutoAsync(_db, Urls.Page(p), "/");
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã xóa trang.", null));
        }

        private static void Apply(Page p, PageSave r)
        {
            string slug = ContentRules.MakeSlug(r.Slug, r.Title);
            if (ContentRules.Reserved.Contains(slug)) throw new BusinessException(400, $"Đường dẫn \"{slug}\" trùng đường dẫn hệ thống, hãy chọn tên khác.") { Field = "slug" };
            p.Title = r.Title.Trim(); p.Slug = slug; p.Content = HtmlText.Clean(r.Content);
            p.ShowInMenu = r.ShowInMenu; p.ShowInFooter = r.ShowInFooter; p.SortOrder = r.SortOrder; p.IsActive = r.IsActive;
            p.SeoTitle = r.SeoTitle?.Trim(); p.SeoDescription = r.SeoDescription?.Trim(); p.UpdatedAt = DateTime.UtcNow;
        }
    }

    // =====================================================================
    // SLIDE, NGƯỜI HỖ TRỢ, CHUYỂN HƯỚNG
    // =====================================================================
    [ApiController, Route("api/admin/slides"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.SlideManage)]
    public class SlidesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public SlidesController(AppDbContext db) => _db = db;

        [HttpGet] public async Task<IActionResult> List() => Ok(ApiResponse<object>.Ok("OK", await _db.Slides.OrderBy(s => s.SortOrder).ToListAsync()));

        [HttpPost]
        public async Task<IActionResult> Create(SlideSave r)
        {
            _db.Slides.Add(new Slide { Title = r.Title.Trim(), ImagePath = r.ImagePath, LinkUrl = r.LinkUrl?.Trim(), SortOrder = r.SortOrder, IsActive = r.IsActive });
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã thêm.", null));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, SlideSave r)
        {
            var s = await _db.Slides.FindAsync(id);
            if (s == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            s.Title = r.Title.Trim(); s.ImagePath = r.ImagePath; s.LinkUrl = r.LinkUrl?.Trim(); s.SortOrder = r.SortOrder; s.IsActive = r.IsActive;
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", null));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var s = await _db.Slides.FindAsync(id);
            if (s != null) { _db.Slides.Remove(s); await _db.SaveChangesAsync(); }
            return Ok(ApiResponse<object>.Ok("Đã xóa.", null));
        }
    }

    [ApiController, Route("api/admin/contacts"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.ContactManage)]
    public class ContactsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ContactsController(AppDbContext db) => _db = db;

        [HttpGet] public async Task<IActionResult> List() => Ok(ApiResponse<object>.Ok("OK", await _db.Support_Contacts.OrderBy(s => s.SortOrder).ToListAsync()));

        [HttpPost]
        public async Task<IActionResult> Create(ContactSave r)
        {
            _db.Support_Contacts.Add(Apply(new Support_Contact { Name = "" }, r));
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã thêm.", null));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, ContactSave r)
        {
            var c = await _db.Support_Contacts.FindAsync(id);
            if (c == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy."));
            Apply(c, r);
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã lưu.", null));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Support_Contacts.FindAsync(id);
            if (c != null) { _db.Support_Contacts.Remove(c); await _db.SaveChangesAsync(); }
            return Ok(ApiResponse<object>.Ok("Đã xóa.", null));
        }

        private static Support_Contact Apply(Support_Contact c, ContactSave r)
        {
            c.Name = r.Name.Trim(); c.Title = r.Title?.Trim();
            c.Phone = PhoneText.Digits(r.Phone); c.ZaloPhone = PhoneText.Digits(r.ZaloPhone);
            if (string.IsNullOrEmpty(c.Phone) && string.IsNullOrEmpty(c.ZaloPhone)) throw new BusinessException(400, "Nhập ít nhất số điện thoại hoặc số Zalo.") { Field = "phone" };
            c.ShowInFloating = r.ShowInFloating; c.SortOrder = r.SortOrder; c.IsActive = r.IsActive;
            return c;
        }
    }

    [ApiController, Route("api/admin/seo"), Authorize(Policy = "Admin"), CheckPermission(PermissionCatalog.SeoManage)]
    public class SeoController : ControllerBase
    {
        private readonly AppDbContext _db;
        public SeoController(AppDbContext db) => _db = db;

        [HttpGet("redirects")]
        public async Task<IActionResult> Redirects() => Ok(ApiResponse<object>.Ok("OK", await _db.Url_Redirects.OrderByDescending(r => r.RedirectId).ToListAsync()));

        [HttpPost("redirects")]
        public async Task<IActionResult> AddRedirect(RedirectSave r)
        {
            string from = RedirectService.Normalize(r.FromPath.Trim()), to = r.ToPath.Trim();
            if (!from.StartsWith('/')) throw new BusinessException(400, "Link cũ phải bắt đầu bằng dấu / (không ghi tên miền).") { Field = "fromPath" };
            if (await _db.Url_Redirects.AnyAsync(x => x.FromPath == from)) throw new BusinessException(409, "Link cũ này đã có chuyển hướng.") { Field = "fromPath" };
            _db.Url_Redirects.Add(new Url_Redirect { FromPath = from, ToPath = to });
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok("Đã thêm chuyển hướng.", null));
        }

        [HttpDelete("redirects/{id:int}")]
        public async Task<IActionResult> DeleteRedirect(int id)
        {
            var r = await _db.Url_Redirects.FindAsync(id);
            if (r != null) { _db.Url_Redirects.Remove(r); await _db.SaveChangesAsync(); }
            return Ok(ApiResponse<object>.Ok("Đã xóa.", null));
        }

        /// <summary>
        /// Tìm và thay chữ trong toàn bộ nội dung (sản phẩm, bài viết, trang, danh mục).
        /// Dùng khi đổi tên thương hiệu / số điện thoại. Apply = false: chỉ đếm để xem trước.
        /// </summary>
        [HttpPost("replace")]
        public async Task<IActionResult> Replace(ReplaceRequest r)
        {
            if (r.Find.Trim().Length < 3) throw new BusinessException(400, "Chữ cần tìm tối thiểu 3 ký tự.") { Field = "find" };
            string f = r.Find, t = r.Replace ?? "";
            var hits = new List<string>();
            int n = 0;
            string? Rep(string? s, string label)
            {
                if (string.IsNullOrEmpty(s) || !s.Contains(f, StringComparison.Ordinal)) return s;
                n++; hits.Add(label);
                return s.Replace(f, t, StringComparison.Ordinal);
            }
            foreach (var p in await _db.Products.Where(x => x.Name.Contains(f) || x.Description!.Contains(f) || x.Summary!.Contains(f)).ToListAsync())
            { var a = Rep(p.Name, $"SP {p.ProductId}"); var b = Rep(p.Description, $"SP {p.ProductId} (mô tả)"); var c = Rep(p.Summary, $"SP {p.ProductId} (tóm tắt)"); if (r.Apply) { p.Name = a!; p.Description = b; p.Summary = c; } }
            foreach (var p in await _db.Posts.Where(x => x.Title.Contains(f) || x.Content!.Contains(f) || x.Summary!.Contains(f)).ToListAsync())
            { var a = Rep(p.Title, p.Title); var b = Rep(p.Content, p.Title + " (nội dung)"); var c = Rep(p.Summary, p.Title + " (tóm tắt)"); if (r.Apply) { p.Title = a!; p.Content = b; p.Summary = c; } }
            foreach (var p in await _db.Pages.Where(x => x.Title.Contains(f) || x.Content!.Contains(f)).ToListAsync())
            { var a = Rep(p.Title, "Trang " + p.Title); var b = Rep(p.Content, "Trang " + p.Title + " (nội dung)"); if (r.Apply) { p.Title = a!; p.Content = b; } }
            foreach (var c in await _db.Categories.Where(x => x.Name.Contains(f) || x.Description!.Contains(f)).ToListAsync())
            { var a = Rep(c.Name, c.Name); var b = Rep(c.Description, c.Name + " (mô tả)"); if (r.Apply) { c.Name = a!; c.Description = b; } }
            if (r.Apply) await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(r.Apply ? $"Đã thay ở {n} chỗ." : $"Tìm thấy {n} chỗ.", new { count = n, places = hits.Take(200) }));
        }
    }

    // =====================================================================
    // ẢNH, TỔNG QUAN
    // =====================================================================
    [ApiController, Route("api/admin/media"), Authorize(Policy = "Admin")]
    public class MediaController : ControllerBase
    {
        private readonly MediaService _media;
        public MediaController(MediaService media) => _media = media;

        [HttpPost("upload"), RequestSizeLimit(MediaService.MaxBytes + 1024 * 64)]
        [CheckPermission(PermissionCatalog.ProductManage + "," + PermissionCatalog.CategoryManage + "," + PermissionCatalog.PostManage + "," + PermissionCatalog.PageManage + "," + PermissionCatalog.SlideManage + "," + PermissionCatalog.SettingEdit)]
        public async Task<IActionResult> Upload(IFormFile file, [FromForm] string folder = "chung", [FromForm] string? name = null)
        {
            string url = await _media.SaveImageAsync(file, folder, name);
            return Ok(ApiResponse<object>.Ok("Đã tải ảnh lên.", new { url, location = url }));
        }

        [HttpGet]
        public IActionResult List(string folder = "chung") => Ok(ApiResponse<object>.Ok("OK", _media.List(folder)));
    }

    [ApiController, Route("api/admin/dashboard"), Authorize(Policy = "Admin")]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _db;
        public DashboardController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var top = await _db.Products.AsNoTracking().OrderByDescending(p => p.ViewCount).Take(10)
                .Select(p => new { p.ProductId, p.Name, p.ViewCount, p.ImagePath, p.Slug }).ToListAsync();
            return Ok(ApiResponse<object>.Ok("OK", new
            {
                products = await _db.Products.CountAsync(),
                productsActive = await _db.Products.CountAsync(p => p.IsActive),
                productsNoPrice = await _db.Products.CountAsync(p => p.IsActive && p.Price == null),
                productsNoDescription = await _db.Products.CountAsync(p => p.IsActive && (p.Description == null || p.Description == "")),
                meanings = await _db.Posts.CountAsync(p => p.Type == PostTypes.Meaning),
                articles = await _db.Posts.CountAsync(p => p.Type == PostTypes.Article),
                styles = await _db.Categories.CountAsync(c => c.Type == CategoryTypes.Style),
                colors = await _db.Categories.CountAsync(c => c.Type == CategoryTypes.Color),
                redirects = await _db.Url_Redirects.CountAsync(),
                redirectHits = await _db.Url_Redirects.SumAsync(r => (int?)r.HitCount) ?? 0,
                topProducts = top.Select(p => new { p.ProductId, p.Name, p.ViewCount, p.ImagePath, url = Urls.Product(p.ProductId, p.Slug) }),
                topPosts = await _db.Posts.AsNoTracking().OrderByDescending(p => p.ViewCount).Take(5).Select(p => new { p.PostId, p.Title, p.ViewCount }).ToListAsync()
            }));
        }
    }
}
