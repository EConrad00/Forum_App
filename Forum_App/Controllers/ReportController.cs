using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Forum_App.Data;
using Forum_App.Models;

namespace Forum_App.Controllers
{
    [Authorize]
    public class ReportController : Controller
    {
        private readonly ForumDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ReportController> _logger;

        public ReportController(
            ForumDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<ReportController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        
        public async Task<IActionResult> CreatePost(int id)
        {
            var post = await _context.Posts
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (post == null)
            {
                return NotFound("Post not found");
            }

            
            var currentUserId = _userManager.GetUserId(User);
            var existingReport = await _context.Reports
                .FirstOrDefaultAsync(r => r.PostId == id && r.ReportedByUserId == currentUserId);

            if (existingReport != null)
            {
                TempData["ErrorMessage"] = "You have already reported this post.";
                return RedirectToAction("Post", "Forum", new { id = id });
            }

            var model = new CreateReportViewModel
            {
                PostId = id,
                ContentType = "Post",
                ContentPreview = post.Content.Length > 200 ? post.Content.Substring(0, 200) + "..." : post.Content
            };

            ViewBag.PostTitle = post.Title;
            ViewBag.PostAuthor = post.User.DisplayName;

            return View("Create", model);
        }

        
        public async Task<IActionResult> CreateComment(int id)
        {
            var comment = await _context.Comments
                .Include(c => c.User)
                .Include(c => c.Post)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (comment == null)
            {
                return NotFound("Comment not found");
            }

            
            var currentUserId = _userManager.GetUserId(User);
            var existingReport = await _context.Reports
                .FirstOrDefaultAsync(r => r.CommentId == id && r.ReportedByUserId == currentUserId);

            if (existingReport != null)
            {
                TempData["ErrorMessage"] = "You have already reported this comment.";
                return RedirectToAction("Post", "Forum", new { id = comment.PostId });
            }

            var model = new CreateReportViewModel
            {
                CommentId = id,
                ContentType = "Comment",
                ContentPreview = comment.Content.Length > 200 ? comment.Content.Substring(0, 200) + "..." : comment.Content
            };

            ViewBag.PostTitle = comment.Post.Title;
            ViewBag.CommentAuthor = comment.User.DisplayName;

            return View("Create", model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var user = await _userManager.GetUserAsync(User);
                    if (user == null)
                    {
                        return Challenge();
                    }

                    
                    if (!model.PostId.HasValue && !model.CommentId.HasValue)
                    {
                        ModelState.AddModelError("", "Invalid report target.");
                        return View(model);
                    }

                    
                    var existingReport = await _context.Reports
                        .FirstOrDefaultAsync(r => 
                            ((model.PostId.HasValue && r.PostId == model.PostId) ||
                             (model.CommentId.HasValue && r.CommentId == model.CommentId)) &&
                            r.ReportedByUserId == user.Id);

                    if (existingReport != null)
                    {
                        TempData["ErrorMessage"] = "You have already reported this content.";
                        return RedirectToReportedContent(model);
                    }

                    
                    if (model.PostId.HasValue)
                    {
                        var post = await _context.Posts.FindAsync(model.PostId.Value);
                        if (post == null || post.IsDeleted)
                        {
                            return NotFound("Post not found");
                        }
                    }

                    if (model.CommentId.HasValue)
                    {
                        var comment = await _context.Comments.FindAsync(model.CommentId.Value);
                        if (comment == null || comment.IsDeleted)
                        {
                            return NotFound("Comment not found");
                        }
                    }

                    var report = new Report
                    {
                        Reason = model.Reason,
                        AdditionalDetails = model.AdditionalDetails,
                        PostId = model.PostId,
                        CommentId = model.CommentId,
                        ReportedByUserId = user.Id,
                        CreatedAt = DateTime.UtcNow,
                        Status = ReportStatus.Pending
                    };

                    _context.Reports.Add(report);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Report created by user {UserId} for {ContentType} {ContentId}", 
                        user.Id, model.ContentType, model.PostId ?? model.CommentId);

                    TempData["SuccessMessage"] = "Report submitted successfully. Our moderators will review it shortly.";

                    return RedirectToReportedContent(model);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating report");
                    ModelState.AddModelError("", "Error submitting report. Please try again.");
                }
            }

            return View(model);
        }

        
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index(ReportStatus? status = null, int page = 1, int pageSize = 20)
        {
            try
            {
                var query = _context.Reports
                    .Include(r => r.ReportedByUser)
                    .Include(r => r.Post)
                    .ThenInclude(p => p.User)
                    .Include(r => r.Comment)
                    .ThenInclude(c => c.User)
                    .Include(r => r.Comment)
                    .ThenInclude(c => c.Post)
                    .AsQueryable();

                if (status.HasValue)
                {
                    query = query.Where(r => r.Status == status.Value);
                }

                var totalReports = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)totalReports / pageSize);

