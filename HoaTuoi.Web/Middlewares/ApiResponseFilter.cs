using HoaTuoi.Web.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HoaTuoi.Web.Middlewares
{
    /// <summary>
    /// Tự điền errorCode theo mã HTTP cho các phản hồi lỗi chưa ghi mã (service cũ chỉ trả message),
    /// để mọi phản hồi lỗi đều có errorCode phục vụ phân loại / tìm kiếm.
    /// </summary>
    public class ApiResponseFilter : IAsyncResultFilter
    {
        public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            if (context.Result is ObjectResult { Value: ApiResponse<object> body } result && !body.Success && body.ErrorCode == null)
            {
                int status = result.StatusCode ?? context.HttpContext.Response.StatusCode;
                body.ErrorCode = body.Errors != null ? ErrorCodes.ValidationFailed : ErrorCodes.FromStatus(status);
            }
            await next();
        }
    }
}
