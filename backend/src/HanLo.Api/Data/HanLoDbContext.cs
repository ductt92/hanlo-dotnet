using HanLo.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Data;

public class HanLoDbContext(DbContextOptions<HanLoDbContext> options) : DbContext(options)
{
    public DbSet<Level> Levels => Set<Level>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Word> Words => Set<Word>();
    public DbSet<GrammarPoint> GrammarPoints => Set<GrammarPoint>();
    public DbSet<Dialog> Dialogs => Set<Dialog>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();
    public DbSet<ReviewCard> ReviewCards => Set<ReviewCard>();
    public DbSet<StudyDay> StudyDays => Set<StudyDay>();
    public DbSet<SyncDoc> SyncDocs => Set<SyncDoc>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Bảng docs: dữ liệu đồng bộ của app React, cùng hợp đồng với bản Node/Go
        b.Entity<SyncDoc>(e =>
        {
            e.HasKey(x => x.Key);
            e.Property(x => x.Data).IsRequired();
            if (Database.IsNpgsql())
            {
                // Trên PostgreSQL dùng chung đúng bảng public.docs của bản Node/Go (cùng tên cột, data jsonb),
                // nên đổi qua lại Node ↔ Go ↔ .NET không mất dữ liệu. Bảng do Postgres.EnsureDocsTable tạo, không nằm trong model tạo bảng.
                e.ToTable("docs", "public", t => t.ExcludeFromMigrations());
                e.Property(x => x.Key).HasColumnName("key");
                e.Property(x => x.Data).HasColumnName("data").HasColumnType("jsonb");
                e.Property(x => x.Version).HasColumnName("version");
                e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            }
            else
            {
                e.ToTable("Docs");
                e.Property(x => x.Key).HasMaxLength(50);
            }
        });

        // Trên PostgreSQL các bảng còn lại nằm trong schema riêng "hanlo", để ở chung cơ sở dữ liệu với bản Node/Go
        if (Database.IsNpgsql()) b.HasDefaultSchema("hanlo");

        b.Entity<Level>(e =>
        {
            e.HasKey(x => x.Number);
            e.Property(x => x.Number).ValueGeneratedNever();
            e.Property(x => x.Hanzi).HasMaxLength(10);
            e.Property(x => x.Name).HasMaxLength(50);
            e.Property(x => x.Summary).HasMaxLength(200);
            e.Property(x => x.Stage).HasMaxLength(30);
            e.Property(x => x.Source).HasMaxLength(100);
        });

        b.Entity<Lesson>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Zh).HasMaxLength(200);
            e.HasIndex(x => new { x.LevelNumber, x.No }).IsUnique();
            e.HasOne<Level>().WithMany(l => l.Lessons).HasForeignKey(x => x.LevelNumber).OnDelete(DeleteBehavior.Restrict);
            // Mục tiêu bài (List<string>) và lời giảng lưu dạng JSON trong cột: luôn đọc cùng bài, không cần truy vấn riêng
            e.OwnsOne(x => x.Lecture, o => o.ToJson());
        });

        b.Entity<Word>(e =>
        {
            e.Property(x => x.LessonId).HasMaxLength(10);
            e.Property(x => x.Hanzi).HasMaxLength(30);
            e.Property(x => x.Pinyin).HasMaxLength(100);
            e.Property(x => x.PinyinPlain).HasMaxLength(100);
            e.Property(x => x.HanViet).HasMaxLength(100);
            e.Property(x => x.Meaning).HasMaxLength(500);
            e.HasOne(x => x.Lesson).WithMany(l => l.Words).HasForeignKey(x => x.LessonId);
            // Tra từ: theo chữ Hán, theo pinyin không dấu (tiền tố), lọc theo cấp
            e.HasIndex(x => x.Hanzi);
            e.HasIndex(x => x.PinyinPlain);
            e.HasIndex(x => new { x.LevelNumber, x.LessonId, x.Order });
        });

        b.Entity<GrammarPoint>(e =>
        {
            e.Property(x => x.LessonId).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(300);
            e.HasOne<Lesson>().WithMany(l => l.GrammarPoints).HasForeignKey(x => x.LessonId);
            e.OwnsMany(x => x.Examples, o => o.ToJson());
        });

        b.Entity<Dialog>(e =>
        {
            e.Property(x => x.LessonId).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasOne<Lesson>().WithMany(l => l.Dialogs).HasForeignKey(x => x.LessonId);
            e.OwnsMany(x => x.Lines, o => o.ToJson());
        });

        b.Entity<AppUser>(e =>
        {
            e.ToTable("Users");
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.DisplayName).HasMaxLength(100);
            e.Property(x => x.PasswordHash).HasMaxLength(100);
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<LessonProgress>(e =>
        {
            e.HasKey(x => new { x.UserId, x.LessonId });
            e.Property(x => x.LessonId).HasMaxLength(10);
            e.Ignore(x => x.IsDone);
            e.Ignore(x => x.DoneCount);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Lesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ReviewCard>(e =>
        {
            e.HasKey(x => new { x.UserId, x.WordId });
            // Lấy thẻ đến hạn của một người: WHERE UserId = @u AND Due <= @now ORDER BY Due
            e.HasIndex(x => new { x.UserId, x.Due });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Word).WithMany().HasForeignKey(x => x.WordId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<StudyDay>(e =>
        {
            e.HasKey(x => new { x.UserId, x.Date });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // Mọi DateTime lưu và đọc là UTC (SQLite không giữ Kind, API trả về có hậu tố Z)
        var utc = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        foreach (var prop in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties()).Where(p => p.ClrType == typeof(DateTime)))
            prop.SetValueConverter(utc);
    }
}
