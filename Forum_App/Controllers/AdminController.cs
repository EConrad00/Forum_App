using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Forum_App.Data;
using Forum_App.Models;
using Forum_App.Services;

namespace Forum_App.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ForumDbContext _context;
        private readonly ILogger<AdminController> _logger;
        private readonly ICategoryApiService _categoryApiService;

        public AdminController(ForumDbContext context, ILogger<AdminController> logger, ICategoryApiService categoryApiService)
        {
            _context = context;
            _logger = logger;
            _categoryApiService = categoryApiService;
        }

        
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var viewModel = new AdminDashboardViewModel
                {
                    TotalUsers = await _context.Users.CountAsync(),
                    TotalPosts = await _context.Posts.CountAsync(p => !p.IsDeleted),
                    TotalComments = await _context.Comments.CountAsync(c => !c.IsDeleted),
                    PendingReports = await _context.Reports.CountAsync(r => r.Status == ReportStatus.Pending)
                };

                
                viewModel.RecentReports = await _context.Reports
                    .Include(r => r.ReportedByUser)
                    .Include(r => r.Post)
                    .Include(r => r.Comment)
                    .Where(r => r.Status == ReportStatus.Pending)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(5)
                    .Select(r => new ReportWithDetails
                    {
                        Report = r,
                        ReportedByDisplayName = r.ReportedByUser.DisplayName,
                        ContentPreview = r.Post != null ? r.Post.Content.Substring(0, Math.Min(100, r.Post.Content.Length)) : 
                                        r.Comment != null ? r.Comment.Content.Substring(0, Math.Min(100, r.Comment.Content.Length)) : "",
                        ContentType = r.Post != null ? "Post" : "Comment",
                        ContentUrl = r.Post != null ? Url.Action("Post", "Forum", new { id = r.PostId })! : 
                                    Url.Action("Post", "Forum", new { id = r.Comment!.PostId })!
                    })
                    .ToListAsync();

                
                viewModel.RecentPosts = await _context.Posts
                    .Include(p => p.User)
                    .Include(p => p.Comments.Where(c => !c.IsDeleted))
                    .Where(p => !p.IsDeleted)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(5)
                    .Select(p => new PostWithDetails
                    {
                        Post = p,
                        UserDisplayName = p.User.DisplayName,
                        UserProfilePicture = p.User.ProfilePicturePath,
                        CommentCount = p.Comments.Count,
                        LastActivityAt = p.Comments.Any() ? p.Comments.Max(c => c.CreatedAt) : p.CreatedAt,
                        CanEdit = true,
                        CanDelete = true
                    })
                    .ToListAsync();

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard data.";
                return View(new AdminDashboardViewModel());
            }
        }

        
        public async Task<IActionResult> Categories()
        {
            try
            {
                var apiCategories = await _categoryApiService.GetCategoriesAsync();
                
                if (apiCategories != null)
                {
                    
                    var categories = apiCategories.Select(c => new Category
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Description = c.Description,
                        DisplayOrder = c.DisplayOrder,
                        CreatedAt = c.CreatedAt,
                        IsActive = c.IsActive,
                        Topics = c.Topics.Select(t => new Topic
                        {
                            Id = t.Id,
                            Name = t.Name,
                            Description = t.Description,
                            CategoryId = t.CategoryId,
                            DisplayOrder = t.DisplayOrder,
                            CreatedAt = t.CreatedAt,
                            IsActive = t.IsActive
                        }).ToList()
                    }).ToList();

                    var viewModel = new AdminCategoryViewModel
                    {
                        Categories = categories
                    };

                    return View(viewModel);
                }
                else
                {
                    var viewModel = new AdminCategoryViewModel
                    {
                        ErrorMessage = "Unable to load categories from API."
                    };
                    return View(viewModel);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading categories from API for admin");
                var viewModel = new AdminCategoryViewModel
                {
                    ErrorMessage = "Error loading categories."
                };
                return View(viewModel);
            }
        }

        
        public IActionResult CreateCategory()
        {
            var model = new CreateCategoryViewModel();
            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(CreateCategoryViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var createRequest = new CreateCategoryApiDto
                    {
                        Name = model.Name,
                        Description = model.Description,
                        DisplayOrder = model.DisplayOrder
                    };

                    var createdCategory = await _categoryApiService.CreateCategoryAsync(createRequest);
                    
                    if (createdCategory != null)
                    {
                        TempData["SuccessMessage"] = "Category created successfully.";
                        return RedirectToAction(nameof(Categories));
                    }
                    else
                    {
                        ModelState.AddModelError("", "Failed to create category via API. Please try again.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating category via API");
                    ModelState.AddModelError("", "Error creating category. Please try again.");
                }
            }

            return View(model);
        }

        
        public async Task<IActionResult> EditCategory(int id)
        {
            try
            {
                var category = await _categoryApiService.GetCategoryAsync(id);
                if (category == null)
                {
                    return NotFound();
                }

                var model = new CreateCategoryViewModel
                {
                    Name = category.Name,
                    Description = category.Description,
                    DisplayOrder = category.DisplayOrder
                };

                ViewBag.CategoryId = id;
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading category {CategoryId} for editing", id);
                return NotFound();
            }
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, CreateCategoryViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var updateRequest = new UpdateCategoryApiDto
                    {
                        Name = model.Name,
                        Description = model.Description,
                        DisplayOrder = model.DisplayOrder,
                        IsActive = true
                    };

                    var success = await _categoryApiService.UpdateCategoryAsync(id, updateRequest);
                    
                    if (success)
                    {
                        TempData["SuccessMessage"] = "Category updated successfully.";
                        return RedirectToAction(nameof(Categories));
                    }
                    else
                    {
                        ModelState.AddModelError("", "Failed to update category via API. Please try again.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating category {CategoryId} via API", id);
                    ModelState.AddModelError("", "Error updating category. Please try again.");
                }
            }

            ViewBag.CategoryId = id;
            return View(model);
        }

        
        public async Task<IActionResult> CreateTopic(int categoryId)
        {
            try
            {
                var category = await _categoryApiService.GetCategoryAsync(categoryId);
                if (category == null)
                {
                    return NotFound("Category not found");
                }

                var model = new CreateTopicViewModel
                {
                    CategoryId = categoryId,
                    CategoryName = category.Name
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading category {CategoryId} for topic creation", categoryId);
                return NotFound("Category not found");
            }
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTopic(CreateTopicViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var createRequest = new CreateTopicApiDto
                    {
                        Name = model.Name,
                        Description = model.Description,
                        DisplayOrder = model.DisplayOrder
                    };

                    var createdTopic = await _categoryApiService.CreateTopicAsync(model.CategoryId, createRequest);
                    
                    if (createdTopic != null)
                    {
                        TempData["SuccessMessage"] = "Topic created successfully.";
                        return RedirectToAction(nameof(Categories));
                    }
                    else
                    {
                        ModelState.AddModelError("", "Failed to create topic via API. Please try again.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating topic for category {CategoryId} via API", model.CategoryId);
                    ModelState.AddModelError("", "Error creating topic. Please try again.");
                }
            }

            
            try
            {
                var category = await _categoryApiService.GetCategoryAsync(model.CategoryId);
                if (category != null)
                {
                    model.CategoryName = category.Name;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reloading category {CategoryId} info", model.CategoryId);
            }

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            try
            {
                
                var category = await _categoryApiService.GetCategoryAsync(id);
                if (category == null)
                {
                    TempData["ErrorMessage"] = "Category not found.";
                    return RedirectToAction(nameof(Categories));
                }

                
                if (category.Topics.Any())
                {
                    TempData["ErrorMessage"] = "Cannot delete category that contains topics. Delete all topics first.";
                    return RedirectToAction(nameof(Categories));
                }

                
                var success = await _categoryApiService.DeleteCategoryAsync(id);
                
                if (success)
                {
                    TempData["SuccessMessage"] = "Category deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to delete category via API. Please try again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category {CategoryId} via API", id);
                TempData["ErrorMessage"] = "Error deleting category. Please try again.";
            }

            return RedirectToAction(nameof(Categories));
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTopic(int id)
        {
            try
            {
                
                var postsInTopic = await _context.Posts.CountAsync(p => p.TopicId == id && !p.IsDeleted);
                if (postsInTopic > 0)
                {
                    TempData["ErrorMessage"] = "Cannot delete topic that contains posts. Delete all posts first.";
                    return RedirectToAction(nameof(Categories));
                }

                
                var success = await _categoryApiService.DeleteTopicAsync(id);
                
                if (success)
                {
                    TempData["SuccessMessage"] = "Topic deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to delete topic via API. Please try again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting topic {TopicId} via API", id);
                TempData["ErrorMessage"] = "Error deleting topic. Please try again.";
            }

            return RedirectToAction(nameof(Categories));
        }
    }
}