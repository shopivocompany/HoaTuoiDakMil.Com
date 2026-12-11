using System.Text;
using HoaTuoi.Web.Data;
using HoaTuoi.Web.DTOs;
using HoaTuoi.Web.Middlewares;
using HoaTuoi.Web.Services;
using HoaTuoi.Web.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

// =====================================================================
// HoaTuoi.Web - 1 website gộp: trang công khai (Razor) + /admin/ (Vue) + /api/
// =====================================================================
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình riêng của máy chủ (chuỗi kết nối, khóa bí mật) nằm ở appsettings.Local.json:
// - do trang /cai-dat tự tạo lần đầu chạy, KHÔNG nằm trong bản build -> giải nén bản mới không bị ghi đè.
string localSettings = Path.Combine(builder.Environment.ContentRootPath, "appsettings.Local.json");
builder.Configuration.AddJsonFile(localSettings, optional: true, reloadOnChange: false);

bool configured = SetupService.IsConfigured(builder.Configuration);

var fileLogging = builder.Configuration.GetSection("FileLogging");
if (fileLogging.GetValue("Enabled", true))
    builder.Logging.AddProvider(new FileLoggerProvider(Path.Combine(builder.Environment.ContentRootPath, "logs"),
        Enum.TryParse<LogLevel>(fileLogging["MinLevel"], true, out var lvl) ? lvl : LogLevel.Warning, fileLogging.GetValue("RetainDays", 30)));

int sqlCompat = builder.Configuration.GetValue("Database:CompatibilityLevel", 130);   // 130 = SQL Server 2016
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Server=.;Database=chua_cai_dat", sql => sql.UseCompatibilityLevel(sqlCompat)));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SettingsService>();
builder.Services.AddScoped<DbInitializer>();
builder.Services.AddScoped<MediaService>();
builder.Services.AddScoped<SiteService>();
builder.Services.AddScoped<OldSiteSync>();
// Tải ảnh còn thiếu từ web cũ (Admin → Chuyển dữ liệu web cũ)
builder.Services.AddHttpClient("oldsite", c => { c.Timeout = TimeSpan.FromSeconds(30); c.DefaultRequestHeaders.UserAgent.ParseAdd("HoaTuoiWeb-Migrate/1.0"); });

// ---- Đăng nhập quản trị bằng JWT ----
string jwtSecret = builder.Configuration["Jwt:Secret"] ?? "";
if (jwtSecret.Length < 32) jwtSecret = new string('x', 64);   // chưa cài đặt: khóa tạm (không đăng nhập được vì chưa có CSDL)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"], ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
    // Token hợp lệ còn phải khớp CSDL: tài khoản còn hoạt động và chưa bị hủy phiên (TokenVersion)
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async ctx =>
        {
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            bool ok = int.TryParse(ctx.Principal?.FindFirst("AdminId")?.Value, out int id) &&
                      int.TryParse(ctx.Principal?.FindFirst("TokenVersion")?.Value, out int ver) &&
                      int.TryParse(ctx.Principal?.FindFirst("RoleId")?.Value, out int role) &&
                      await db.Admins.AsNoTracking().AnyAsync(a => a.AdminId == id && a.IsActive && !a.IsDeleted && a.TokenVersion == ver && a.RoleId == role);
            if (!ok) ctx.Fail("Phiên đăng nhập không còn hiệu lực.");
        }
    };
});
builder.Services.AddAuthorization(o => o.AddPolicy("Admin", p => p.RequireAuthenticatedUser().RequireClaim("AdminId")));

builder.Services.AddControllers(o => o.Filters.Add<ApiResponseFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter()))
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ctx =>
    {
        var errors = ctx.ModelState.Where(kv => kv.Value?.Errors.Count > 0)
            .ToDictionary(kv => kv.Key, kv => kv.Value!.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Giá trị không hợp lệ" : e.ErrorMessage).ToArray());
        string msg = string.Join("; ", errors.SelectMany(e => e.Value).Distinct());
        return new BadRequestObjectResult(new ApiResponse<object> { Success = false, Message = msg, Errors = errors, ErrorCode = ErrorCodes.ValidationFailed });
    });
