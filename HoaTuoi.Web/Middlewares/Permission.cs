using HoaTuoi.Web.Data;
using HoaTuoi.Web.DTOs;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace HoaTuoi.Web.Middlewares
{
    /// <summary>
    /// [CheckPermission("PRODUCT_MANAGE")] - nhiều mã cách nhau dấu phẩy = có 1 trong các quyền là được.
    /// Superadmin (RoleId = 1) luôn qua. Không cache: đổi quyền có hiệu lực ngay.
    /// </summary>
    public class CheckPermissionAttribute : TypeFilterAttribute
    {
        public CheckPermissionAttribute(string permissionIds) : base(typeof(PermissionFilter)) => Arguments = new object[] { permissionIds };
    }

    public class PermissionFilter : IAsyncAuthorizationFilter
    {
        private readonly string[] _ids;
        private readonly AppDbContext _db;
        public PermissionFilter(string permissionIds, AppDbContext db)
        {
            _ids = permissionIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _db = db;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user.GetAdminId() == null)
            {
                context.Result = new UnauthorizedObjectResult(ApiResponse<object>.Fail("Bạn chưa đăng nhập.", ErrorCodes.Unauthenticated));
                return;
            }
            if (user.IsSad()) return;
            if (!int.TryParse(user.FindFirst("RoleId")?.Value, out int roleId) ||
                !await PermissionQueries.HasAnyAsync(_db, roleId, _ids))
            {
                context.Result = new ObjectResult(ApiResponse<object>.Fail("Bạn không có quyền thực hiện thao tác này!", ErrorCodes.Forbidden)) { StatusCode = 403 };
            }
        }
    }

    /// <summary>Chỉ Superadmin (quản lý tài khoản quản trị, vai trò).</summary>
    public class SadOnlyAttribute : TypeFilterAttribute
    {
        public SadOnlyAttribute() : base(typeof(SadOnlyFilter)) { }
    }

    public class SadOnlyFilter : IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (!context.HttpContext.User.IsSad())
                context.Result = new ObjectResult(ApiResponse<object>.Fail("Chỉ Superadmin được thực hiện thao tác này.", ErrorCodes.Forbidden)) { StatusCode = 403 };
        }
    }

    public static class PermissionQueries
    {
        public static Task<bool> HasAnyAsync(AppDbContext db, int roleId, string[] ids) =>
            db.Role_Permissions.AsNoTracking().AnyAsync(rp => rp.RoleId == roleId && ids.Contains(rp.PermissionId) &&
                db.Roles.Any(r => r.RoleId == roleId && !r.IsDeleted));

        public static async Task<List<string>> ListAsync(AppDbContext db, int roleId)
        {
            if (roleId == AppConstants.SuperAdminRoleId)
                return await db.Permissions.AsNoTracking().Select(p => p.PermissionId).ToListAsync();
            return await db.Role_Permissions.AsNoTracking()
                .Where(rp => rp.RoleId == roleId && db.Roles.Any(r => r.RoleId == roleId && !r.IsDeleted))
                .Select(rp => rp.PermissionId).ToListAsync();
        }
    }

    /// <summary>Lỗi không lường trước trong API -> trả JSON chuẩn; trang công khai -> trang lỗi.</summary>
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _log;
        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> log) { _next = next; _log = log; }

        public async Task InvokeAsync(HttpContext ctx)
        {
            try { await _next(ctx); }
            catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested) { }
            catch (Exception ex) when (ctx.Request.Path.StartsWithSegments("/api"))
            {
                var (status, msg, code, field) = ex switch
                {
                    BusinessException be => (be.StatusCode, be.Message, be.ErrorCode, be.Field),
                    DbUpdateConcurrencyException => (409, "Dữ liệu vừa bị người khác thay đổi. Tải lại trang rồi thử lại.", ErrorCodes.StateConflict, (string?)null),
                    DbUpdateException { InnerException: Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 } } =>
                        (409, "Bị trùng với dữ liệu đã có (thường là đường dẫn trùng). Hãy sửa lại.", ErrorCodes.Duplicate, (string?)"slug"),
                    BadHttpRequestException bre => (bre.StatusCode == 413 ? 413 : 400, bre.StatusCode == 413 ? "Tệp gửi lên quá lớn." : "Dữ liệu gửi lên bị lỗi.", ErrorCodes.BadRequest, (string?)null),
                    _ => (500, "Đã xảy ra lỗi trên máy chủ. Vui lòng thử lại sau.", ErrorCodes.InternalError, (string?)null)
                };
                if (status >= 500) _log.LogError(ex, "Lỗi API {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
                if (ctx.Response.HasStarted) return;
                ctx.Response.StatusCode = status;
                var body = ApiResponse<object>.Fail(msg, code);
                if (field != null) body.Errors = new() { [field] = new[] { msg } };   // trang quản trị tô đỏ ô này
                await ctx.Response.WriteAsJsonAsync(body);
            }
        }
    }
}
