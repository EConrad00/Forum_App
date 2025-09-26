using Microsoft.AspNetCore.Mvc;
using Forum_Categories.Models;

namespace Forum_Categories.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ForumCategoriesController : ControllerBase
    {
        private readonly ILogger<ForumCategoriesController> _logger;

        // Empty list - no seeding data
        private static readonly List<ForumCategory> Categories = new List<ForumCategory>();

        public ForumCategoriesController(ILogger<ForumCategoriesController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public ActionResult<IEnumerable<ForumCategory>> GetCategories()
        {
            _logger.LogInformation("Getting all forum categories");
            return Ok(Categories.OrderBy(c => c.DisplayOrder));
        }

        [HttpGet("{id}")]
        public ActionResult<ForumCategory> GetCategory(int id)
        {
            _logger.LogInformation("Getting forum category with ID: {CategoryId}", id);
            
            var category = Categories.FirstOrDefault(c => c.Id == id);
            if (category == null)
            {
                return NotFound($"Category with ID {id} not found");
            }

            return Ok(category);
        }

        [HttpGet("{categoryId}/topics")]
        public ActionResult<IEnumerable<Topic>> GetTopicsByCategory(int categoryId)
        {
            _logger.LogInformation("Getting topics for category ID: {CategoryId}", categoryId);
            
            var category = Categories.FirstOrDefault(c => c.Id == categoryId);
            if (category == null)
            {
                return NotFound($"Category with ID {categoryId} not found");
            }

            return Ok(category.Topics.OrderBy(t => t.DisplayOrder));
        }

        [HttpPost]
        public ActionResult<ForumCategory> CreateCategory([FromBody] CreateCategoryRequest request)
        {
            _logger.LogInformation("Creating new forum category: {CategoryName}", request.Name);

            var newCategory = new ForumCategory
            {
                Id = Categories.Any() ? Categories.Max(c => c.Id) + 1 : 1,
                Name = request.Name,
                Description = request.Description,
                DisplayOrder = request.DisplayOrder > 0 ? request.DisplayOrder : Categories.Count + 1,
                CreatedAt = DateTime.UtcNow,
                Topics = new List<Topic>()
            };

            Categories.Add(newCategory);

            return CreatedAtAction(nameof(GetCategory), new { id = newCategory.Id }, newCategory);
        }

        [HttpPut("{id}")]
        public IActionResult UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
        {
            _logger.LogInformation("Updating forum category with ID: {CategoryId}", id);

            var category = Categories.FirstOrDefault(c => c.Id == id);
            if (category == null)
            {
                return NotFound($"Category with ID {id} not found");
            }

            category.Name = request.Name ?? category.Name;
            category.Description = request.Description ?? category.Description;
            if (request.DisplayOrder > 0)
            {
                category.DisplayOrder = request.DisplayOrder;
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public IActionResult DeleteCategory(int id)
        {
            _logger.LogInformation("Deleting forum category with ID: {CategoryId}", id);

            var category = Categories.FirstOrDefault(c => c.Id == id);
            if (category == null)
            {
                return NotFound($"Category with ID {id} not found");
            }

            // Check if category has topics
            if (category.Topics.Any())
            {
                return BadRequest($"Cannot delete category with ID {id} because it contains topics");
            }

            Categories.Remove(category);
            return NoContent();
        }

        // POST: api/forumcategories/{categoryId}/topics
        [HttpPost("{categoryId}/topics")]
        public ActionResult<Topic> CreateTopic(int categoryId, [FromBody] CreateTopicRequest request)
        {
            _logger.LogInformation("Creating new topic {TopicName} in category {CategoryId}", request.Name, categoryId);

            var category = Categories.FirstOrDefault(c => c.Id == categoryId);
            if (category == null)
            {
                return NotFound($"Category with ID {categoryId} not found");
            }

            var maxTopicId = Categories.SelectMany(c => c.Topics).Any() ? 
                           Categories.SelectMany(c => c.Topics).Max(t => t.Id) : 0;

            var newTopic = new Topic
            {
                Id = maxTopicId + 1,
                Name = request.Name,
                Description = request.Description,
                CategoryId = categoryId,
                DisplayOrder = request.DisplayOrder > 0 ? request.DisplayOrder : category.Topics.Count + 1,
                CreatedAt = DateTime.UtcNow,
                PostCount = 0
            };

            category.Topics.Add(newTopic);

            return CreatedAtAction(nameof(GetTopicsByCategory), new { categoryId = categoryId }, newTopic);
        }

        // DELETE: api/forumcategories/topics/{topicId}
        [HttpDelete("topics/{topicId}")]
        public IActionResult DeleteTopic(int topicId)
        {
            _logger.LogInformation("Deleting topic with ID: {TopicId}", topicId);

            var category = Categories.FirstOrDefault(c => c.Topics.Any(t => t.Id == topicId));
            if (category == null)
            {
                return NotFound($"Topic with ID {topicId} not found");
            }

            var topic = category.Topics.FirstOrDefault(t => t.Id == topicId);
            if (topic == null)
            {
                return NotFound($"Topic with ID {topicId} not found");
            }

            category.Topics.Remove(topic);
            return NoContent();
        }
    }

    // DTOs for requests
    public class CreateCategoryRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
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
