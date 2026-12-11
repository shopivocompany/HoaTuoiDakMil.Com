using HoaTuoi.Web.Utils;

namespace HoaTuoi.Web.Middlewares
{
    /// <summary>
    /// Gắn requestId cho mỗi request: lấy từ header X-Request-Id (nếu web gửi, tối đa 64 ký tự chữ/số/-)
    /// hoặc tự sinh; trả lại ở header X-Request-Id và trong thân phản hồi (ApiResponse.requestId).
    /// </summary>
    public class RequestIdMiddleware
    {
        private readonly RequestDelegate _next;
        public RequestIdMiddleware(RequestDelegate next) => _next = next;

        public async Task Invoke(HttpContext context, ILogger<RequestIdMiddleware> logger)
        {
            string? incoming = context.Request.Headers["X-Request-Id"].FirstOrDefault();
            string id = !string.IsNullOrWhiteSpace(incoming) && incoming.Length <= 64 && incoming.All(c => char.IsLetterOrDigit(c) || c == '-')
                ? incoming
                : RequestContext.NewId();

            RequestContext.CurrentRequestId = id;
            context.TraceIdentifier = id;
            context.Response.Headers["X-Request-Id"] = id;

            using (logger.BeginScope(new Dictionary<string, object> { ["RequestId"] = id }))
            {
                await _next(context);
            }
        }
    }
}
