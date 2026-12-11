using System.Text.Json;
using HoaTuoi.Web.Models;
using HoaTuoi.Web.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HoaTuoi.Web.Data
{
    /// <summary>
    /// CSDL của website. Mọi thêm / sửa / xóa qua SaveChanges tự ghi vào Admin_Logs
    /// (người làm, dữ liệu trước / sau, IP) - cơ chế bóc từ CorePlatform.
    /// </summary>
    public class AppDbContext : DbContext
    {
        private readonly IHttpContextAccessor? _http;

        public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor? http = null) : base(options)
        {
            _http = http;
        }

        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Permission> Permissions => Set<Permission>();
        public DbSet<Role_Permission> Role_Permissions => Set<Role_Permission>();
        public DbSet<Admin_Log> Admin_Logs => Set<Admin_Log>();
        public DbSet<Login_History> Login_Histories => Set<Login_History>();
        public DbSet<System_Config> System_Configs => Set<System_Config>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Post> Posts => Set<Post>();
        public DbSet<Page> Pages => Set<Page>();
        public DbSet<Slide> Slides => Set<Slide>();
        public DbSet<Support_Contact> Support_Contacts => Set<Support_Contact>();
        public DbSet<Url_Redirect> Url_Redirects => Set<Url_Redirect>();

        /// <summary>Tắt ghi nhật ký tự động (dùng khi nạp dữ liệu web cũ hàng loạt).</summary>
        public bool AuditDisabled { get; set; }

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<Role_Permission>().HasKey(x => new { x.RoleId, x.PermissionId });
            b.Entity<Admin>().HasIndex(x => x.Username).IsUnique();
            b.Entity<Category>().HasIndex(x => new { x.Type, x.Slug }).IsUnique();
            b.Entity<Product>().HasIndex(x => x.Slug);
            b.Entity<Product>().HasIndex(x => new { x.IsActive, x.StyleId });
            b.Entity<Product>().HasIndex(x => new { x.IsActive, x.ColorId });
            b.Entity<Post>().HasIndex(x => new { x.Type, x.Slug }).IsUnique();
            b.Entity<Page>().HasIndex(x => x.Slug).IsUnique();
            b.Entity<Url_Redirect>().HasIndex(x => x.FromPath).IsUnique();
            b.Entity<Admin_Log>().HasIndex(x => x.CreatedAt);
            b.Entity<Login_History>().HasIndex(x => x.CreatedAt);
            base.OnModelCreating(b);
        }

        // ===================================================================
        // NHẬT KÝ TỰ ĐỘNG
        // ===================================================================
        private static readonly HashSet<Type> Excluded = new() { typeof(Admin_Log), typeof(Login_History) };
        private static readonly HashSet<string> SensitiveProps = new(StringComparer.OrdinalIgnoreCase) { "PasswordHash" };
        // Cột đếm lượt xem thay đổi liên tục: không ghi nhật ký
        private static readonly HashSet<string> NoiseProps = new(StringComparer.OrdinalIgnoreCase) { "ViewCount", "HitCount", "LastHitAt", "LastLoginAt" };

        private sealed class Pending
        {
            public string Action = "";
            public string Table = "";
            public string RecordId = "0";
            public string? Old;
            public string? New;
            public EntityEntry? AddedEntry;
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            var pending = Collect();
            if (pending.Count == 0) return base.SaveChanges(acceptAllChangesOnSuccess);
            using var tx = Database.CurrentTransaction == null ? Database.BeginTransaction() : null;
            int n = base.SaveChanges(acceptAllChangesOnSuccess);
            Write(pending);
            base.SaveChanges(acceptAllChangesOnSuccess);
            tx?.Commit();
            return n;
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
        {
            var pending = Collect();
            if (pending.Count == 0) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
            await using var tx = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync(ct) : null;
            int n = await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
            Write(pending);
            await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
            if (tx != null) await tx.CommitAsync(ct);
            return n;
        }

        private List<Pending> Collect()
        {
            var list = new List<Pending>();
            if (AuditDisabled) return list;
            ChangeTracker.DetectChanges();
            foreach (var e in ChangeTracker.Entries().ToList())
            {
                if (e.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;
                if (Excluded.Contains(e.Entity.GetType())) continue;
                var p = new Pending { Action = e.State.ToString(), Table = e.Metadata.GetTableName() ?? e.Entity.GetType().Name };
                switch (e.State)
                {
                    case EntityState.Added:
                        p.AddedEntry = e;
                        break;
                    case EntityState.Deleted:
                        p.RecordId = Key(e);
                        p.Old = All(e, true);
                        break;
                    case EntityState.Modified:
                        var o = new Dictionary<string, object?>();
                        var nv = new Dictionary<string, object?>();
                        foreach (var prop in e.Properties)
                        {
                            if (!prop.IsModified || Equals(prop.OriginalValue, prop.CurrentValue)) continue;
                            string name = prop.Metadata.Name;
                            if (NoiseProps.Contains(name) || name == "UpdatedAt") continue;
                            bool s = SensitiveProps.Contains(name);
                            o[name] = s ? "***" : prop.OriginalValue;
                            nv[name] = s ? "***" : prop.CurrentValue;
                        }
                        if (o.Count == 0) continue;
                        p.RecordId = Key(e);
                        p.Old = JsonSerializer.Serialize(o);
                        p.New = JsonSerializer.Serialize(nv);
                        break;
                }
                list.Add(p);
            }
            return list;
        }

        private void Write(List<Pending> pending)
        {
            var ctx = _http?.HttpContext;
            int? adminId = ctx?.User.GetAdminId();
            string? ip = ctx?.Connection.RemoteIpAddress?.ToString();
            string? ua = ctx?.Request.Headers.UserAgent.ToString();
            if (ua is { Length: > 300 }) ua = ua[..300];
            foreach (var p in pending)
            {
                Admin_Logs.Add(new Admin_Log
                {
                    AdminId = adminId,
                    ActionType = p.Action,
                    TableName = p.Table,
                    RecordId = p.AddedEntry != null ? Key(p.AddedEntry) : p.RecordId,
                    OldValues = p.Old,
                    NewValues = p.AddedEntry != null ? All(p.AddedEntry, false) : p.New,
                    IpAddress = ip,
                    UserAgent = ua,
                    RequestId = RequestContext.CurrentRequestId
                });
            }
        }

        private static string Key(EntityEntry e)
        {
            string id = string.Join("|", e.Properties.Where(p => p.Metadata.IsPrimaryKey()).Select(p => p.CurrentValue?.ToString() ?? ""));
            return id.Length > 100 ? id[..100] : (id == "" ? "0" : id);
        }

        private static string All(EntityEntry e, bool original)
        {
            var d = new Dictionary<string, object?>();
            foreach (var p in e.Properties)
            {
                object? v = original ? p.OriginalValue : p.CurrentValue;
                // Nội dung HTML dài: chỉ ghi 500 ký tự đầu cho gọn
                if (v is string s && s.Length > 500) v = s[..500] + "…";
                d[p.Metadata.Name] = v != null && SensitiveProps.Contains(p.Metadata.Name) ? "***" : v;
            }
            return JsonSerializer.Serialize(d);
        }
    }
}
