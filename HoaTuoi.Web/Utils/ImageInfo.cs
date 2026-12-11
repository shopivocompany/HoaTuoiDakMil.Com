namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Đọc kích thước ảnh (rộng x cao) từ phần đầu tệp, không cần thư viện xử lý ảnh.
    /// Hỗ trợ JPG, PNG, WEBP. Không đọc được -> (0, 0).
    /// </summary>
    public static class ImageInfo
    {
        public static (int Width, int Height) GetSize(Stream s)
        {
            var buf = new byte[256 * 1024];   // EXIF có thể dài tới 64 KB trước khối SOF
            int n = 0, r;
            while (n < buf.Length && (r = s.Read(buf, n, buf.Length - n)) > 0) n += r;
            var b = buf.AsSpan(0, n);
            if (n < 30) return (0, 0);

            // PNG: IHDR ở byte 16-23 (big-endian)
            if (b[0] == 0x89 && b[1] == 0x50)
                return (BE32(b, 16), BE32(b, 20));

            // WEBP: "RIFF....WEBP" + khối VP8 / VP8L / VP8X
            if (b[0] == 'R' && b[8] == 'W')
            {
                string chunk = System.Text.Encoding.ASCII.GetString(b.Slice(12, 4));
                if (chunk == "VP8 ") return ((b[26] | b[27] << 8) & 0x3FFF, (b[28] | b[29] << 8) & 0x3FFF);
                if (chunk == "VP8L")
                {
                    int bits = b[21] | b[22] << 8 | b[23] << 16 | b[24] << 24;
                    return ((bits & 0x3FFF) + 1, ((bits >> 14) & 0x3FFF) + 1);
                }
                if (chunk == "VP8X") return (1 + (b[24] | b[25] << 8 | b[26] << 16), 1 + (b[27] | b[28] << 8 | b[29] << 16));
                return (0, 0);
            }

            // JPEG: tìm khối SOF0..SOF15 (trừ C4, C8, CC)
            if (b[0] == 0xFF && b[1] == 0xD8)
            {
                int i = 2;
                while (i + 9 < n)
                {
                    if (b[i] != 0xFF) { i++; continue; }
                    byte marker = b[i + 1];
                    if (marker == 0xFF) { i++; continue; }
                    int len = b[i + 2] << 8 | b[i + 3];
                    if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                        return (b[i + 7] << 8 | b[i + 8], b[i + 5] << 8 | b[i + 6]);
                    i += 2 + len;
                }
            }
            return (0, 0);
        }

        private static int BE32(ReadOnlySpan<byte> b, int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
    }
}
