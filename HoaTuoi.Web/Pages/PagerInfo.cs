namespace HoaTuoi.Web.Pages
{
    /// <summary>Phân trang: trang 1 không có ?page (tránh trùng link), các trang sau ?page=n.</summary>
    public class PagerInfo
    {
        public int Page { get; init; }
        public int TotalPages { get; init; }
        public int Total { get; init; }
        public required string BasePath { get; init; }
        /// <summary>Tham số lọc khác giữ lại khi chuyển trang (vd "kieu-dang=bo-hoa").</summary>
        public string? Extra { get; init; }

        public string Url(int page)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(Extra)) parts.Add(Extra);
            if (page > 1) parts.Add("page=" + page);
            return parts.Count == 0 ? BasePath : BasePath + "?" + string.Join("&", parts);
        }

        public static PagerInfo Create(int page, int total, int pageSize, string basePath, string? extra = null) => new()
        {
            Page = page, Total = total, TotalPages = (int)Math.Ceiling(total / (double)Math.Max(1, pageSize)), BasePath = basePath, Extra = extra
        };
    }
}
