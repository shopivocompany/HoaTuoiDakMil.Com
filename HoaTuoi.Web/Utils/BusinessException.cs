using HoaTuoi.Web.DTOs;

namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Lỗi nghiệp vụ có chủ đích (không phải lỗi hệ thống): GlobalExceptionMiddleware trả về đúng mã HTTP,
    /// errorCode và thông báo tiếng Việt, không ghi log mức Error.
    /// Dùng khi cần thoát sâu trong service, ví dụ: throw new BusinessException(409, "Đơn đã quá hạn nhận.", ErrorCodes.StateConflict).
    /// </summary>
    public class BusinessException : Exception
    {
        public int StatusCode { get; }
        public string ErrorCode { get; }
        /// <summary>Tên ô nhập gây lỗi (vd "slug", "price"): trang quản trị tô đỏ đúng ô đó.</summary>
        public string? Field { get; init; }

        public BusinessException(int statusCode, string message, string? errorCode = null) : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode ?? ErrorCodes.FromStatus(statusCode);
        }
    }
}