                var reports = await query
                    .OrderByDescending(r => r.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(r => new ReportWithDetails
                    {
                        Report = r,
                        ReportedByDisplayName = r.ReportedByUser.DisplayName,
                        ContentPreview = r.Post != null 
                            ? r.Post.Content.Substring(0, Math.Min(100, r.Post.Content.Length))
                            : r.Comment.Content.Substring(0, Math.Min(100, r.Comment.Content.Length)),
                        ContentType = r.Post != null ? "Post" : "Comment",
                        ContentUrl = r.Post != null 
                            ? Url.Action("Post", "Forum", new { id = r.PostId })!
                            : Url.Action("Post", "Forum", new { id = r.Comment!.PostId })!
                    })
                    .ToListAsync();

                ViewBag.CurrentStatus = status;
                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalReports = totalReports;

                return View(reports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading reports");
                TempData["ErrorMessage"] = "Error loading reports.";
                return View(new List<ReportWithDetails>());
            }
        }

        
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int id)
        {
            var report = await _context.Reports
                .Include(r => r.ReportedByUser)
                .Include(r => r.Post)
                .ThenInclude(p => p.User)
                .Include(r => r.Comment)
                .ThenInclude(c => c.User)
                .Include(r => r.Comment)
                .ThenInclude(c => c.Post)
                .Include(r => r.ReviewedByUser)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
            {
                return NotFound("Report not found");
            }

            var reportDetail = new ReportWithDetails
            {
                Report = report,
                ReportedByDisplayName = report.ReportedByUser.DisplayName,
                ContentPreview = report.Post?.Content ?? report.Comment?.Content ?? "",
                ContentType = report.Post != null ? "Post" : "Comment",
                ContentUrl = report.Post != null 
                    ? Url.Action("Post", "Forum", new { id = report.PostId })!
                    : Url.Action("Post", "Forum", new { id = report.Comment!.PostId })!
            };

            return View(reportDetail);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Review(int id, ReportStatus status, string? adminNotes = null)
        {
            try
            {
                var report = await _context.Reports.FindAsync(id);
                if (report == null)
                {
                    return NotFound("Report not found");
                }

                var currentUserId = _userManager.GetUserId(User);

                report.Status = status;
                report.AdminNotes = adminNotes;
                report.ReviewedByUserId = currentUserId;
                report.ReviewedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Report {ReportId} reviewed by admin {UserId} with status {Status}", 
                    id, currentUserId, status);

                TempData["SuccessMessage"] = $"Report has been marked as {status.ToString().ToLower()}.";

                return RedirectToAction("Details", new { id = id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reviewing report {ReportId}", id);
                TempData["ErrorMessage"] = "Error updating report status. Please try again.";
                return RedirectToAction("Details", new { id = id });
            }
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteReportedPost(int id)
        {
            try
            {
                var report = await _context.Reports
                    .Include(r => r.Post)
                    .FirstOrDefaultAsync(r => r.Id == id);
                    
                if (report == null)
                {
                    return NotFound("Report not found");
                }

                if (report.Post == null)
                {
                    TempData["ErrorMessage"] = "No post found for this report.";
                    return RedirectToAction("Details", new { id = id });
                }

                if (report.Post.IsDeleted)
                {
                    TempData["InfoMessage"] = "Post has already been deleted.";
                    return RedirectToAction("Details", new { id = id });
                }

                var currentUserId = _userManager.GetUserId(User);
                
                
                report.Post.IsDeleted = true;
                
                
                report.Status = ReportStatus.Resolved;
                report.ReviewedByUserId = currentUserId;
                report.ReviewedAt = DateTime.UtcNow;
                report.AdminNotes = string.IsNullOrEmpty(report.AdminNotes) 
                    ? "Content deleted by admin."
                    : report.AdminNotes + "\n\nContent deleted by admin.";
                
                await _context.SaveChangesAsync();

                _logger.LogInformation("Post {PostId} deleted by admin {UserId} via report {ReportId}", 
                    report.Post.Id, currentUserId, id);

                TempData["SuccessMessage"] = "Post has been deleted and report marked as resolved.";
                
                return RedirectToAction("Details", new { id = id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting reported post for report {ReportId}", id);
                TempData["ErrorMessage"] = "Error deleting post. Please try again.";
                return RedirectToAction("Details", new { id = id });
            }
        }
        
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteReportedComment(int id)
        {
            try
            {
                var report = await _context.Reports
                    .Include(r => r.Comment)
                    .FirstOrDefaultAsync(r => r.Id == id);
                    
                if (report == null)
                {
                    return NotFound("Report not found");
                }

                if (report.Comment == null)
                {
                    TempData["ErrorMessage"] = "No comment found for this report.";
                    return RedirectToAction("Details", new { id = id });
                }

                if (report.Comment.IsDeleted)
                {
                    TempData["InfoMessage"] = "Comment has already been deleted.";
                    return RedirectToAction("Details", new { id = id });
                }

                var currentUserId = _userManager.GetUserId(User);
                
                
                report.Comment.IsDeleted = true;
                
                
                report.Status = ReportStatus.Resolved;
                report.ReviewedByUserId = currentUserId;
                report.ReviewedAt = DateTime.UtcNow;
                report.AdminNotes = string.IsNullOrEmpty(report.AdminNotes) 
                    ? "Content deleted by admin."
                    : report.AdminNotes + "\n\nContent deleted by admin.";
                
                await _context.SaveChangesAsync();

                _logger.LogInformation("Comment {CommentId} deleted by admin {UserId} via report {ReportId}", 
                    report.Comment.Id, currentUserId, id);

                TempData["SuccessMessage"] = "Comment has been deleted and report marked as resolved.";
                
                return RedirectToAction("Details", new { id = id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting reported comment for report {ReportId}", id);
                TempData["ErrorMessage"] = "Error deleting comment. Please try again.";
                return RedirectToAction("Details", new { id = id });
            }
        }

        private IActionResult RedirectToReportedContent(CreateReportViewModel model)
        {
            if (model.PostId.HasValue)
            {
                return RedirectToAction("Post", "Forum", new { id = model.PostId.Value });
            }
            else if (model.CommentId.HasValue)
            {
                
                var comment = _context.Comments.Find(model.CommentId.Value);
                if (comment != null)
                {
                    return RedirectToAction("Post", "Forum", new { id = comment.PostId });
                }
            }

            return RedirectToAction("Index", "Forum");
        }
    }
}