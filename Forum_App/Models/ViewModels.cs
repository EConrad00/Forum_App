using System.ComponentModel.DataAnnotations;

namespace Forum_App.Models
{
    
    public class ForumIndexViewModel
    {
        public List<Category> Categories { get; set; } = new List<Category>();
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsLoggedIn { get; set; } = false;
        public string? UserDisplayName { get; set; }
    }

    
    public class CategoryDetailsViewModel
    {
        public Category? Category { get; set; }
        public List<Topic> Topics { get; set; } = new List<Topic>();
        public string ErrorMessage { get; set; } = string.Empty;
        public bool CanCreateTopics { get; set; } = false;
    }

    
    public class TopicDetailsViewModel
    {
        public Topic? Topic { get; set; }
        public List<PostWithDetails> Posts { get; set; } = new List<PostWithDetails>();
        public string ErrorMessage { get; set; } = string.Empty;
        public bool CanCreatePosts { get; set; } = false;
        public int TotalPages { get; set; } = 1;
        public int CurrentPage { get; set; } = 1;
    }

    
    public class PostWithDetails
    {
        public Post Post { get; set; } = null!;
        public string UserDisplayName { get; set; } = string.Empty;
        public string? UserProfilePicture { get; set; }
        public int CommentCount { get; set; }
        public DateTime LastActivityAt { get; set; }
        public bool CanEdit { get; set; } = false;
        public bool CanDelete { get; set; } = false;
    }

    
    public class PostDetailsViewModel
    {
        public Post? Post { get; set; }
        public string UserDisplayName { get; set; } = string.Empty;
        public string? UserProfilePicture { get; set; }
        public List<CommentWithDetails> Comments { get; set; } = new List<CommentWithDetails>();
        public string ErrorMessage { get; set; } = string.Empty;
        public bool CanComment { get; set; } = false;
        public bool CanEdit { get; set; } = false;
        public bool CanDelete { get; set; } = false;
    }

    
    public class CommentWithDetails
    {
        public Comment Comment { get; set; } = null!;
        public string UserDisplayName { get; set; } = string.Empty;
        public string? UserProfilePicture { get; set; }
        public bool CanEdit { get; set; } = false;
        public bool CanDelete { get; set; } = false;
    }

    
    public class RegisterViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Display Name")]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    
    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    
    public class CreatePostViewModel
    {
        [Required]
        [StringLength(200)]
        [Display(Name = "Title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Content")]
        public string Content { get; set; } = string.Empty;

        public int TopicId { get; set; }
        public string TopicName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
    }

    
    public class CreateCommentViewModel
    {
        [Required]
        [Display(Name = "Comment")]
        public string Content { get; set; } = string.Empty;

        public int PostId { get; set; }
        public string PostTitle { get; set; } = string.Empty;
    }

    
    public class PrivateMessagesViewModel
    {
        public List<ConversationSummary> Conversations { get; set; } = new List<ConversationSummary>();
        public string ErrorMessage { get; set; } = string.Empty;
        public int UnreadCount { get; set; }
    }

    
    public class ConversationSummary
    {
        public string ConversationId { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string OtherParticipantName { get; set; } = string.Empty;
        public string OtherParticipantEmail { get; set; } = string.Empty;
        public string? OtherParticipantProfilePicture { get; set; }
        public DateTime LastMessageDate { get; set; }
        public string LastMessagePreview { get; set; } = string.Empty;
        public int MessageCount { get; set; }
        public int UnreadCount { get; set; }
        public bool HasUnreadMessages { get; set; }
        public bool IsFromCurrentUser { get; set; }
    }

    
    public class ConversationDetailViewModel
    {
        public string ConversationId { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string OtherParticipantName { get; set; } = string.Empty;
        public string OtherParticipantEmail { get; set; } = string.Empty;
        public List<PrivateMessageWithDetails> Messages { get; set; } = new List<PrivateMessageWithDetails>();
        public string ErrorMessage { get; set; } = string.Empty;
    }

    
    public class PrivateMessageWithDetails
    {
        public PrivateMessage Message { get; set; } = null!;
        public string FromUserDisplayName { get; set; } = string.Empty;
        public string ToUserDisplayName { get; set; } = string.Empty;
        public string? FromUserProfilePicture { get; set; }
        public bool IsFromCurrentUser { get; set; }
    }

    
    public class CreatePrivateMessageViewModel
    {
        [Required]
        [Display(Name = "To User")]
        public string ToUserEmail { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        [Display(Name = "Subject")]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Message")]
        public string Content { get; set; } = string.Empty;
    }

    
    public class UserProfileViewModel
    {
        public ApplicationUser User { get; set; } = null!;
        public List<PostWithDetails> RecentPosts { get; set; } = new List<PostWithDetails>();
        public int TotalPosts { get; set; }
        public int TotalComments { get; set; }
        public bool IsOwnProfile { get; set; }
        public bool CanSendMessage { get; set; }
    }

    
    public class EditProfileViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Display Name")]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Bio")]
        public string? Bio { get; set; }

        [Display(Name = "Profile Picture")]
        public IFormFile? ProfilePicture { get; set; }

        public string? CurrentProfilePicture { get; set; }
    }

    
    public class CreateReportViewModel
    {
        [Required]
        [StringLength(500)]
        [Display(Name = "Reason")]
        public string Reason { get; set; } = string.Empty;

        [Display(Name = "Additional Details")]
        public string? AdditionalDetails { get; set; }

        public int? PostId { get; set; }
        public int? CommentId { get; set; }
        public string ContentPreview { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty; 
    }

    
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalPosts { get; set; }
        public int TotalComments { get; set; }
        public int PendingReports { get; set; }
        public List<ReportWithDetails> RecentReports { get; set; } = new List<ReportWithDetails>();
        public List<PostWithDetails> RecentPosts { get; set; } = new List<PostWithDetails>();
    }

    
    public class ReportWithDetails
    {
        public Report Report { get; set; } = null!;
        public string ReportedByDisplayName { get; set; } = string.Empty;
        public string ContentPreview { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string ContentUrl { get; set; } = string.Empty;
    }

    
    public class AdminCategoryViewModel
    {
        public List<Category> Categories { get; set; } = new List<Category>();
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;
    }

    
    public class CreateCategoryViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; }
    }

    
    public class CreateTopicViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; }

        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }
}