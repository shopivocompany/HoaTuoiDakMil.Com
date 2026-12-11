namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Danh mục cấu hình website (màn Admin -> Cấu hình). Thêm thông số mới: thêm 1 dòng ở đây,
    /// lần chạy sau tự có giá trị mặc định trong CSDL, không cần sửa SQL.
    /// Kiểu: text | textarea | html | image | bool | number | color | code
    /// </summary>
    public record SettingDef(string Key, string Group, string Label, string Type, string Default, string? Hint = null, bool SadOnly = false);

    public static class SettingKeys
    {
        public const string SiteName = "SITE_NAME";
        public const string ShopName = "SHOP_NAME";
        public const string Slogan = "SITE_SLOGAN";
        public const string Domain = "SITE_DOMAIN";
        public const string SiteUrl = "SITE_URL";
        public const string Logo = "LOGO_PATH";
        public const string Favicon = "FAVICON_PATH";
        public const string OgImage = "OG_IMAGE_PATH";
        public const string PrimaryColor = "PRIMARY_COLOR";
        public const string AccentColor = "ACCENT_COLOR";
        public const string Address = "ADDRESS";
        public const string Hotline = "HOTLINE";
        public const string Email = "EMAIL";
        public const string WorkingHours = "WORKING_HOURS";
        public const string MapEmbedUrl = "MAP_EMBED_URL";
        public const string MapLink = "MAP_LINK";
        public const string GeoLat = "GEO_LAT";
        public const string GeoLng = "GEO_LNG";
        public const string FacebookUrl = "FACEBOOK_PAGE_URL";
        public const string MessengerUsername = "MESSENGER_USERNAME";
        public const string FacebookEmbed = "FACEBOOK_PAGE_EMBED";
        public const string ZaloPhone = "ZALO_PHONE";
        public const string FloatingButtons = "FLOATING_BUTTONS";
        public const string YoutubeUrl = "YOUTUBE_URL";
        public const string TiktokUrl = "TIKTOK_URL";
        public const string HomeTitle = "META_TITLE_HOME";
        public const string MetaDescription = "META_DESCRIPTION";
        public const string MetaKeywords = "META_KEYWORDS";
        public const string Ga4Id = "GA4_ID";
        public const string GoogleVerify = "GOOGLE_SITE_VERIFICATION";
        public const string BingVerify = "BING_SITE_VERIFICATION";
        public const string CustomHead = "CUSTOM_HEAD_HTML";
        public const string CustomBody = "CUSTOM_BODY_HTML";
        public const string ForceHttps = "FORCE_HTTPS";
        public const string FooterHtml = "FOOTER_HTML";
        public const string Copyright = "COPYRIGHT_TEXT";
        public const string ProductsPerPage = "PRODUCTS_PER_PAGE";
        public const string HomeProductCount = "HOME_PRODUCT_COUNT";
        public const string ShowPrice = "SHOW_PRICE";
        public const string PriceEmptyText = "PRICE_EMPTY_TEXT";
        public const string OrderNote = "ORDER_NOTE";
        public const string LoginFailsLock = "LOGIN_FAILS_LOCK";
        public const string LoginLockMinutes = "LOGIN_LOCK_MINUTES";
        public const string AdminSessionHours = "ADMIN_SESSION_HOURS";
    }

    public static class SettingCatalog
    {
        public static readonly string[] Groups = { "Thương hiệu", "Liên hệ", "Facebook & Zalo", "SEO & Thống kê", "Chân trang", "Hiển thị sản phẩm", "Bảo mật" };

        public static readonly List<SettingDef> All = new()
        {
            // ---- Thương hiệu: đổi tên web / tên miền sau này chỉ cần sửa ở đây ----
            new(SettingKeys.SiteName, "Thương hiệu", "Tên website", "text", "Hoa Tươi Dakmil", "Hiện ở tiêu đề trang, logo chữ, chia sẻ Facebook. Trong nội dung bài viết dùng mã {{TEN_WEB}}."),
            new(SettingKeys.ShopName, "Thương hiệu", "Tên cửa hàng", "text", "Shop Hoa Tươi Kim Oanh", "Mã {{TEN_SHOP}} trong nội dung."),
            new(SettingKeys.Slogan, "Thương hiệu", "Khẩu hiệu", "text", "Hoa tươi đẹp - giao tận nơi tại Đức Lập (Đắk Mil cũ)"),
            new(SettingKeys.Domain, "Thương hiệu", "Tên miền hiển thị", "text", "HoaTuoiDakMil.Com", "Chữ hiển thị cho khách, mã {{TEN_MIEN}}."),
            new(SettingKeys.SiteUrl, "Thương hiệu", "Địa chỉ web chính thức", "text", "https://hoatuoidakmil.com",
                "Dùng cho link chuẩn (canonical), sitemap. Khi chạy ở tên miền khác địa chỉ này (tên miền tạm), web tự chặn Google lập chỉ mục để tránh trùng nội dung."),
            new(SettingKeys.Logo, "Thương hiệu", "Logo", "image", "/img/logo.png"),
            new(SettingKeys.Favicon, "Thương hiệu", "Biểu tượng tab (favicon)", "image", "/img/favicon.ico"),
            new(SettingKeys.OgImage, "Thương hiệu", "Ảnh chia sẻ mặc định", "image", "/img/logo.png", "Ảnh hiện khi chia sẻ link trang chủ lên Facebook / Zalo (nên 1200×630)."),
            new(SettingKeys.PrimaryColor, "Thương hiệu", "Màu chủ đạo", "color", "#4d8a1f"),
            new(SettingKeys.AccentColor, "Thương hiệu", "Màu nhấn", "color", "#d6336c"),

            // ---- Liên hệ ----
            new(SettingKeys.Address, "Liên hệ", "Địa chỉ", "text", "109 Nguyễn Tất Thành, xã Đức Lập, tỉnh Lâm Đồng", "Mã {{DIA_CHI}}."),
            new(SettingKeys.Hotline, "Liên hệ", "Hotline chính", "text", "0909 963 345", "Mã {{HOTLINE}}. Hiện ở đầu trang, nút Gọi."),
            new(SettingKeys.Email, "Liên hệ", "Email", "text", "dathoa@hoatuoidakmil.com"),
            new(SettingKeys.WorkingHours, "Liên hệ", "Giờ mở cửa", "text", "", "Ví dụ: 6:30 - 21:00 tất cả các ngày"),
            new(SettingKeys.MapEmbedUrl, "Liên hệ", "Link nhúng bản đồ", "text", "https://www.google.com/maps/d/embed?mid=znURhTpdBhoE.kmTk2wEHP2yE",
                "Google Maps -> Chia sẻ -> Nhúng bản đồ -> chép phần trong src=\"...\"."),
            new(SettingKeys.MapLink, "Liên hệ", "Link mở bản đồ", "text", "https://www.google.com/maps/d/embed?mid=znURhTpdBhoE.kmTk2wEHP2yE", "Link Google Maps của cửa hàng (nút Chỉ đường)."),
            new(SettingKeys.GeoLat, "Liên hệ", "Vĩ độ", "text", "12.45058"),
            new(SettingKeys.GeoLng, "Liên hệ", "Kinh độ", "text", "107.62266"),

            // ---- Facebook & Zalo ----
            new(SettingKeys.FacebookUrl, "Facebook & Zalo", "Link Fanpage", "text", "https://www.facebook.com/hoatuoidakmil/"),
            new(SettingKeys.MessengerUsername, "Facebook & Zalo", "Tên Messenger của Fanpage", "text", "hoatuoidakmil",
                "Phần sau m.me/ (thường trùng tên trong link Fanpage). Để trống thì ẩn nút Messenger."),
            new(SettingKeys.FacebookEmbed, "Facebook & Zalo", "Hiện khung Fanpage ở chân trang", "bool", "true"),
            new(SettingKeys.ZaloPhone, "Facebook & Zalo", "Số Zalo mặc định", "text", "0909963345",
                "Dùng cho nút Zalo khi chưa khai báo người hỗ trợ (Admin -> Người hỗ trợ)."),
            new(SettingKeys.FloatingButtons, "Facebook & Zalo", "Hiện nút nổi Zalo / Gọi / Messenger", "bool", "true"),
            new(SettingKeys.YoutubeUrl, "Facebook & Zalo", "Link YouTube", "text", ""),
            new(SettingKeys.TiktokUrl, "Facebook & Zalo", "Link TikTok", "text", ""),

            // ---- SEO ----
            new(SettingKeys.HomeTitle, "SEO & Thống kê", "Tiêu đề trang chủ", "text", "Hoa Tươi Dakmil - Shop Hoa Kim Oanh, điện hoa Đức Lập (Đắk Mil)"),
            new(SettingKeys.MetaDescription, "SEO & Thống kê", "Mô tả trang chủ", "textarea",
                "Shop Hoa Tươi Kim Oanh (Hoa Tươi Dakmil) chuyên bó hoa, giỏ hoa, lẵng hoa, kệ hoa khai trương, vòng hoa tang lễ, hoa cưới, xe hoa tại xã Đức Lập (Đắk Mil cũ). Giao hoa tận nơi, tư vấn qua Zalo."),
            new(SettingKeys.MetaKeywords, "SEO & Thống kê", "Từ khóa", "textarea",
                "hoa tươi dakmil, hoa tươi đắk mil, hoa tươi đức lập, shop hoa kim oanh, điện hoa đắk mil, lẵng hoa khai trương, vòng hoa tang lễ, hoa cưới, xe hoa"),
            new(SettingKeys.Ga4Id, "SEO & Thống kê", "Mã Google Analytics 4", "text", "", "Dạng G-XXXXXXXXXX. Để trống = không gắn."),
            new(SettingKeys.GoogleVerify, "SEO & Thống kê", "Mã xác minh Google Search Console", "text", "", "Chỉ phần content của thẻ meta google-site-verification."),
            new(SettingKeys.BingVerify, "SEO & Thống kê", "Mã xác minh Bing", "text", ""),
            new(SettingKeys.CustomHead, "SEO & Thống kê", "Mã chèn thêm trong <head>", "code", "", "Chỉ Superadmin. Ví dụ mã Facebook Pixel, Google Tag Manager.", SadOnly: true),
            new(SettingKeys.CustomBody, "SEO & Thống kê", "Mã chèn cuối <body>", "code", "", "Chỉ Superadmin.", SadOnly: true),
            new(SettingKeys.ForceHttps, "SEO & Thống kê", "Bắt buộc HTTPS", "bool", "false", "Chỉ bật SAU KHI tên miền đã có chứng chỉ SSL (Let's Encrypt trên Plesk).", SadOnly: true),

            // ---- Chân trang ----
            new(SettingKeys.FooterHtml, "Chân trang", "Nội dung chân trang", "html",
                "<p><strong>{{TEN_SHOP}}</strong> - {{TEN_WEB}}</p>\n<p>Địa chỉ: {{DIA_CHI}}</p>\n<p>Hotline / Zalo: <a href=\"tel:{{HOTLINE_SO}}\">{{HOTLINE}}</a></p>\n<p>Email: {{EMAIL}}</p>\n<p>Nhận cung cấp sỉ và lẻ hoa tươi, phụ kiện cắm hoa. Giao hoa tận nơi khu vực Đức Lập, Đức Mạnh, Đắk Sắk, Thuận An và lân cận.</p>",
                "Dùng được các mã {{TEN_WEB}}, {{TEN_SHOP}}, {{TEN_MIEN}}, {{HOTLINE}}, {{DIA_CHI}}, {{EMAIL}}, {{NAM}}."),
            new(SettingKeys.Copyright, "Chân trang", "Dòng bản quyền", "text", "© {{NAM}} {{TEN_WEB}} - {{TEN_MIEN}}. Thiết kế bởi <a href=\"https://ivo.vn\" target=\"_blank\" rel=\"noopener\">IVO.VN</a>"),

            // ---- Sản phẩm ----
            new(SettingKeys.ProductsPerPage, "Hiển thị sản phẩm", "Số sản phẩm mỗi trang", "number", "24"),
            new(SettingKeys.HomeProductCount, "Hiển thị sản phẩm", "Số sản phẩm ở trang chủ", "number", "12"),
            new(SettingKeys.ShowPrice, "Hiển thị sản phẩm", "Hiện giá sản phẩm", "bool", "true", "Tắt = mọi sản phẩm hiện chữ \"Liên hệ\"."),
            new(SettingKeys.PriceEmptyText, "Hiển thị sản phẩm", "Chữ thay giá khi chưa nhập giá", "text", "Liên hệ"),
            new(SettingKeys.OrderNote, "Hiển thị sản phẩm", "Ghi chú dưới nút đặt hoa", "textarea",
                "Nhắn Zalo hoặc gọi điện, gửi mã sản phẩm để được tư vấn mẫu, giá và giao hoa tận nơi. Mẫu có thể thay đổi nhẹ theo hoa có sẵn trong ngày."),

            // ---- Bảo mật ----
            new(SettingKeys.LoginFailsLock, "Bảo mật", "Số lần sai mật khẩu thì khóa tạm", "number", "5", SadOnly: true),
            new(SettingKeys.LoginLockMinutes, "Bảo mật", "Thời gian khóa tạm (phút)", "number", "15", SadOnly: true),
            new(SettingKeys.AdminSessionHours, "Bảo mật", "Phiên đăng nhập quản trị tối đa (giờ)", "number", "12", SadOnly: true),
        };

        public static SettingDef? Find(string key) => All.FirstOrDefault(s => s.Key == key);
    }

    /// <summary>Danh sách mã quyền. Superadmin luôn có mọi quyền; chỉ Superadmin quản lý tài khoản quản trị và vai trò.</summary>
    public static class PermissionCatalog
    {
        public const string ProductManage = "PRODUCT_MANAGE";
        public const string CategoryManage = "CATEGORY_MANAGE";
        public const string PostManage = "POST_MANAGE";
        public const string PageManage = "PAGE_MANAGE";
        public const string SlideManage = "SLIDE_MANAGE";
        public const string ContactManage = "CONTACT_MANAGE";
        public const string SettingEdit = "SETTING_EDIT";
        public const string SeoManage = "SEO_MANAGE";
        public const string LogView = "LOG_VIEW";

        public static readonly (string Id, string Name, string Module)[] All =
        {
            (ProductManage, "Thêm / sửa / xóa sản phẩm", "Nội dung"),
            (CategoryManage, "Quản lý kiểu dáng, màu sắc", "Nội dung"),
            (PostManage, "Quản lý ý nghĩa hoa, bài viết", "Nội dung"),
            (PageManage, "Sửa trang giới thiệu, liên hệ, trang tĩnh", "Nội dung"),
            (SlideManage, "Quản lý ảnh trình chiếu trang chủ", "Nội dung"),
            (ContactManage, "Quản lý người hỗ trợ (Zalo, điện thoại)", "Liên hệ"),
            (SettingEdit, "Sửa cấu hình website (tên web, footer, mạng xã hội, SEO)", "Hệ thống"),
            (SeoManage, "Quản lý chuyển hướng 301, thay chữ hàng loạt", "Hệ thống"),
            (LogView, "Xem nhật ký thao tác", "Hệ thống"),
        };
    }
}
