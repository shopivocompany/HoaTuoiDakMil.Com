using HoaTuoi.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HoaTuoi.Web.Pages
{
    public class SetupModel : PageModel
    {
        private readonly IConfiguration _cfg;
        private readonly IWebHostEnvironment _env;
        private readonly IHostApplicationLifetime _life;
        public SetupModel(IConfiguration cfg, IWebHostEnvironment env, IHostApplicationLifetime life) { _cfg = cfg; _env = env; _life = life; }

        [BindProperty] public string Server { get; set; } = "localhost";
        [BindProperty] public string Database { get; set; } = "";
        [BindProperty] public string DbUser { get; set; } = "";
        [BindProperty] public string Password { get; set; } = "";
        [BindProperty] public string AdminPassword { get; set; } = "";
        public string? Error { get; private set; }
        public bool Done { get; private set; }
        public bool Locked => SetupService.IsConfigured(_cfg);

        public void OnGet() => Response.Headers["X-Robots-Tag"] = "noindex";

        public async Task<IActionResult> OnPostAsync()
        {
            if (Locked) return Page();   // đã cài: không cho ghi đè
            if (AdminPassword.Length < 8) { Error = "Mật khẩu quản trị tối thiểu 8 ký tự."; return Page(); }
            string cs = SetupService.BuildConnectionString(Server, Database, DbUser, Password);
            string? err = await SetupService.TestAsync(cs);
            if (err != null) { Error = "Không kết nối được CSDL:\n" + err; return Page(); }
            await SetupService.WriteLocalSettingsAsync(_env.ContentRootPath, cs, AdminPassword);
            Done = true;
            // Dừng ứng dụng: IIS tự chạy lại ở request kế tiếp, lúc đó đọc cấu hình mới + tạo CSDL
            _ = Task.Run(async () => { await Task.Delay(1500); _life.StopApplication(); });
            return Page();
        }
    }
}
