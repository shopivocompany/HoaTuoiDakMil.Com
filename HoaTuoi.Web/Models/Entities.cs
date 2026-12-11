using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HoaTuoi.Web.Models
{
    // =====================================================================
    // QUẢN TRỊ (bóc từ CorePlatform / HoaGan): tài khoản, vai trò, quyền, nhật ký, cấu hình
    // =====================================================================

    [Table("Admins")]
    public class Admin
    {
        [Key] public int AdminId { get; set; }
        [MaxLength(50)] public required string Username { get; set; }
        [MaxLength(200)] public required string PasswordHash { get; set; }
        [MaxLength(100)] public required string FullName { get; set; }
        [MaxLength(150)] public string? Email { get; set; }
        [MaxLength(20)] public string? Phone { get; set; }
        public int RoleId { get; set; }                 // 1 = Superadmin (duy nhất, toàn quyền)
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; }
        public bool MustChangePassword { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int TokenVersion { get; set; }           // Tăng lên để hủy mọi phiên đăng nhập cũ
    }

    [Table("Roles")]
    public class Role
    {
        [Key] public int RoleId { get; set; }
        [MaxLength(100)] public required string RoleName { get; set; }
        [MaxLength(300)] public string? Description { get; set; }
        public bool IsDeleted { get; set; }
        public int SortOrder { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    [Table("Permissions")]
    public class Permission
    {
        [Key, MaxLength(50)] public required string PermissionId { get; set; }
        [MaxLength(150)] public required string PermissionName { get; set; }
        [MaxLength(50)] public required string Module { get; set; }
        public int SortOrder { get; set; }
    }

    [Table("Role_Permissions")]
    public class Role_Permission
    {
        public int RoleId { get; set; }
        [MaxLength(50)] public required string PermissionId { get; set; }
    }

    [Table("Admin_Logs")]
    public class Admin_Log
    {
        [Key] public long LogId { get; set; }
        public int? AdminId { get; set; }
        [MaxLength(50)] public required string ActionType { get; set; }  // Added | Modified | Deleted | LOGIN...
        [MaxLength(100)] public required string TableName { get; set; }
        [MaxLength(100)] public required string RecordId { get; set; }
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        [MaxLength(50)] public string? IpAddress { get; set; }
        [MaxLength(300)] public string? UserAgent { get; set; }
        [MaxLength(64)] public string? RequestId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    [Table("Login_Histories")]
    public class Login_History
    {
        [Key] public long LoginId { get; set; }
        public int? AdminId { get; set; }
        [MaxLength(50)] public string? Username { get; set; }
        public bool IsSuccess { get; set; }
        [MaxLength(50)] public string? IpAddress { get; set; }
        [MaxLength(300)] public string? UserAgent { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>Cấu hình website dạng khóa - giá trị. Danh mục khóa nằm ở Utils/SettingCatalog.cs.</summary>
    [Table("System_Configs")]
    public class System_Config
    {
        [Key, MaxLength(100)] public required string ConfigKey { get; set; }
        public required string ConfigValue { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    // =====================================================================
    // NỘI DUNG WEBSITE
    // =====================================================================

    public static class CategoryTypes
    {
        public const string Style = "STYLE";       // Kiểu dáng (bó, giỏ, lẵng...)   -> /kieu-dang/{slug}
        public const string Color = "COLOR";       // Màu sắc                       -> /mau-sac/{slug}
        public const string Occasion = "OCCASION"; // Dịp / chủ đề (dữ liệu tChuDe cũ, chưa hiển thị)
    }

    [Table("Categories")]
    public class Category
    {
        [Key] public int CategoryId { get; set; }
        [MaxLength(20)] public required string Type { get; set; }
        [MaxLength(150)] public required string Name { get; set; }
        [MaxLength(180)] public required string Slug { get; set; }
        public string? Description { get; set; }        // HTML
        [MaxLength(300)] public string? ImagePath { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        [MaxLength(200)] public string? SeoTitle { get; set; }
        [MaxLength(500)] public string? SeoDescription { get; set; }
        public int? OldId { get; set; }                 // ID ở web cũ (để chuyển hướng 301 link .aspx cũ)
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    [Table("Products")]
    public class Product
    {
        /// <summary>Giữ nguyên ID của web cũ = "Mã sản phẩm" (MS) mà khách đã quen.</summary>
        [Key] public int ProductId { get; set; }
        [MaxLength(200)] public required string Name { get; set; }           // Tên đầy đủ: "Bó hoa Sinh nhật Màu Hồng"
        [MaxLength(230)] public required string Slug { get; set; }
        public int? StyleId { get; set; }
        public int? ColorId { get; set; }
        [Column(TypeName = "decimal(18,0)")] public decimal? Price { get; set; }        // Trống = "Liên hệ"
        [Column(TypeName = "decimal(18,0)")] public decimal? OldPrice { get; set; }     // Giá gạch (tùy chọn)
        [MaxLength(300)] public string? Summary { get; set; }
        public string? Description { get; set; }        // HTML
        [MaxLength(300)] public string? ImagePath { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; }
        public int ViewCount { get; set; }
        [MaxLength(200)] public string? SeoTitle { get; set; }
        [MaxLength(500)] public string? SeoDescription { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public static class PostTypes
    {
        public const string Meaning = "MEANING";   // Ý nghĩa hoa  -> /y-nghia/{slug}
        public const string Article = "ARTICLE";   // Bài viết     -> /bai-viet/{slug}
    }

    [Table("Posts")]
    public class Post
    {
        [Key] public int PostId { get; set; }
        [MaxLength(20)] public required string Type { get; set; }
        [MaxLength(200)] public required string Title { get; set; }
        [MaxLength(230)] public required string Slug { get; set; }
        public string? Summary { get; set; }
        public string? Content { get; set; }            // HTML
        [MaxLength(300)] public string? ImagePath { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public int ViewCount { get; set; }
        [MaxLength(200)] public string? SeoTitle { get; set; }
        [MaxLength(500)] public string? SeoDescription { get; set; }
        public int? OldId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>Trang tĩnh: giới thiệu, liên hệ, đoạn giới thiệu trang chủ, chính sách...</summary>
    [Table("Pages")]
    public class Page
    {
        [Key] public int PageId { get; set; }
        [MaxLength(100)] public required string Slug { get; set; }        // "gioi-thieu" -> /gioi-thieu
        [MaxLength(200)] public required string Title { get; set; }
        public string? Content { get; set; }
        public bool ShowInMenu { get; set; }
        public bool ShowInFooter { get; set; }
        public bool IsSystem { get; set; }              // trang-chu, gioi-thieu, lien-he: không xóa được
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        [MaxLength(200)] public string? SeoTitle { get; set; }
        [MaxLength(500)] public string? SeoDescription { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    [Table("Slides")]
    public class Slide
    {
        [Key] public int SlideId { get; set; }
        [MaxLength(200)] public required string Title { get; set; }
        [MaxLength(300)] public string? ImagePath { get; set; }
        [MaxLength(300)] public string? LinkUrl { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Người hỗ trợ: chủ shop, nhân viên... hiện ở nút nổi Zalo / Gọi và trang Liên hệ.</summary>
    [Table("Support_Contacts")]
    public class Support_Contact
    {
        [Key] public int ContactId { get; set; }
        [MaxLength(100)] public required string Name { get; set; }
        [MaxLength(100)] public string? Title { get; set; }          // "Chủ shop", "Tư vấn"...
        [MaxLength(20)] public string? Phone { get; set; }
        [MaxLength(20)] public string? ZaloPhone { get; set; }
        public bool ShowInFloating { get; set; } = true;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Chuyển hướng 301 do quản trị đặt hoặc tự sinh khi đổi đường dẫn.</summary>
    [Table("Url_Redirects")]
    public class Url_Redirect
    {
        [Key] public int RedirectId { get; set; }
        [MaxLength(400)] public required string FromPath { get; set; }    // chữ thường, không có domain
        [MaxLength(400)] public required string ToPath { get; set; }
        public int HitCount { get; set; }
        public DateTime? LastHitAt { get; set; }
        public bool IsAuto { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
