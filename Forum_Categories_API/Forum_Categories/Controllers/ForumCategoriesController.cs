using Microsoft.AspNetCore.Mvc;
using Forum_App.Models;
using Forum_App.Data;
using Microsoft.EntityFrameworkCore;

namespace Forum_Categories.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ForumCategoriesController : ControllerBase
    {
        private readonly ILogger<ForumCategoriesController> _logger;
        private readonly ForumDbContext _context;

        public ForumCategoriesController(ILogger<ForumCategoriesController> logger, ForumDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
        {
            _logger.LogInformation("Getting all forum categories");
            
            var categories = await _context.Categories
                .Include(c => c.Topics.Where(t => t.IsActive))
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new CategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    DisplayOrder = c.DisplayOrder,
                    CreatedAt = c.CreatedAt,
                    Topics = c.Topics.Select(t => new TopicDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Description = t.Description,
                        CategoryId = t.CategoryId,
                        DisplayOrder = t.DisplayOrder,
                        CreatedAt = t.CreatedAt,
                        PostCount = _context.Posts.Count(p => p.TopicId == t.Id && !p.IsDeleted)
                    }).ToList()
                })
                .ToListAsync();
                
            return Ok(categories);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CategoryDto>> GetCategory(int id)
        {
            _logger.LogInformation("Getting forum category with ID: {CategoryId}", id);
            
            var category = await _context.Categories
                .Include(c => c.Topics.Where(t => t.IsActive))
                .Where(c => c.Id == id && c.IsActive)
                .Select(c => new CategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    DisplayOrder = c.DisplayOrder,
                    CreatedAt = c.CreatedAt,
                    Topics = c.Topics.Select(t => new TopicDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Description = t.Description,
                        CategoryId = t.CategoryId,
                        DisplayOrder = t.DisplayOrder,
                        CreatedAt = t.CreatedAt,
                        PostCount = _context.Posts.Count(p => p.TopicId == t.Id && !p.IsDeleted)
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (category == null)
            {
                return NotFound($"Category with ID {id} not found");
            }

            return Ok(category);
        }

        [HttpGet("{categoryId}/topics")]
        public async Task<ActionResult<IEnumerable<TopicDto>>> GetTopicsByCategory(int categoryId)
        {
            _logger.LogInformation("Getting topics for category ID: {CategoryId}", categoryId);
            
            var categoryExists = await _context.Categories.AnyAsync(c => c.Id == categoryId && c.IsActive);
            if (!categoryExists)
            {
                return NotFound($"Category with ID {categoryId} not found");
            }

            var topics = await _context.Topics
                .Where(t => t.CategoryId == categoryId && t.IsActive)
                .OrderBy(t => t.DisplayOrder)
                .Select(t => new TopicDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    Description = t.Description,
                    CategoryId = t.CategoryId,
                    DisplayOrder = t.DisplayOrder,
                    CreatedAt = t.CreatedAt,
                    PostCount = _context.Posts.Count(p => p.TopicId == t.Id && !p.IsDeleted)
                })
                .ToListAsync();

            return Ok(topics);
        }

        [HttpPost]
        public async Task<ActionResult<CategoryDto>> CreateCategory([FromBody] CreateCategoryRequest request)
        {
            _logger.LogInformation("Creating new forum category: {CategoryName}", request.Name);

            var newCategory = new Category
            {
                Name = request.Name,
                Description = request.Description,
                DisplayOrder = request.DisplayOrder > 0 ? request.DisplayOrder : 
                    (await _context.Categories.AnyAsync() ? await _context.Categories.MaxAsync(c => c.DisplayOrder) + 1 : 1),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.Categories.Add(newCategory);
            await _context.SaveChangesAsync();

            var categoryDto = new CategoryDto
            {
                Id = newCategory.Id,
                Name = newCategory.Name,
                Description = newCategory.Description,
                DisplayOrder = newCategory.DisplayOrder,
                CreatedAt = newCategory.CreatedAt,
                Topics = new List<TopicDto>()
            };

            return CreatedAtAction(nameof(GetCategory), new { id = newCategory.Id }, categoryDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
        {
            _logger.LogInformation("Updating forum category with ID: {CategoryId}", id);

            var category = await _context.Categories.FindAsync(id);
            if (category == null || !category.IsActive)
            {
                return NotFound($"Category with ID {id} not found");
            }

            if (!string.IsNullOrEmpty(request.Name))
                category.Name = request.Name;
            if (!string.IsNullOrEmpty(request.Description))
                category.Description = request.Description;
            if (request.DisplayOrder > 0)
                category.DisplayOrder = request.DisplayOrder;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            _logger.LogInformation("Deleting forum category with ID: {CategoryId}", id);

            var category = await _context.Categories
                .Include(c => c.Topics)
                .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
                
            if (category == null)
            {
                return NotFound($"Category with ID {id} not found");
            }

            // Check if category has topics
            if (category.Topics.Any(t => t.IsActive))
            {
                return BadRequest($"Cannot delete category with ID {id} because it contains topics");
            }

            category.IsActive = false; // Soft delete
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{categoryId}/topics")]
        public async Task<ActionResult<TopicDto>> CreateTopic(int categoryId, [FromBody] CreateTopicRequest request)
        {
            _logger.LogInformation("Creating new topic {TopicName} in category {CategoryId}", request.Name, categoryId);

            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);
            if (category == null)
            {
                return NotFound($"Category with ID {categoryId} not found");
            }

            var newTopic = new Topic
            {
                Name = request.Name,
                Description = request.Description,
                CategoryId = categoryId,
                DisplayOrder = request.DisplayOrder > 0 ? request.DisplayOrder :
                    (await _context.Topics.AnyAsync(t => t.CategoryId == categoryId) ? 
                     await _context.Topics.Where(t => t.CategoryId == categoryId).MaxAsync(t => t.DisplayOrder) + 1 : 1),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.Topics.Add(newTopic);
            await _context.SaveChangesAsync();

            var topicDto = new TopicDto
            {
                Id = newTopic.Id,
                Name = newTopic.Name,
                Description = newTopic.Description,
                CategoryId = newTopic.CategoryId,
                DisplayOrder = newTopic.DisplayOrder,
                CreatedAt = newTopic.CreatedAt,
                PostCount = 0
            };

            return CreatedAtAction(nameof(GetTopicsByCategory), new { categoryId = categoryId }, topicDto);
        }

        [HttpDelete("topics/{topicId}")]
        public async Task<IActionResult> DeleteTopic(int topicId)
        {
            _logger.LogInformation("Deleting topic with ID: {TopicId}", topicId);

            var topic = await _context.Topics.FirstOrDefaultAsync(t => t.Id == topicId && t.IsActive);
            if (topic == null)
            {
                return NotFound($"Topic with ID {topicId} not found");
            }

            var hasPosts = await _context.Posts.AnyAsync(p => p.TopicId == topicId && !p.IsDeleted);
            if (hasPosts)
            {
                return BadRequest($"Cannot delete topic with ID {topicId} because it contains posts");
            }

            topic.IsActive = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class CategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<TopicDto> Topics { get; set; } = new List<TopicDto>();
    }

    public class TopicDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CategoryId { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public int PostCount { get; set; }
    }

    public class CreateCategoryRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class UpdateCategoryRequest
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class CreateTopicRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }
}