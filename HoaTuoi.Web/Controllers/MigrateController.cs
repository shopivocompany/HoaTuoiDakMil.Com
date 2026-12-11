using HoaTuoi.Web.DTOs;
using HoaTuoi.Web.Middlewares;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HoaTuoi.Web.Controllers
{
    /// <summary>Source: "db" = đọc thẳng CSDL web cũ; "seed" = tệp seed/old_data.json kèm bản cài. Mode: "fill" | "overwrite".</summary>
    public record MigrateRequest(string Source, string? Server, string? Database, string? User, string? Password, string? Mode);
    public record ImageDownloadRequest(string OldSiteUrl);

    // =====================================================================
    // CHUYỂN DỮ LIỆU WEB CŨ (chỉ Superadmin). Mật khẩu CSDL cũ chỉ dùng trong lần gọi, không lưu.
    // =====================================================================
    [ApiController, Route("api/admin/migrate"), Authorize(Policy = "Admin"), SadOnly]
    public class MigrateController : ControllerBase
    {
        private readonly OldSiteSync _sync;
        private readonly IWebHostEnvironment _env;
        public MigrateController(OldSiteSync sync, IWebHostEnvironment env) { _sync = sync; _env = env; }

        private Task<DbInitializer.OldPack> Source(MigrateRequest r) =>
            r.Source == "seed" ? OldSiteSync.ReadSeedAsync(_env.ContentRootPath)
                               : _sync.ReadOldDbAsync(new OldDbInfo(r.Server, r.Database, r.User, r.Password));

        /// <summary>Đọc web cũ và so với web mới: mỗi loại có bao nhiêu, còn thiếu bao nhiêu.</summary>
        [HttpPost("compare")]
        public async Task<IActionResult> Compare(MigrateRequest r)
        {
            var pack = await Source(r);
            return Ok(ApiResponse<object>.Ok("Đã đọc dữ liệu web cũ.", await _sync.CompareAsync(pack)));
        }

        [HttpPost("run")]
        public async Task<IActionResult> Run(MigrateRequest r)
        {
            var pack = await Source(r);
            var rep = await _sync.SyncAsync(pack, r.Mode == "overwrite", User.GetAdminId(), HttpContext.Connection.RemoteIpAddress?.ToString());
            return Ok(ApiResponse<object>.Ok($"Xong: thêm mới {rep.Added}, cập nhật {rep.Updated}, điền chỗ trống {rep.Filled}.", rep));
        }

        [HttpGet("images")]
        public async Task<IActionResult> Images() => Ok(ApiResponse<object>.Ok("OK", await _sync.MissingImagesAsync()));

        [HttpPost("images")]
        public async Task<IActionResult> DownloadImages(ImageDownloadRequest r, CancellationToken ct)
        {
            var res = await _sync.DownloadImagesAsync(r.OldSiteUrl, ct);
            return Ok(ApiResponse<object>.Ok("Đã tải xong ảnh còn thiếu.", res));
        }
    }
}
