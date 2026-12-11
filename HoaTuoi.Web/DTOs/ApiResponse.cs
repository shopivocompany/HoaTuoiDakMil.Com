using HoaTuoi.Web.Utils;

namespace HoaTuoi.Web.DTOs
{
    /// <summary>
    /// Khung phản hồi chung của mọi API (quyết định H15):
    /// { success, message, data, errorCode, errors, requestId, serverTime }.
    /// - errorCode: mã lỗi máy đọc được (STATE_CONFLICT, OTP_INVALID...). Thiếu thì ApiResponseFilter tự điền theo mã HTTP.
    /// - errors: lỗi từng ô nhập { "Email": ["Email không hợp lệ."] }.
    /// - requestId: trùng với cột RequestId trong nhật ký và dòng log file để tra cứu.
    /// </summary>
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public required string Message { get; set; }
        public T? Data { get; set; }
        public string? ErrorCode { get; set; }
        public Dictionary<string, string[]>? Errors { get; set; }
        public string? RequestId { get; set; } = RequestContext.CurrentRequestId;
        public DateTime ServerTime { get; set; } = DateTime.UtcNow;

        public static ApiResponse<T> Ok(string message, T? data) =>
            new() { Success = true, Message = message, Data = data };

        public static ApiResponse<T> Fail(string message, string? errorCode = null) =>
            new() { Success = false, Message = message, Data = default, ErrorCode = errorCode };

        public static ApiResponse<T> Fail(string message, string errorCode, T? data) =>
            new() { Success = false, Message = message, Data = data, ErrorCode = errorCode };
    }

    /// <summary>Mã lỗi dùng chung (file 19 mục 1.1).</summary>
    public static class ErrorCodes
    {
        public const string ValidationFailed = "VALIDATION_FAILED";
        public const string BadRequest = "BAD_REQUEST";
        public const string Unauthenticated = "UNAUTHENTICATED";
        public const string Forbidden = "FORBIDDEN";
        public const string NotFound = "NOT_FOUND";
        public const string StateConflict = "STATE_CONFLICT";
        public const string Duplicate = "DUPLICATE";
        public const string RateLimited = "RATE_LIMITED";
        public const string CaptchaRequired = "CAPTCHA_REQUIRED";
        public const string OtpInvalid = "OTP_INVALID";
        public const string OtpExpired = "OTP_EXPIRED";
        public const string OtpLocked = "OTP_LOCKED";
        public const string AccountLocked = "ACCOUNT_LOCKED";
        public const string FeatureDisabled = "FEATURE_DISABLED";
        public const string MethodDisabled = "METHOD_DISABLED";
        public const string PolicyAcceptanceRequired = "POLICY_ACCEPTANCE_REQUIRED";
        public const string InsufficientBalance = "INSUFFICIENT_BALANCE";
        public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
        public const string InternalError = "INTERNAL_ERROR";

        public static string FromStatus(int status) => status switch
        {
            400 => BadRequest,
            401 => Unauthenticated,
            403 => Forbidden,
            404 => NotFound,
            405 => BadRequest,
            409 => StateConflict,
            415 => BadRequest,
            422 => BadRequest,
            429 => RateLimited,
            503 => ServiceUnavailable,
            >= 500 => InternalError,
            _ => BadRequest
        };
    }
}
