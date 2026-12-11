# Website Hoa Tươi Dakmil (v1.0.1)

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
├─ seed/               dữ liệu web cũ: old_data.json + ảnh upload/ (tự nạp lần chạy đầu)
├─ tools/OldDataExporter/  công cụ xuất dữ liệu từ CSDL cũ ra seed/old_data.json
└─ build.ps1           đóng gói bản chạy + file zip
```

## Đóng gói (trên máy tính)

Cần cài **.NET 10 SDK** và **Node.js 20+**. Mở PowerShell tại thư mục `source`:

```powershell
.\build.ps1
```

Kết quả: thư mục `..\build_public` và file `..\HoaTuoiDakMil-v<phiên bản>.zip`.

## Đưa lên hosting Plesk (Windows)

1. **Hỏi nhà cung cấp hosting** đã cài *ASP.NET Core 10 Hosting Bundle* chưa (bắt buộc).
2. Trong Plesk → **Databases** → tạo CSDL MSSQL **rỗng** và một tài khoản cho nó. Ghi lại: máy chủ, tên CSDL, tài khoản, mật khẩu.
3. Plesk → **File Manager** → vào `httpdocs` → tải file zip lên → **Extract** (giải nén ngay trong `httpdocs`).
4. Plesk → **ASP.NET Settings** (hoặc Dedicated IIS Application Pool): đặt *.NET CLR version* = **No Managed Code**.
5. Mở `https://tên-miền/cai-dat` → nhập thông tin CSDL và mật khẩu Superadmin → **Lưu**.
   Web tự khởi động lại, **tự tạo bảng** và **tự chuyển toàn bộ dữ liệu + ảnh web cũ** (176 sản phẩm, bài viết, trang...).
6. Vào `https://tên-miền/admin/` → đăng nhập `superadmin` với mật khẩu vừa đặt → web bắt đổi mật khẩu ngay lần đầu.
7. Vào **Cấu hình website**: kiểm tra tên web, địa chỉ, hotline, Zalo, Fanpage, mã Google Analytics (GA4).

### Bổ sung / đồng bộ dữ liệu từ web cũ

Admin → **Chuyển dữ liệu web cũ** (chỉ Superadmin):
1. Chọn nguồn **CSDL web cũ**, nhập máy chủ, tên CSDL, tài khoản, mật khẩu của CSDL web cũ (xem trong Plesk → Databases). Mật khẩu không được lưu lại.
2. Bấm **Kiểm tra & so sánh** để xem web cũ có bao nhiêu, web mới đang thiếu bao nhiêu.
3. Bấm **Chuyển dữ liệu**, chế độ **Bổ sung** (an toàn): thêm mục thiếu, điền các ô đang trống, không đè những gì đã sửa.
4. Mục **Ảnh**: nhập địa chỉ web cũ rồi bấm **Tải ảnh còn thiếu**, web tự tải ảnh chưa có về.

Chạy lại bao nhiêu lần cũng không bị trùng. Nên chạy thêm một lần ngay trước khi tắt web cũ để lấy phần mới đăng gần đây.

### Chạy thử trên tên miền tạm

Khi tên miền đang chạy **khác** "Địa chỉ web chính thức" (mục *Cấu hình → Thương hiệu*), web tự:
chặn Google lập chỉ mục (noindex + robots.txt `Disallow: /`) và tắt Google Analytics. Nhờ vậy chạy thử không ảnh hưởng thứ hạng web thật.

### Chuyển sang tên miền chính thức

1. Xóa web cũ trên hosting (nên tải về một bản sao lưu trước).
2. Làm lại các bước 2–7 ở trên trên hosting chính (hoặc trỏ tên miền về hosting thử).
3. Cài chứng chỉ SSL (Let's Encrypt trong Plesk), rồi bật **Bắt buộc HTTPS** trong *Cấu hình → SEO & Thống kê*.
4. Link web cũ (`/kim-oanh/...aspx`, `/kieu-dang/...aspx`, `/y-nghia/...aspx`...) **tự chuyển 301** sang link mới.
5. Vào Google Search Console → gửi `https://tên-miền/sitemap.xml`.

### Cập nhật phiên bản sau

Giải nén bản zip mới **đè lên** `httpdocs`. Ảnh đã tải lên (`upload/`), nhật ký (`logs/`) và cấu hình riêng
(`appsettings.Local.json`) không bị xóa. Dữ liệu web cũ chỉ được nạp khi CSDL **chưa có sản phẩm nào**.

## Phát triển trên máy

```powershell
cd HoaTuoi.Web; dotnet run --urls http://127.0.0.1:5280
```
Lần đầu mở http://127.0.0.1:5280/cai-dat để khai báo CSDL (LocalDB cũng được).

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
