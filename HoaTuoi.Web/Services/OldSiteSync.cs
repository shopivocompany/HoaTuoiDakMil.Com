using System.Text.Json;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Utils;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static HoaTuoi.Web.Services.DbInitializer;

namespace HoaTuoi.Web.Services
{
    /// <summary>Thông tin kết nối CSDL web cũ (chỉ dùng trong lúc chuyển, không lưu lại).</summary>
    public record OldDbInfo(string? Server, string? Database, string? User, string? Password);

    /// <summary>
    /// CHUYỂN / ĐỒNG BỘ DỮ LIỆU WEB CŨ SANG WEB MỚI (Admin → Chuyển dữ liệu web cũ, chỉ Superadmin).
    /// Nguồn: đọc thẳng CSDL web cũ (nhập máy chủ, tên CSDL, tài khoản) hoặc tệp seed/old_data.json kèm bản cài.
    /// Hai chế độ:
    ///  - "fill" (an toàn): thêm mục còn thiếu, điền các ô đang TRỐNG. Không đè những gì đã sửa ở web mới.
    ///  - "overwrite": lấy lại nội dung từ web cũ cho mọi mục có ở web cũ (giữ nguyên đường dẫn để không mất SEO).
    /// Ảnh: ảnh nào web mới chưa có thì tải từ web cũ (địa chỉ web cũ do người dùng nhập).
    /// Chạy lại nhiều lần không sinh trùng (nhận diện theo mã cũ: OldId / mã sản phẩm MS).
    /// </summary>
    public class OldSiteSync
    {
        private readonly AppDbContext _db;
        private readonly MediaService _media;
        private readonly IHttpClientFactory _http;
        private readonly ILogger<OldSiteSync> _log;

        public OldSiteSync(AppDbContext db, MediaService media, IHttpClientFactory http, ILogger<OldSiteSync> log)
        {
            _db = db; _media = media; _http = http; _log = log;
        }

        // ---------------------------------------------------------------- ĐỌC NGUỒN
        public static string BuildConnectionString(OldDbInfo i)
        {
            if (string.IsNullOrWhiteSpace(i.Server) || string.IsNullOrWhiteSpace(i.Database))
                throw new BusinessException(400, "Nhập máy chủ và tên CSDL cũ.") { Field = string.IsNullOrWhiteSpace(i.Server) ? "server" : "database" };
            var b = new SqlConnectionStringBuilder
            {
                DataSource = i.Server.Trim(), InitialCatalog = i.Database.Trim(),
                TrustServerCertificate = true, Encrypt = SqlConnectionEncryptOption.Optional,
                ConnectTimeout = 15, ApplicationName = "HoaTuoi.OldSiteSync"
            };
            if (string.IsNullOrWhiteSpace(i.User)) b.IntegratedSecurity = true;
            else { b.UserID = i.User.Trim(); b.Password = i.Password ?? ""; }
            return b.ConnectionString;
        }

        public async Task<OldPack> ReadOldDbAsync(OldDbInfo info)
        {
            await using var cn = new SqlConnection(BuildConnectionString(info));
            try { await cn.OpenAsync(); }
            catch (SqlException ex)
            {
                throw new BusinessException(400, "Không kết nối được CSDL cũ: " + ex.Message) { Field = "server" };
            }

            async Task<List<OldRow>> Read(string sql)
            {
                var list = new List<OldRow>();
                await using var cmd = new SqlCommand(sql, cn) { CommandTimeout = 120 };
                await using var r = await cmd.ExecuteReaderAsync();
                string? S(string c) => Has(r, c) && !r.IsDBNull(r.GetOrdinal(c)) ? Convert.ToString(r[c]) : null;
                int? I(string c) => Has(r, c) && !r.IsDBNull(r.GetOrdinal(c)) ? Convert.ToInt32(r[c]) : null;
                bool? B(string c) => Has(r, c) && !r.IsDBNull(r.GetOrdinal(c)) ? Convert.ToBoolean(r[c]) : null;
                while (await r.ReadAsync())
                    list.Add(new OldRow(I("ID") ?? 0, S("cTitle"), S("cContent"), S("cIntro"), S("cImage"), I("cSort"), B("cStatus"), I("cMauSac"), I("cKieuDang"), S("cZone")));
                return list;
            }
            try
            {
                return new OldPack(
                    await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tKieuDang"),
                    await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tMauSac"),
                    await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tChuDe"),
                    await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus,cMauSac,cKieuDang FROM tSanPham"),
                    await Read("SELECT ID,cTitle,CAST(cIntro AS nvarchar(max)) cIntro,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tYNghia"),
                    await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tBaiViet"),
                    await Read("SELECT ID,cTitle,cImage,cSort,cStatus FROM tSlide"),
                    await Read("SELECT 0 ID,cZone,cTitle,CAST(cContent AS nvarchar(max)) cContent FROM tPage"));
            }
            catch (SqlException ex)
            {
                throw new BusinessException(400, "Đã kết nối nhưng không đọc được bảng của web cũ (tSanPham, tBaiViet...). Kiểm tra lại tên CSDL. Chi tiết: " + ex.Message) { Field = "database" };
            }
        }

