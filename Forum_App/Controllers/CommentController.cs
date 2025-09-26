using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Forum_App.Data;
using Forum_App.Models;

namespace Forum_App.Controllers
{
    [Authorize]
    public class CommentController : Controller
    {
        private readonly ForumDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<CommentController> _logger;

        public CommentController(
            ForumDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<CommentController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        
        public async Task<IActionResult> Create(int postId)
        {
            var post = await _context.Posts
                .Include(p => p.Topic)
                .FirstOrDefaultAsync(p => p.Id == postId && !p.IsDeleted);

            if (post == null)
            {
                return NotFound("Post not found");
            }

            
            if (post.IsLocked)
            {
                TempData["ErrorMessage"] = "This post is locked and cannot accept new comments.";
                return RedirectToAction("Post", "Forum", new { id = postId });
            }

            var model = new CreateCommentViewModel
            {
                PostId = postId,
                PostTitle = post.Title
            };

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateCommentViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var post = await _context.Posts
                        .FirstOrDefaultAsync(p => p.Id == model.PostId && !p.IsDeleted);

                    if (post == null)
                    {
                        return NotFound("Post not found");
                    }

                    if (post.IsLocked)
                    {
                        TempData["ErrorMessage"] = "This post is locked and cannot accept new comments.";
                        return RedirectToAction("Post", "Forum", new { id = model.PostId });
                    }

                    var user = await _userManager.GetUserAsync(User);
                    if (user == null)
                    {
                        return Challenge();
                    }

                    var comment = new Comment
                    {
                        Content = model.Content,
                        PostId = model.PostId,
                        UserId = user.Id,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Comments.Add(comment);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Comment created by user {UserId} on post {PostId}", user.Id, model.PostId);
                    TempData["SuccessMessage"] = "Comment added successfully!";

                    return RedirectToAction("Post", "Forum", new { id = model.PostId });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating comment for post {PostId}", model.PostId);
                    ModelState.AddModelError("", "Error creating comment. Please try again.");
                }
            }

            
            var postInfo = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == model.PostId);
            if (postInfo != null)
            {
                model.PostTitle = postInfo.Title;
            }

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuick(int postId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["ErrorMessage"] = "Comment content cannot be empty.";
                return RedirectToAction("Post", "Forum", new { id = postId });
            }

            try
            {
                var post = await _context.Posts
                    .FirstOrDefaultAsync(p => p.Id == postId && !p.IsDeleted);

                if (post == null)
                {
                    return NotFound("Post not found");
                }

                if (post.IsLocked)
                {
                    TempData["ErrorMessage"] = "This post is locked and cannot accept new comments.";
                    return RedirectToAction("Post", "Forum", new { id = postId });
                }

                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Challenge();
                }

                var comment = new Comment
                {
                    Content = content.Trim(),
                    PostId = postId,
                    UserId = user.Id,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Comments.Add(comment);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Quick comment created by user {UserId} on post {PostId}", user.Id, postId);
                TempData["SuccessMessage"] = "Comment added successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating quick comment for post {PostId}", postId);
                TempData["ErrorMessage"] = "Error adding comment. Please try again.";
            }

            return RedirectToAction("Post", "Forum", new { id = postId });
        }

        
        public async Task<IActionResult> Edit(int id)
        {
            var comment = await _context.Comments
                .Include(c => c.Post)
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (comment == null)
            {
                return NotFound("Comment not found");
            }

            var currentUserId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            
            if (comment.UserId != currentUserId && !isAdmin)
            {
                return Forbid();
            }

            
            if (!isAdmin && comment.CreatedAt.AddHours(24) < DateTime.UtcNow)
            {
                TempData["ErrorMessage"] = "Comments can only be edited within 24 hours of posting.";
                return RedirectToAction("Post", "Forum", new { id = comment.PostId });
            }

            var model = new CreateCommentViewModel
            {
                Content = comment.Content,
                PostId = comment.PostId,
                PostTitle = comment.Post.Title
            };

            ViewBag.CommentId = id;
            ViewBag.IsEdit = true;
            return View("Create", model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CreateCommentViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var comment = await _context.Comments
                        .Include(c => c.Post)
                        .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

                    if (comment == null)
                    {
                        return NotFound("Comment not found");
                    }

                    var currentUserId = _userManager.GetUserId(User);
                    var isAdmin = User.IsInRole("Admin");

                    
                    if (comment.UserId != currentUserId && !isAdmin)
                    {
                        return Forbid();
                    }

                    
                    if (!isAdmin && comment.CreatedAt.AddHours(24) < DateTime.UtcNow)
                    {
                        TempData["ErrorMessage"] = "Comments can only be edited within 24 hours of posting.";
                        return RedirectToAction("Post", "Forum", new { id = comment.PostId });
                    }

                    comment.Content = model.Content;
                    comment.UpdatedAt = DateTime.UtcNow;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Comment {CommentId} updated by user {UserId}", id, currentUserId);
                    TempData["SuccessMessage"] = "Comment updated successfully!";

                    return RedirectToAction("Post", "Forum", new { id = comment.PostId });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating comment {CommentId}", id);
                    ModelState.AddModelError("", "Error updating comment. Please try again.");
                }
            }

            ViewBag.CommentId = id;
            ViewBag.IsEdit = true;
            return View("Create", model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var comment = await _context.Comments
                    .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

                if (comment == null)
                {
                    return NotFound("Comment not found");
                }

                var currentUserId = _userManager.GetUserId(User);
                var isAdmin = User.IsInRole("Admin");

                
                if (comment.UserId != currentUserId && !isAdmin)
                {
                    return Forbid();
                }

                
                comment.IsDeleted = true;
                comment.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Comment {CommentId} deleted by user {UserId}", id, currentUserId);
                TempData["SuccessMessage"] = "Comment deleted successfully.";

                return RedirectToAction("Post", "Forum", new { id = comment.PostId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting comment {CommentId}", id);
                TempData["ErrorMessage"] = "Error deleting comment. Please try again.";
                
                
                var comment = await _context.Comments.FindAsync(id);
                if (comment != null)
                {
                    return RedirectToAction("Post", "Forum", new { id = comment.PostId });
                }
                
                return RedirectToAction("Index", "Forum");
            }
        }
    }
}