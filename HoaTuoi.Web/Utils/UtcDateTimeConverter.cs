using System.Text.Json;
using System.Text.Json.Serialization;

namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Toàn bộ thời gian trong DB được lưu theo giờ UTC, nhưng EF đọc ra DateTime không kèm múi giờ
    /// (Kind = Unspecified) nên JSON trả về thiếu hậu tố "Z" và trình duyệt hiểu nhầm là giờ địa phương.
    /// Converter này luôn gắn cờ UTC khi trả JSON ("2026-10-13T08:15:30Z") để trình duyệt tự đổi sang giờ của người xem.
    /// Chiều đọc (request) giữ nguyên hành vi mặc định, không ảnh hưởng ngày sinh hay dữ liệu gửi lên.
    /// </summary>
    public class UtcDateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => reader.GetDateTime();

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            DateTime utc = value.Kind == DateTimeKind.Local
                ? value.ToUniversalTime()
                : DateTime.SpecifyKind(value, DateTimeKind.Utc);

            writer.WriteStringValue(utc);
        }
    }
}
