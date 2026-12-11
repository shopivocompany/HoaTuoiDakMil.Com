# Website Hoa Tươi Dakmil (v1.0.2)

Một website gộp chung 3 phần, chạy trên **ASP.NET Core 10 + SQL Server**:

| Phần | Đường dẫn | Công nghệ |
|---|---|---|
| Trang cho khách xem | `/` | Razor Pages (máy chủ dựng sẵn HTML, tốt cho Google) |
| Trang quản trị | `/admin/` | Vue 3 + Tailwind (thư mục `HoaTuoi.Admin`) |
| API cho trang quản trị | `/api/admin/...` | ASP.NET Core Controllers |

## Cấu trúc thư mục

```
source/
├─ HoaTuoi.Web/        web chính (trang khách + API + phục vụ /admin/)
├─ HoaTuoi.Admin/      mã nguồn trang quản trị (build ra HoaTuoi.Web/wwwroot/admin)
└─ build.ps1           đóng gói bản chạy + file zip
```

## Đóng gói (trên máy tính)

Cần cài **.NET 10 SDK** và **Node.js 20+**. Mở PowerShell tại thư mục `source`:

```powershell
.\build.ps1
```

Kết quả: thư mục `..\build_public` và file `..\HoaTuoiDakMil-v<phiên bản>.zip`.

## Hosting đang chạy (Plesk Windows)

Web đã cài trên hosting và đã chuyển xong toàn bộ dữ liệu web cũ. Cấu hình riêng của máy chủ (chuỗi kết nối CSDL,
khóa bí mật) nằm trong tệp `httpdocs/appsettings.Local.json`: tệp này **không** có trong bản build và **không đưa lên git**.
Hãy giữ một bản sao an toàn của tệp này.

Yêu cầu hosting: *ASP.NET Core 10 Hosting Bundle*; Application Pool đặt *.NET CLR version* = **No Managed Code**.

Khi thiếu tệp cấu hình hoặc không kết nối được CSDL, web hiện thông báo lỗi (mã 503) thay vì trang web.

### Chạy thử trên tên miền tạm

Khi tên miền đang chạy **khác** "Địa chỉ web chính thức" (mục *Cấu hình → Thương hiệu*), web tự:
chặn Google lập chỉ mục (noindex + robots.txt `Disallow: /`) và tắt Google Analytics. Nhờ vậy chạy thử không ảnh hưởng thứ hạng web thật.

### Chuyển sang tên miền chính thức

1. Xóa web cũ trên hosting (nên tải về một bản sao lưu trước).
2. Trỏ tên miền về hosting đang chạy web mới. Nếu phải dời sang hosting khác: sao lưu CSDL rồi khôi phục bên hosting mới,
   chép cả thư mục `httpdocs` (gồm `upload/` và `appsettings.Local.json`), rồi sửa chuỗi kết nối trong tệp đó.
3. Cài chứng chỉ SSL (Let's Encrypt trong Plesk), rồi bật **Bắt buộc HTTPS** trong *Cấu hình → SEO & Thống kê*.
4. Link web cũ (`/kim-oanh/...aspx`, `/kieu-dang/...aspx`, `/y-nghia/...aspx`...) **tự chuyển 301** sang link mới.
5. Vào Google Search Console → gửi `https://tên-miền/sitemap.xml`.

### Cập nhật phiên bản sau

Giải nén bản zip mới **đè lên** `httpdocs`. Bản zip không chứa ảnh, nhật ký hay cấu hình riêng nên ảnh đã tải lên
(`upload/`), nhật ký (`logs/`) và `appsettings.Local.json` được giữ nguyên.

## Phát triển trên máy

```powershell
cd HoaTuoi.Web; dotnet run --urls http://127.0.0.1:5280
```
Cần tệp `HoaTuoi.Web/appsettings.Local.json` có `ConnectionStrings:DefaultConnection` và `Jwt:Secret` (≥ 32 ký tự).
CSDL rỗng thì web tự tạo bảng và tài khoản `superadmin` (mật khẩu đầu lấy từ `Setup:SuperAdminPassword`).

Sửa giao diện quản trị (tự tải lại khi sửa code, gọi API sang cổng 5280):
```powershell
cd HoaTuoi.Admin; npm install; npm run dev
```
→ mở http://127.0.0.1:8090/admin/

## Bảo mật

- Chuỗi kết nối CSDL và khóa ký JWT nằm trong `HoaTuoi.Web/appsettings.Local.json` — **không đưa lên git, không nằm trong bản build**.
- Mật khẩu quản trị băm PBKDF2; sai nhiều lần thì khóa tạm; đổi mật khẩu / đổi quyền là đăng xuất các thiết bị khác.
- Mọi thao tác thêm/sửa/xóa trong quản trị được ghi vào **Nhật ký**.
- Trình soạn thảo TinyMCE tự host (giấy phép GPL), không gọi dịch vụ ngoài.