        private static bool Has(SqlDataReader r, string col)
        {
            for (int i = 0; i < r.FieldCount; i++) if (r.GetName(i).Equals(col, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static async Task<OldPack> ReadSeedAsync(string contentRoot)
        {
            string file = Path.Combine(contentRoot, "seed", "old_data.json");
            if (!File.Exists(file)) throw new BusinessException(400, "Không có tệp seed/old_data.json trên máy chủ. Hãy chọn nguồn “CSDL web cũ”.");
            return JsonSerializer.Deserialize<OldPack>(await File.ReadAllTextAsync(file)) ?? throw new BusinessException(400, "Tệp dữ liệu cũ rỗng.");
        }

        // ---------------------------------------------------------------- SO SÁNH
        public async Task<object> CompareAsync(OldPack p)
        {
            var oldIds = (await _db.Categories.Where(c => c.OldId != null).Select(c => new { c.Type, c.OldId }).ToListAsync());
            var postIds = (await _db.Posts.Where(c => c.OldId != null).Select(c => new { c.Type, c.OldId }).ToListAsync());
            var prodIds = (await _db.Products.Select(x => x.ProductId).ToListAsync()).ToHashSet();
            int Missing(List<OldRow> rows, Func<int, bool> exists) => rows.Count(r => !exists(r.ID));
            var emptyPosts = await _db.Posts.CountAsync(x => x.Content == null || x.Content == "");
            return new[]
            {
                Row("Kiểu dáng", p.KieuDang.Count, await _db.Categories.CountAsync(c => c.Type == CategoryTypes.Style), Missing(p.KieuDang, id => oldIds.Any(o => o.Type == CategoryTypes.Style && o.OldId == id))),
                Row("Màu sắc", p.MauSac.Count, await _db.Categories.CountAsync(c => c.Type == CategoryTypes.Color), Missing(p.MauSac, id => oldIds.Any(o => o.Type == CategoryTypes.Color && o.OldId == id))),
                Row("Chủ đề", p.ChuDe.Count, await _db.Categories.CountAsync(c => c.Type == CategoryTypes.Occasion), Missing(p.ChuDe, id => oldIds.Any(o => o.Type == CategoryTypes.Occasion && o.OldId == id))),
                Row("Sản phẩm", p.SanPham.Count, prodIds.Count, Missing(p.SanPham, prodIds.Contains)),
                Row("Ý nghĩa hoa", p.YNghia.Count, await _db.Posts.CountAsync(x => x.Type == PostTypes.Meaning), Missing(p.YNghia, id => postIds.Any(o => o.Type == PostTypes.Meaning && o.OldId == id))),
                Row("Bài viết", p.BaiViet.Count, await _db.Posts.CountAsync(x => x.Type == PostTypes.Article), Missing(p.BaiViet, id => postIds.Any(o => o.Type == PostTypes.Article && o.OldId == id))),
                Row("Ảnh trình chiếu", p.Slide.Count, await _db.Slides.CountAsync(), -1),
                Row("Trang", p.Page.Count, await _db.Pages.CountAsync(), -1),
                Row("Bài viết / ý nghĩa đang trống nội dung (web mới)", -1, emptyPosts, -1),
            };
            static object Row(string name, int oldCount, int newCount, int missing) => new { name, oldCount, newCount, missing };
        }

        // ---------------------------------------------------------------- ĐỒNG BỘ
        public async Task<SyncReport> SyncAsync(OldPack p, bool overwrite, int? adminId, string? ip)
        {
            var rep = new SyncReport();
            bool prevAudit = _db.AuditDisabled;
            _db.AuditDisabled = true;   // hàng trăm dòng: ghi 1 dòng nhật ký tổng ở cuối thay vì từng dòng
            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var styleMap = await SyncCats(p.KieuDang, CategoryTypes.Style, "kieu-dang", false, overwrite, rep);
                var colorMap = await SyncCats(p.MauSac, CategoryTypes.Color, "mau-sac", false, overwrite, rep);
                await SyncCats(p.ChuDe, CategoryTypes.Occasion, "chu-de", true, overwrite, rep);
                await SyncProducts(p.SanPham, styleMap, colorMap, overwrite, rep);
                await SyncPosts(p.YNghia, PostTypes.Meaning, "y-nghia", overwrite, rep);
                await SyncPosts(p.BaiViet, PostTypes.Article, "bai-viet", overwrite, rep);
                await SyncSlides(p.Slide, overwrite, rep);
                await SyncPages(p.Page, overwrite, rep);

                _db.Admin_Logs.Add(new Admin_Log
                {
                    AdminId = adminId, ActionType = "SYNC", TableName = "OldSite", RecordId = overwrite ? "overwrite" : "fill",
                    NewValues = JsonSerializer.Serialize(rep), IpAddress = ip
                });
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            finally { _db.AuditDisabled = prevAudit; }
            return rep;
        }

        private static bool Empty(string? s) => string.IsNullOrWhiteSpace(HtmlText.Plain(s)) && !(s ?? "").Contains("<img", StringComparison.OrdinalIgnoreCase);

        private async Task<Dictionary<int, int>> SyncCats(List<OldRow> rows, string type, string folder, bool hidden, bool overwrite, SyncReport rep)
        {
            var existing = await _db.Categories.Where(c => c.Type == type).ToListAsync();
            var used = existing.Select(c => c.Slug).ToHashSet();
            var map = new Dictionary<int, Category>();
            foreach (var r in rows.OrderBy(r => r.cSort ?? r.ID))
            {
                string name = (r.cTitle ?? "").Trim();
                var c = existing.FirstOrDefault(x => x.OldId == r.ID);
                if (c == null)
                {
                    c = new Category
                    {
                        Type = type, Name = name, Slug = Unique(Slug.From(name), used),
                        Description = Empty(r.cContent) ? null : Brandify(r.cContent),
                        ImagePath = Img(folder, r.cImage), SortOrder = r.cSort ?? r.ID,
                        IsActive = !hidden && r.cStatus == true, OldId = r.ID
                    };
                    _db.Categories.Add(c);
                    rep.Added++;
                }
                else if (overwrite)
                {
                    c.Name = name; c.Description = Empty(r.cContent) ? c.Description : Brandify(r.cContent);
                    c.ImagePath = Img(folder, r.cImage) ?? c.ImagePath; c.SortOrder = r.cSort ?? r.ID;
                    if (!hidden) c.IsActive = r.cStatus == true;
                    c.UpdatedAt = DateTime.UtcNow; rep.Updated++;
                }
                else
                {
                    bool f = false;
                    if (Empty(c.Description) && !Empty(r.cContent)) { c.Description = Brandify(r.cContent); f = true; }
                    if (string.IsNullOrEmpty(c.ImagePath) && !string.IsNullOrWhiteSpace(r.cImage)) { c.ImagePath = Img(folder, r.cImage); f = true; }
                    if (f) rep.Filled++;
                }
                map[r.ID] = c;
            }
            await _db.SaveChangesAsync();
            return map.ToDictionary(k => k.Key, v => v.Value.CategoryId);
        }

        private async Task SyncProducts(List<OldRow> rows, Dictionary<int, int> styleMap, Dictionary<int, int> colorMap, bool overwrite, SyncReport rep)
        {
            var names = await _db.Categories.ToDictionaryAsync(c => c.CategoryId, c => c.Name);
            var existing = await _db.Products.ToDictionaryAsync(x => x.ProductId);
            var add = new List<Product>();
            foreach (var r in rows.OrderBy(r => r.ID))
            {
                int? st = styleMap.TryGetValue(r.cKieuDang ?? 0, out var s) ? s : null;
                int? co = colorMap.TryGetValue(r.cMauSac ?? 0, out var c) ? c : null;
                string full = string.Join(" ", new[] { st == null ? null : names.GetValueOrDefault(st.Value), r.cTitle?.Trim(), co == null ? null : names.GetValueOrDefault(co.Value) }
                    .Where(x => !string.IsNullOrWhiteSpace(x)));
                string? desc = string.Equals(HtmlText.Plain(r.cContent), full, StringComparison.OrdinalIgnoreCase) || Empty(r.cContent) ? null : Brandify(r.cContent);

                if (!existing.TryGetValue(r.ID, out var p))
                {
                    add.Add(new Product
                    {
                        ProductId = r.ID, Name = full, Slug = Slug.From(full), StyleId = st, ColorId = co,
                        Summary = r.cTitle?.Trim(), Description = desc, ImagePath = Img("hoa", r.cImage),
                        SortOrder = r.cSort ?? r.ID, IsActive = r.cStatus == true
                    });
                    rep.Added++;
                }
                else if (overwrite)
                {
                    // Giữ nguyên đường dẫn (slug) để không mất thứ hạng Google
                    p.Name = full; p.StyleId = st; p.ColorId = co; p.Summary = r.cTitle?.Trim();
                    if (desc != null) p.Description = desc;
                    p.ImagePath = Img("hoa", r.cImage) ?? p.ImagePath; p.IsActive = r.cStatus == true;
                    p.UpdatedAt = DateTime.UtcNow; rep.Updated++;
                }
                else
                {
                    bool f = false;
                    if (Empty(p.Description) && desc != null) { p.Description = desc; f = true; }
                    if (string.IsNullOrEmpty(p.ImagePath) && !string.IsNullOrWhiteSpace(r.cImage)) { p.ImagePath = Img("hoa", r.cImage); f = true; }
                    if (p.StyleId == null && st != null) { p.StyleId = st; f = true; }
                    if (p.ColorId == null && co != null) { p.ColorId = co; f = true; }
                    if (f) rep.Filled++;
                }
            }
            await _db.SaveChangesAsync();
            if (add.Count > 0)
            {
                // Giữ nguyên mã sản phẩm (MS) = ID cũ
#pragma warning disable EF1002 // tên bảng là hằng
                await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [Products] ON");
                _db.Products.AddRange(add);
                await _db.SaveChangesAsync();
                await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [Products] OFF");
#pragma warning restore EF1002
            }
        }

        private async Task SyncPosts(List<OldRow> rows, string type, string folder, bool overwrite, SyncReport rep)
        {
            var existing = await _db.Posts.Where(x => x.Type == type).ToListAsync();
            var used = existing.Select(x => x.Slug).ToHashSet();
            foreach (var r in rows.OrderBy(r => r.cSort ?? r.ID))
            {
                string title = (r.cTitle ?? "").Trim();
                if (title.Length > 0) title = char.ToUpper(title[0]) + title[1..];
                string? summary = string.IsNullOrWhiteSpace(r.cIntro) ? null : HtmlText.Plain(r.cIntro);
                // Khớp theo mã cũ; bài nhập tay trùng tiêu đề cũng coi là cùng bài
                var p = existing.FirstOrDefault(x => x.OldId == r.ID)
                        ?? existing.FirstOrDefault(x => x.OldId == null && string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase));
                if (p == null)
                {
                    _db.Posts.Add(new Post
                    {
                        Type = type, Title = title, Slug = Unique(Slug.From(title), used), Summary = summary,
                        Content = Brandify(r.cContent), ImagePath = Img(folder, r.cImage),
                        SortOrder = r.cSort ?? r.ID, IsActive = r.cStatus == true, OldId = r.ID
                    });
                    rep.Added++;
                }
                else if (overwrite)
                {
                    p.Title = title; p.Summary = summary ?? p.Summary;
                    if (!Empty(r.cContent)) p.Content = Brandify(r.cContent);
                    p.ImagePath = Img(folder, r.cImage) ?? p.ImagePath; p.IsActive = r.cStatus == true;
                    p.OldId = r.ID; p.UpdatedAt = DateTime.UtcNow; rep.Updated++;
                }
                else
                {
                    bool f = false;
                    if (Empty(p.Content) && !Empty(r.cContent)) { p.Content = Brandify(r.cContent); f = true; }
                    if (string.IsNullOrWhiteSpace(p.Summary) && summary != null) { p.Summary = summary; f = true; }
                    if (string.IsNullOrEmpty(p.ImagePath) && !string.IsNullOrWhiteSpace(r.cImage)) { p.ImagePath = Img(folder, r.cImage); f = true; }
                    if (p.OldId == null) { p.OldId = r.ID; f = true; }
                    if (f) rep.Filled++;
                }
            }
            await _db.SaveChangesAsync();
        }

        private async Task SyncSlides(List<OldRow> rows, bool overwrite, SyncReport rep)
        {
            var existing = await _db.Slides.ToListAsync();
            foreach (var r in rows)
            {
                string? img = Img("slide", r.cImage);
                if (img == null) continue;
                var s = existing.FirstOrDefault(x => string.Equals(x.ImagePath, img, StringComparison.OrdinalIgnoreCase));
                if (s == null)
                {
                    _db.Slides.Add(new Slide { Title = r.cTitle?.Trim() ?? "", ImagePath = img, SortOrder = r.cSort ?? r.ID, IsActive = r.cStatus == true });
                    rep.Added++;
                }
                else if (overwrite) { s.Title = r.cTitle?.Trim() ?? s.Title; s.SortOrder = r.cSort ?? r.ID; s.IsActive = r.cStatus == true; rep.Updated++; }
            }
            await _db.SaveChangesAsync();
        }

        // Nội dung mẫu do web mới tự tạo khi chưa có dữ liệu cũ -> coi như "trống"
        private static bool IsPlaceholder(string? html) =>
            Empty(html) || (html!.Length < 120 && html.StartsWith("<p>") && html.Contains("{{TEN_SHOP}}"));

        private async Task SyncPages(List<OldRow> rows, bool overwrite, SyncReport rep)
        {
            foreach (var r in rows)
            {
                var page = await _db.Pages.FirstOrDefaultAsync(p => p.Slug == r.cZone);
                if (page == null || Empty(r.cContent)) continue;
                if (overwrite || IsPlaceholder(page.Content))
                {
                    page.Content = CleanContact(r.cZone, Brandify(r.cContent));
                    if (r.cZone != "trang-chu" && !string.IsNullOrWhiteSpace(r.cTitle)) page.Title = r.cTitle.Trim();
                    page.UpdatedAt = DateTime.UtcNow;
                    if (overwrite) rep.Updated++; else rep.Filled++;
                }
            }
            await _db.SaveChangesAsync();
        }

        // ---------------------------------------------------------------- ẢNH
        private static readonly System.Text.RegularExpressions.Regex ImgSrc =
            new("(?:src|href)\\s*=\\s*[\"']?(?:https?://[^/\"']+)?(/?(?:\\.\\./)*upload/[^\"' >?#]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>Danh sách mọi ảnh /upload/... mà web mới đang dùng (ảnh đại diện + ảnh trong nội dung).</summary>
        private async Task<HashSet<string>> UsedImagesAsync()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void AddPath(string? p)
            {
                if (string.IsNullOrWhiteSpace(p)) return;
                p = "/" + p.Trim().TrimStart('.', '/');
                if (p.StartsWith("/" + AppConstants.UploadFolder + "/", StringComparison.OrdinalIgnoreCase)) set.Add(p);
            }
            void AddHtml(string? html)
            {
                if (string.IsNullOrEmpty(html)) return;
                foreach (System.Text.RegularExpressions.Match m in ImgSrc.Matches(html)) AddPath(m.Groups[1].Value);
            }
            foreach (var x in await _db.Categories.Select(c => new { c.ImagePath, c.Description }).ToListAsync()) { AddPath(x.ImagePath); AddHtml(x.Description); }
            foreach (var x in await _db.Products.Select(c => new { c.ImagePath, c.Description }).ToListAsync()) { AddPath(x.ImagePath); AddHtml(x.Description); }
            foreach (var x in await _db.Posts.Select(c => new { c.ImagePath, c.Content }).ToListAsync()) { AddPath(x.ImagePath); AddHtml(x.Content); }
            foreach (var x in await _db.Pages.Select(c => c.Content).ToListAsync()) AddHtml(x);
            foreach (var x in await _db.Slides.Select(c => c.ImagePath).ToListAsync()) AddPath(x);
            return set;
        }

        private string? LocalFile(string urlPath)
        {
            string rel = Uri.UnescapeDataString(urlPath.TrimStart('/'));
            string root = Path.GetFullPath(Path.GetDirectoryName(_media.UploadRoot)!);
            string full = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
            string upload = Path.GetFullPath(_media.UploadRoot) + Path.DirectorySeparatorChar;
            return full.StartsWith(upload, StringComparison.OrdinalIgnoreCase) ? full : null;   // chặn ../ ra ngoài thư mục upload
        }

        public async Task<object> MissingImagesAsync()
        {
            var used = await UsedImagesAsync();
            var missing = used.Where(u => LocalFile(u) is string f && !File.Exists(f)).OrderBy(x => x).ToList();
            return new { total = used.Count, missing = missing.Count, list = missing.Take(300) };
        }

        /// <summary>Tải ảnh còn thiếu từ web cũ (vd https://hoatuoidakmil.com) về thư mục upload của web mới.</summary>
        public async Task<object> DownloadImagesAsync(string oldSiteUrl, CancellationToken ct)
        {
            if (!Uri.TryCreate(oldSiteUrl?.Trim().TrimEnd('/'), UriKind.Absolute, out var baseUri) || (baseUri.Scheme != "http" && baseUri.Scheme != "https"))
                throw new BusinessException(400, "Địa chỉ web cũ không hợp lệ (vd https://hoatuoidakmil.com).") { Field = "oldSiteUrl" };
            var used = await UsedImagesAsync();
            var client = _http.CreateClient("oldsite");
            int ok = 0, fail = 0;
            var failed = new List<string>();
            foreach (var u in used)
            {
                string? file = LocalFile(u);
                if (file == null || File.Exists(file)) continue;
                try
                {
                    using var res = await client.GetAsync(new Uri(baseUri, u), ct);
                    var bytes = res.IsSuccessStatusCode ? await res.Content.ReadAsByteArrayAsync(ct) : null;
                    if (bytes == null || bytes.Length > MediaService.MaxBytes || !LooksLikeImage(bytes)) throw new Exception(((int)res.StatusCode).ToString());
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    await File.WriteAllBytesAsync(file, bytes, ct);
                    ok++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    fail++;
                    if (failed.Count < 100) failed.Add(u);
                    _log.LogWarning("Không tải được ảnh {Url}: {Err}", u, ex.Message);
                }
            }
            return new { downloaded = ok, failed = fail, failedList = failed };
        }

        private static bool LooksLikeImage(byte[] b) =>
            b.Length > 12 && ((b[0] == 0xFF && b[1] == 0xD8) || (b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G')
            || (b[0] == 'G' && b[1] == 'I' && b[2] == 'F') || (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E')
            || (b[0] == 'B' && b[1] == 'M'));
    }

    public class SyncReport
    {
        public int Added { get; set; }
        public int Updated { get; set; }
        public int Filled { get; set; }
    }
}
