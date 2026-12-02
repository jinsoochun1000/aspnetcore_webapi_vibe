using Microsoft.EntityFrameworkCore;
using TutorialBoard.Shared.Models;

namespace TutorialBoard.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Post> Posts => Set<Post>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("USERS");
                entity.HasKey(e => e.UserId);

                entity.Property(e => e.UserId).HasColumnName("USER_ID").ValueGeneratedOnAdd();
                entity.Property(e => e.Username).HasColumnName("USERNAME").HasMaxLength(50).IsRequired();
                entity.Property(e => e.PasswordHash).HasColumnName("PASSWORD_HASH").HasMaxLength(256).IsRequired();
                entity.Property(e => e.FullName).HasColumnName("FULL_NAME").HasMaxLength(50).IsRequired();
                entity.Property(e => e.Email).HasColumnName("EMAIL").HasMaxLength(100);
                entity.Property(e => e.PhoneNumber).HasColumnName("PHONE_NUMBER").HasMaxLength(20);
                entity.Property(e => e.Role).HasColumnName("ROLE").HasMaxLength(20).IsRequired();
                entity.Property(e => e.IsActive).HasColumnName("IS_ACTIVE").IsRequired();
                entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT").IsRequired();
                entity.Property(e => e.UpdatedAt).HasColumnName("UPDATED_AT");

                entity.HasIndex(e => e.Username).IsUnique();
            });

            modelBuilder.Entity<Post>(entity =>
            {
                entity.ToTable("POSTS");
                entity.HasKey(e => e.PostId);

                entity.Property(e => e.PostId).HasColumnName("POST_ID").ValueGeneratedOnAdd();
                entity.Property(e => e.Title).HasColumnName("TITLE").HasMaxLength(200).IsRequired();
                entity.Property(e => e.Content).HasColumnName("CONTENT").HasMaxLength(4000).IsRequired();
                entity.Property(e => e.AuthorId).HasColumnName("AUTHOR_ID").IsRequired();
                entity.Property(e => e.AuthorName).HasColumnName("AUTHOR_NAME").HasMaxLength(50).IsRequired();
                entity.Property(e => e.ViewCount).HasColumnName("VIEW_COUNT").IsRequired();
                entity.Property(e => e.CreatedAt).HasColumnName("CREATED_AT").IsRequired();
                entity.Property(e => e.UpdatedAt).HasColumnName("UPDATED_AT");

                entity.HasOne(e => e.Author)
                      .WithMany()
                      .HasForeignKey(e => e.AuthorId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
