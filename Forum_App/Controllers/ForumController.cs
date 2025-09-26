using Microsoft.AspNetCore.Mvc;
using Forum_App.Models;
using Forum_App.Data;
using Forum_App.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Forum_App.Controllers
{
    public class ForumController : Controller
    {
        private readonly ForumDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ForumController> _logger;
        private readonly ICategoryApiService _categoryApiService;

        public ForumController(
            ForumDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<ForumController> logger,
            ICategoryApiService categoryApiService)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
            _categoryApiService = categoryApiService;
        }

        
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("Loading forum index page");

            var viewModel = new ForumIndexViewModel
            {
                IsLoggedIn = User.Identity!.IsAuthenticated
            };

            if (viewModel.IsLoggedIn)
            {
                var user = await _userManager.GetUserAsync(User);
                viewModel.UserDisplayName = user?.DisplayName;
            }

            try
            {
                
                var apiCategories = await _categoryApiService.GetCategoriesAsync();
                
                if (apiCategories != null)
                {
                    
                    viewModel.Categories = apiCategories.Select(c => new Category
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
                            IsActive = t.IsActive,
                            
                            PostCount = _context.Posts.Count(p => p.TopicId == t.Id && !p.IsDeleted)
                        }).ToList()
                    }).ToList();
                }
                else
                {
                    
                    _logger.LogWarning("Categories API unavailable, falling back to database");
                    var categories = await _context.Categories
                        .Include(c => c.Topics)
                        .Where(c => c.IsActive)
                        .OrderBy(c => c.DisplayOrder)
                        .ToListAsync();

                    viewModel.Categories = categories;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading forum categories from API and database");
                viewModel.ErrorMessage = "Unable to load forum categories at this time. Please try again later.";
            }

            return View(viewModel);
        }

        
        public async Task<IActionResult> Category(int id)
        {
            _logger.LogInformation("Loading category details for ID: {CategoryId}", id);

            var viewModel = new CategoryDetailsViewModel();

            try
            {
                
                var apiCategory = await _categoryApiService.GetCategoryAsync(id);
                
                if (apiCategory != null)
                {
                    
                    var category = new Category
                    {
                        Id = apiCategory.Id,
                        Name = apiCategory.Name,
                        Description = apiCategory.Description,
                        DisplayOrder = apiCategory.DisplayOrder,
                        CreatedAt = apiCategory.CreatedAt,
                        IsActive = apiCategory.IsActive,
                        Topics = apiCategory.Topics.Select(t => new Topic
                        {
                            Id = t.Id,
                            Name = t.Name,
                            Description = t.Description,
                            CategoryId = t.CategoryId,
                            DisplayOrder = t.DisplayOrder,
                            CreatedAt = t.CreatedAt,
                            IsActive = t.IsActive,
                            
                            PostCount = _context.Posts.Count(p => p.TopicId == t.Id && !p.IsDeleted),
                            
                            Posts = _context.Posts.Where(p => p.TopicId == t.Id && !p.IsDeleted).ToList()
                        }).ToList()
                    };
                    
                    viewModel.Category = category;
                    viewModel.Topics = category.Topics.OrderBy(t => t.DisplayOrder).ToList();
                }
                else
                {
                    
                    _logger.LogWarning("Categories API unavailable for category {CategoryId}, falling back to database", id);
                    var category = await _context.Categories
                        .Include(c => c.Topics.Where(t => t.IsActive))
                        .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);

                    if (category == null)
                    {
                        return NotFound($"Category with ID {id} not found");
                    }

                    viewModel.Category = category;
                    viewModel.Topics = category.Topics.OrderBy(t => t.DisplayOrder).ToList();
                }
                
                viewModel.CanCreateTopics = User.IsInRole("Admin");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading category {CategoryId} from API and database", id);
                viewModel.ErrorMessage = "Unable to load category details at this time. Please try again later.";
            }

            return View(viewModel);
        }

        
        public async Task<IActionResult> Topic(int id, int page = 1)
        {
            _logger.LogInformation("Loading topic details for ID: {TopicId}", id);

            const int pageSize = 20;
            var viewModel = new TopicDetailsViewModel
            {
                CurrentPage = page,
                CanCreatePosts = User.Identity!.IsAuthenticated
            };

            try
            {
                var topic = await _context.Topics
                    .Include(t => t.Category)
                    .FirstOrDefaultAsync(t => t.Id == id && t.IsActive);

                if (topic == null)
                {
                    return NotFound($"Topic with ID {id} not found");
                }

                var totalPosts = await _context.Posts
                    .CountAsync(p => p.TopicId == id && !p.IsDeleted);

                var posts = await _context.Posts
                    .Include(p => p.User)
                    .Include(p => p.Comments.Where(c => !c.IsDeleted))
                    .Where(p => p.TopicId == id && !p.IsDeleted)
                    .OrderByDescending(p => p.IsPinned)
                    .ThenByDescending(p => p.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var currentUserId = User.Identity.IsAuthenticated ? _userManager.GetUserId(User) : null;
                var isAdmin = User.IsInRole("Admin");

                viewModel.Topic = topic;
                viewModel.Posts = posts.Select(p => new PostWithDetails
                {
                    Post = p,
                    UserDisplayName = p.User.DisplayName,
                    UserProfilePicture = p.User.ProfilePicturePath,
                    CommentCount = p.Comments.Count,
                    LastActivityAt = p.Comments.Any() ? p.Comments.Max(c => c.CreatedAt) : p.CreatedAt,
                    CanEdit = currentUserId == p.UserId || isAdmin,
                    CanDelete = currentUserId == p.UserId || isAdmin
                }).ToList();

                viewModel.TotalPages = (int)Math.Ceiling((double)totalPosts / pageSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading topic {TopicId}", id);
                viewModel.ErrorMessage = "Unable to load topic details at this time. Please try again later.";
            }

            return View(viewModel);
        }

        
        public async Task<IActionResult> Post(int id)
        {
            _logger.LogInformation("Loading post details for ID: {PostId}", id);

            var viewModel = new PostDetailsViewModel
            {
                CanComment = User.Identity!.IsAuthenticated
            };

            try
            {
                var post = await _context.Posts
                    .Include(p => p.User)
                    .Include(p => p.Topic)
                    .ThenInclude(t => t.Category)
                    .Include(p => p.Comments.Where(c => !c.IsDeleted))
                    .ThenInclude(c => c.User)
                    .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

                if (post == null)
                {
                    return NotFound($"Post with ID {id} not found");
                }


                var currentUserId = User.Identity.IsAuthenticated ? _userManager.GetUserId(User) : null;
                var isAdmin = User.IsInRole("Admin");

                viewModel.Post = post;
                viewModel.UserDisplayName = post.User.DisplayName;
                viewModel.UserProfilePicture = post.User.ProfilePicturePath;
                viewModel.CanEdit = currentUserId == post.UserId || isAdmin;
                viewModel.CanDelete = currentUserId == post.UserId || isAdmin;

                viewModel.Comments = post.Comments
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new CommentWithDetails
                    {
                        Comment = c,
                        UserDisplayName = c.User.DisplayName,
                        UserProfilePicture = c.User.ProfilePicturePath,
                        CanEdit = currentUserId == c.UserId || isAdmin,
                        CanDelete = currentUserId == c.UserId || isAdmin
                    }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading post {PostId}", id);
                viewModel.ErrorMessage = "Unable to load post details at this time. Please try again later.";
            }

            return View(viewModel);
        }

        
        [Authorize]
        public async Task<IActionResult> CreatePost(int topicId)
        {
            var topic = await _context.Topics
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.Id == topicId && t.IsActive);

            if (topic == null)
            {
                return NotFound("Topic not found");
            }

            var model = new CreatePostViewModel
            {
                TopicId = topicId,
                TopicName = topic.Name,
                CategoryName = topic.Category.Name
            };

            return View(model);
        }

        
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePost(CreatePostViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Challenge();
                }

                var post = new Post
                {
                    Title = model.Title,
                    Content = model.Content,
                    UserId = user.Id,
                    TopicId = model.TopicId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Posts.Add(post);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Post), new { id = post.Id });
            }

            
            var topic = await _context.Topics
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.Id == model.TopicId);

            if (topic != null)
            {
                model.TopicName = topic.Name;
                model.CategoryName = topic.Category.Name;
            }

            return View(model);
        }
        
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePost(int id)
        {
            var post = await _context.Posts
                .Include(p => p.Topic)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (post == null)
            {
                return NotFound();
            }

            var currentUserId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            // Check if user can delete this post
            if (currentUserId != post.UserId && !isAdmin)
            {
                return Forbid();
            }

            // Soft delete the post
            post.IsDeleted = true;
            await _context.SaveChangesAsync();

            // Redirect back to the topic
            return RedirectToAction(nameof(Topic), new { id = post.TopicId });
        }
    }
}
