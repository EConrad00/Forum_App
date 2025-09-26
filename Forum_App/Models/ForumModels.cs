using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Forum_App.Models
{
    
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string DisplayName { get; set; } = string.Empty;

        public string? ProfilePicturePath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? Bio { get; set; }

        
        public virtual ICollection<Post> Posts { get; set; } = new List<Post>();
        public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public virtual ICollection<PrivateMessage> SentMessages { get; set; } = new List<PrivateMessage>();
        public virtual ICollection<PrivateMessage> ReceivedMessages { get; set; } = new List<PrivateMessage>();
        public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
    }

    
    public class Category
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public int DisplayOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        
        public virtual ICollection<Topic> Topics { get; set; } = new List<Topic>();
    }

    
    public class Topic
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public int CategoryId { get; set; }

        public int DisplayOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        
        [NotMapped]
        public int PostCount { get; set; } = 0;

        
        [ForeignKey("CategoryId")]
        public virtual Category Category { get; set; } = null!;
        public virtual ICollection<Post> Posts { get; set; } = new List<Post>();
    }

    
    public class Post
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;

        public int TopicId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        public bool IsPinned { get; set; } = false;

        public bool IsLocked { get; set; } = false;

        
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        [ForeignKey("TopicId")]
        public virtual Topic Topic { get; set; } = null!;
        
        public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
    }

    
    public class Comment
    {
        public int Id { get; set; }

        [Required]
        public string Content { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;

        public int PostId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        [ForeignKey("PostId")]
        public virtual Post Post { get; set; } = null!;
        
        public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
    }

    
    public class PrivateMessage
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public string FromUserId { get; set; } = string.Empty;

        public string ToUserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;

        public bool IsDeletedByFrom { get; set; } = false;

        public bool IsDeletedByTo { get; set; } = false;

        
        public string ConversationId { get; set; } = string.Empty;

        
        [ForeignKey("FromUserId")]
        public virtual ApplicationUser FromUser { get; set; } = null!;

        [ForeignKey("ToUserId")]
        public virtual ApplicationUser ToUser { get; set; } = null!;
    }

    
    public class Report
    {
        public int Id { get; set; }

        [Required]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public string? AdditionalDetails { get; set; }

        public string ReportedByUserId { get; set; } = string.Empty;

        public int? PostId { get; set; }

        public int? CommentId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ReportStatus Status { get; set; } = ReportStatus.Pending;

        public string? AdminNotes { get; set; }

        public string? ReviewedByUserId { get; set; }

        public DateTime? ReviewedAt { get; set; }

        
        [ForeignKey("ReportedByUserId")]
        public virtual ApplicationUser ReportedByUser { get; set; } = null!;

        [ForeignKey("PostId")]
        public virtual Post? Post { get; set; }

        [ForeignKey("CommentId")]
        public virtual Comment? Comment { get; set; }

        [ForeignKey("ReviewedByUserId")]
        public virtual ApplicationUser? ReviewedByUser { get; set; }
    }

    
    public enum ReportStatus
    {
        Pending,
        Reviewed,
        Resolved,
        Dismissed
    }
}
