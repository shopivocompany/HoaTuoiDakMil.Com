using HoaTuoi.Web.Utils;

namespace HoaTuoi.Web.Services
{
    /// <summary>
    /// Lưu ảnh tải lên vào thư mục upload/{nhóm}/. Kiểm tra loại tệp bằng NỘI DUNG (không tin đuôi tệp),
    /// tên tệp theo tên nội dung (tốt cho SEO ảnh), thêm số ngẫu nhiên để không ghi đè.
    /// </summary>
    public class MediaService
    {
        private static readonly string[] Folders = { "hoa", "kieu-dang", "mau-sac", "y-nghia", "bai-viet", "slide", "trang", "chung" };
        public const long MaxBytes = 10 * 1024 * 1024;
        private readonly IWebHostEnvironment _env;

        public MediaService(IWebHostEnvironment env) => _env = env;

        public string UploadRoot => Path.Combine(_env.ContentRootPath, AppConstants.UploadFolder);

        public async Task<string> SaveImageAsync(IFormFile file, string folder, string? nameHint)
        {
            if (!Folders.Contains(folder)) folder = "chung";
            if (file.Length == 0) throw new BusinessException(400, "Tệp rỗng.");
            if (file.Length > MaxBytes) throw new BusinessException(400, "Ảnh quá lớn (tối đa 10 MB).");

            await using var input = file.OpenReadStream();
            var head = new byte[16];
            int n = await input.ReadAsync(head.AsMemory(0, 16));
            string? ext = Sniff(head, n) ?? throw new BusinessException(400, "Chỉ nhận ảnh JPG, PNG, GIF, WEBP.");
            input.Position = 0;

            string baseName = Slug.From(string.IsNullOrWhiteSpace(nameHint) ? Path.GetFileNameWithoutExtension(file.FileName) : nameHint, 80);
            if (baseName == "") baseName = "anh";
            string fileName = $"{baseName}-{Guid.NewGuid().ToString("N")[..6]}{ext}";
            string dir = Path.Combine(UploadRoot, folder);
            Directory.CreateDirectory(dir);
            await using (var output = File.Create(Path.Combine(dir, fileName)))
                await input.CopyToAsync(output);
            return $"/{AppConstants.UploadFolder}/{folder}/{fileName}";
        }

        private static string? Sniff(byte[] b, int n)
        {
            if (n >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (n >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
            if (n >= 6 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F') return ".gif";
            if (n >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return ".webp";
            return null;
        }

        /// <summary>Danh sách ảnh trong 1 thư mục (thư viện ảnh của trình soạn thảo).</summary>
        public List<object> List(string folder, int take = 200)
        {
            if (!Folders.Contains(folder)) folder = "chung";
            string dir = Path.Combine(UploadRoot, folder);
            if (!Directory.Exists(dir)) return new();
            return new DirectoryInfo(dir).GetFiles().OrderByDescending(f => f.LastWriteTimeUtc).Take(take)
                .Select(f => (object)new { url = $"/{AppConstants.UploadFolder}/{folder}/{f.Name}", name = f.Name, size = f.Length, time = f.LastWriteTimeUtc })
                .ToList();
        }
    }
}
