using Forum_App.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Forum_App.Data
{
    public class ForumDbContext : IdentityDbContext<ApplicationUser>
    {
        public ForumDbContext(DbContextOptions<ForumDbContext> options) : base(options)
        {
        }

        
        public DbSet<Category> Categories { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<PrivateMessage> PrivateMessages { get; set; }
        public DbSet<Report> Reports { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            
            
            
            builder.Entity<Category>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Description).HasMaxLength(500);
                entity.HasIndex(c => c.DisplayOrder);
                
                
                entity.HasMany(c => c.Topics)
                    .WithOne(t => t.Category)
                    .HasForeignKey(t => t.CategoryId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            
            builder.Entity<Topic>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Name).IsRequired().HasMaxLength(100);
                entity.Property(t => t.Description).HasMaxLength(500);
                entity.HasIndex(t => new { t.CategoryId, t.DisplayOrder });
                
                
                entity.HasMany(t => t.Posts)
                    .WithOne(p => p.Topic)
                    .HasForeignKey(p => p.TopicId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            
            builder.Entity<Post>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Title).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Content).IsRequired();
                entity.Property(p => p.UserId).IsRequired();
                entity.HasIndex(p => new { p.TopicId, p.CreatedAt });
                entity.HasIndex(p => p.UserId);
                
                
                entity.HasOne(p => p.User)
                    .WithMany(u => u.Posts)
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                
                
                entity.HasMany(p => p.Comments)
                    .WithOne(c => c.Post)
                    .HasForeignKey(c => c.PostId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                
                entity.HasMany(p => p.Reports)
                    .WithOne(r => r.Post)
                    .HasForeignKey(r => r.PostId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            
            builder.Entity<Comment>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Content).IsRequired();
                entity.Property(c => c.UserId).IsRequired();
                entity.HasIndex(c => new { c.PostId, c.CreatedAt });
                entity.HasIndex(c => c.UserId);
                
                
                entity.HasOne(c => c.User)
                    .WithMany(u => u.Comments)
                    .HasForeignKey(c => c.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                
                
                entity.HasMany(c => c.Reports)
                    .WithOne(r => r.Comment)
                    .HasForeignKey(r => r.CommentId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            
            builder.Entity<PrivateMessage>(entity =>
            {
                entity.HasKey(pm => pm.Id);
                entity.Property(pm => pm.Subject).IsRequired().HasMaxLength(200);
                entity.Property(pm => pm.Content).IsRequired();
                entity.Property(pm => pm.FromUserId).IsRequired();
                entity.Property(pm => pm.ToUserId).IsRequired();
                entity.Property(pm => pm.ConversationId).IsRequired().HasMaxLength(100);
                entity.HasIndex(pm => new { pm.ToUserId, pm.CreatedAt });
                entity.HasIndex(pm => new { pm.FromUserId, pm.CreatedAt });
                entity.HasIndex(pm => new { pm.ConversationId, pm.CreatedAt });
                
                
                entity.HasOne(pm => pm.FromUser)
                    .WithMany(u => u.SentMessages)
                    .HasForeignKey(pm => pm.FromUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(pm => pm.ToUser)
                    .WithMany(u => u.ReceivedMessages)
                    .HasForeignKey(pm => pm.ToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            
            builder.Entity<Report>(entity =>
            {
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Reason).IsRequired().HasMaxLength(500);
                entity.Property(r => r.ReportedByUserId).IsRequired();
                entity.HasIndex(r => new { r.Status, r.CreatedAt });
                entity.HasIndex(r => r.ReportedByUserId);
                
                
                entity.HasOne(r => r.ReportedByUser)
                    .WithMany(u => u.Reports)
                    .HasForeignKey(r => r.ReportedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                
                
                entity.HasOne(r => r.ReviewedByUser)
                    .WithMany()
                    .HasForeignKey(r => r.ReviewedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                
                
            });

            
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.DisplayName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Bio).HasMaxLength(500);
                entity.HasIndex(u => u.DisplayName);
                entity.HasIndex(u => u.Email);
            });
        }
    }
}