namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Mã yêu cầu (requestId) của request đang xử lý. Middleware RequestIdMiddleware đặt giá trị ở đầu mỗi request,
    /// ApiResponse và nhật ký đọc lại để cùng một mã xuất hiện ở phản hồi, Admin_Logs và log file.
    /// </summary>
    public static class RequestContext
    {
        private static readonly AsyncLocal<string?> _requestId = new();

        public static string? CurrentRequestId
        {
            get => _requestId.Value;
            set => _requestId.Value = value;
        }

        public static string NewId() => Guid.NewGuid().ToString("N")[..16];
    }
}
