// Xuất toàn bộ dữ liệu web cũ (CSDL hoatuoidakmil) ra tệp seed/old_data.json để web mới tự nạp.
// Cách dùng:
//   1. Khôi phục tệp .bak vào SQL Server / LocalDB (xem README mục "Chuyển dữ liệu web cũ").
//   2. dotnet run -- "Server=(localdb)\MSSQLLocalDB;Database=HtdmOld_Tmp;Trusted_Connection=True;TrustServerCertificate=True" "..\..\seed\old_data.json"
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Data.SqlClient;

if (args.Length < 2) { Console.WriteLine("Cần 2 tham số: <chuỗi kết nối CSDL cũ> <đường dẫn tệp json xuất ra>"); return 1; }
await using var cn = new SqlConnection(args[0]);
await cn.OpenAsync();

async Task<List<Dictionary<string, object?>>> Read(string sql)
{
    var list = new List<Dictionary<string, object?>>();
    await using var cmd = new SqlCommand(sql, cn);
    await using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
    {
        var d = new Dictionary<string, object?>();
        for (int i = 0; i < r.FieldCount; i++) d[r.GetName(i)] = r.IsDBNull(i) ? null : r.GetValue(i);
        list.Add(d);
    }
    return list;
}

var pack = new Dictionary<string, object>
{
    ["KieuDang"] = await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tKieuDang"),
    ["MauSac"] = await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tMauSac"),
    ["ChuDe"] = await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tChuDe"),
    ["SanPham"] = await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus,cMauSac,cKieuDang FROM tSanPham"),
    ["YNghia"] = await Read("SELECT ID,cTitle,CAST(cIntro AS nvarchar(max)) cIntro,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tYNghia"),
    ["BaiViet"] = await Read("SELECT ID,cTitle,CAST(cContent AS nvarchar(max)) cContent,cImage,cSort,cStatus FROM tBaiViet"),
    ["Slide"] = await Read("SELECT ID,cTitle,cImage,cSort,cStatus FROM tSlide"),
    ["Page"] = await Read("SELECT 0 ID,cZone,cTitle,CAST(cContent AS nvarchar(max)) cContent FROM tPage"),
};
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(pack, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
foreach (var (k, v) in pack) Console.WriteLine($"{k}: {((System.Collections.ICollection)v).Count} dòng");
Console.WriteLine("Đã ghi " + Path.GetFullPath(args[1]));
return 0;