builder.Services.AddRazorPages(o =>
{
    o.Conventions.ConfigureFilter(new IgnoreAntiforgeryTokenAttribute());
    // Trang danh mục dùng chung trang Catalog với /san-pham
    o.Conventions.AddPageRoute("/Catalog", "{zone:regex(^(kieu-dang|mau-sac)$)}/{slug}");
    // Trang tĩnh /{slug} xét SAU cùng (để /kieu-dang, /y-nghia... vào đúng trang của chúng)
    o.Conventions.AddPageRouteModelConvention("/StaticPage", m =>
    {
        foreach (var s in m.Selectors) if (s.AttributeRouteModel != null) s.AttributeRouteModel.Order = 100;
    });
});
builder.Services.AddResponseCompression(o => { o.EnableForHttps = true; o.Providers.Add<GzipCompressionProvider>(); o.Providers.Add<BrotliCompressionProvider>(); });
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = MediaService.MaxBytes + 1024 * 64);

var app = builder.Build();

// ---- Lần đầu chạy: tạo bảng + nạp dữ liệu (chỉ khi đã cài đặt chuỗi kết nối) ----
if (configured)
{
    try
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DbInitializer>().RunAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Không khởi tạo được CSDL");
        SetupService.StartupError = ex.Message;
    }
}

app.UseMiddleware<RequestIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseResponseCompression();

// ---- Chưa cài đặt: mọi trang chuyển về /cai-dat ----
app.Use(async (ctx, next) =>
{
    if ((!SetupService.IsConfigured(app.Configuration) || SetupService.StartupError != null) && !ctx.Request.Path.StartsWithSegments("/cai-dat")
        && !ctx.Request.Path.StartsWithSegments("/css") && !ctx.Request.Path.StartsWithSegments("/img"))
    {
        ctx.Response.Redirect("/cai-dat");
        return;
    }
    await next();
});

// ---- Header bảo mật + tên miền chuẩn + HTTPS ----
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "SAMEORIGIN";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/admin")) h["X-Robots-Tag"] = "noindex, nofollow";

    if (SetupService.IsConfigured(app.Configuration) && SetupService.StartupError == null && (HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method)))
    {
        var settings = ctx.RequestServices.GetRequiredService<SettingsService>();
        string target = SiteService.CanonicalRedirect(ctx, settings);
        if (target != "") { ctx.Response.Redirect(target, permanent: true); return; }
    }
    await next();
});

app.UseStatusCodePagesWithReExecute("/loi/{0}");

// ---- Chuyển hướng 301: link .aspx web cũ + bảng chuyển hướng (chỉ chạy khi trang không tồn tại) ----
app.Use(async (ctx, next) =>
{
    var path = ctx.Request.Path.Value ?? "/";
    bool get = HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method);
    bool skip = path.StartsWith("/api/") || path.StartsWith("/admin") || path.StartsWith("/loi/");
    // Link .aspx cũ: xử lý ngay, không cần đi qua trang
    if (get && !skip && (path.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase) || path.Equals("/kim-oanh", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/kim-oanh/", StringComparison.OrdinalIgnoreCase)))
    {
        var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
        string? to = await RedirectService.ResolveAsync(db, path, ctx.Request.Query);
        if (to != null) { ctx.Response.Redirect(to, permanent: true); return; }
    }
    await next();
    if (get && !skip && ctx.Response.StatusCode == 404 && !ctx.Response.HasStarted)
    {
        var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
        string? to = await RedirectService.ResolveAsync(db, path, ctx.Request.Query);
        if (to != null) ctx.Response.Redirect(to, permanent: true);
    }
});

// ---- Tệp tĩnh: wwwroot (css, js, ảnh giao diện, admin) + thư mục ảnh tải lên /upload ----
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c =>
    {
        // index.html của Admin không cache (luôn lấy bản mới sau khi cập nhật); tệp có mã băm cache lâu
        if (c.File.Name == "index.html") c.Context.Response.Headers.CacheControl = "no-cache";
        else c.Context.Response.Headers.CacheControl = "public,max-age=604800";
    }
});
string uploadDir = Path.Combine(app.Environment.ContentRootPath, AppConstants.UploadFolder);
Directory.CreateDirectory(uploadDir);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadDir),
    RequestPath = "/" + AppConstants.UploadFolder,
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "public,max-age=2592000"
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();
// Trang quản trị (Vue) - mọi đường dẫn /admin/... trả về index.html
app.MapFallbackToFile("/admin/{*path:nonfile}", "admin/index.html");
app.MapFallbackToFile("/admin", "admin/index.html");
app.MapGet("/admin/", (HttpContext c) => Results.Redirect("/admin/login")).ExcludeFromDescription();
app.MapGet("/health", async (AppDbContext db) =>
    await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok", version = typeof(Program).Assembly.GetName().Version?.ToString(3) }) : Results.StatusCode(503));

app.Run();
