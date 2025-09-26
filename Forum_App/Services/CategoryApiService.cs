using Forum_App.Models;
using System.Text.Json;
using System.Text;

namespace Forum_App.Services
{
    public interface ICategoryApiService
    {
        Task<List<CategoryApiDto>?> GetCategoriesAsync();
        Task<CategoryApiDto?> GetCategoryAsync(int id);
        Task<List<TopicApiDto>?> GetTopicsByCategoryAsync(int categoryId);
        Task<CategoryApiDto?> CreateCategoryAsync(CreateCategoryApiDto category);
        Task<bool> UpdateCategoryAsync(int id, UpdateCategoryApiDto category);
        Task<bool> DeleteCategoryAsync(int id);
        Task<TopicApiDto?> CreateTopicAsync(int categoryId, CreateTopicApiDto topic);
        Task<bool> DeleteTopicAsync(int topicId);
    }

    public class CategoryApiService : ICategoryApiService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CategoryApiService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public CategoryApiService(HttpClient httpClient, ILogger<CategoryApiService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };
        }

        public async Task<List<CategoryApiDto>?> GetCategoriesAsync()
        {
            try
            {
                _logger.LogInformation("Fetching categories from API");
                var response = await _httpClient.GetAsync("/api/forumcategories");
                
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var categories = JsonSerializer.Deserialize<List<CategoryApiDto>>(json, _jsonOptions);
                    _logger.LogInformation("Successfully fetched {Count} categories", categories?.Count ?? 0);
                    return categories;
                }
                else
                {
                    _logger.LogWarning("Failed to fetch categories. Status: {StatusCode}", response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching categories");
                return null;
            }
        }

        public async Task<CategoryApiDto?> GetCategoryAsync(int id)
        {
            try
            {
                _logger.LogInformation("Fetching category {CategoryId} from API", id);
                var response = await _httpClient.GetAsync($"/api/forumcategories/{id}");
                
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var category = JsonSerializer.Deserialize<CategoryApiDto>(json, _jsonOptions);
                    _logger.LogInformation("Successfully fetched category {CategoryId}", id);
                    return category;
                }
                else
                {
                    _logger.LogWarning("Failed to fetch category {CategoryId}. Status: {StatusCode}", id, response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching category {CategoryId}", id);
                return null;
            }
        }

        public async Task<List<TopicApiDto>?> GetTopicsByCategoryAsync(int categoryId)
        {
            try
            {
                _logger.LogInformation("Fetching topics for category {CategoryId} from API", categoryId);
                var response = await _httpClient.GetAsync($"/api/forumcategories/{categoryId}/topics");
                
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var topics = JsonSerializer.Deserialize<List<TopicApiDto>>(json, _jsonOptions);
                    _logger.LogInformation("Successfully fetched {Count} topics for category {CategoryId}", topics?.Count ?? 0, categoryId);
                    return topics;
                }
                else
                {
                    _logger.LogWarning("Failed to fetch topics for category {CategoryId}. Status: {StatusCode}", categoryId, response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching topics for category {CategoryId}", categoryId);
                return null;
            }
        }

        public async Task<CategoryApiDto?> CreateCategoryAsync(CreateCategoryApiDto category)
        {
            try
            {
                _logger.LogInformation("Creating category {CategoryName} via API", category.Name);
                var json = JsonSerializer.Serialize(category, _jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PostAsync("/api/forumcategories", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var createdCategory = JsonSerializer.Deserialize<CategoryApiDto>(responseJson, _jsonOptions);
                    _logger.LogInformation("Successfully created category {CategoryName}", category.Name);
                    return createdCategory;
                }
                else
                {
                    _logger.LogWarning("Failed to create category {CategoryName}. Status: {StatusCode}", category.Name, response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating category {CategoryName}", category.Name);
                return null;
            }
        }

        public async Task<bool> UpdateCategoryAsync(int id, UpdateCategoryApiDto category)
        {
            try
            {
                _logger.LogInformation("Updating category {CategoryId} via API", id);
                var json = JsonSerializer.Serialize(category, _jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PutAsync($"/api/forumcategories/{id}", content);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully updated category {CategoryId}", id);
                    return true;
                }
                else
                {
                    _logger.LogWarning("Failed to update category {CategoryId}. Status: {StatusCode}", id, response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating category {CategoryId}", id);
                return false;
            }
        }

        public async Task<bool> DeleteCategoryAsync(int id)
        {
            try
            {
                _logger.LogInformation("Deleting category {CategoryId} via API", id);
                var response = await _httpClient.DeleteAsync($"/api/forumcategories/{id}");
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully deleted category {CategoryId}", id);
                    return true;
                }
                else
                {
                    _logger.LogWarning("Failed to delete category {CategoryId}. Status: {StatusCode}", id, response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting category {CategoryId}", id);
                return false;
            }
        }

        public async Task<TopicApiDto?> CreateTopicAsync(int categoryId, CreateTopicApiDto topic)
        {
            try
            {
                _logger.LogInformation("Creating topic {TopicName} in category {CategoryId} via API", topic.Name, categoryId);
                var json = JsonSerializer.Serialize(topic, _jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PostAsync($"/api/forumcategories/{categoryId}/topics", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var createdTopic = JsonSerializer.Deserialize<TopicApiDto>(responseJson, _jsonOptions);
                    _logger.LogInformation("Successfully created topic {TopicName} in category {CategoryId}", topic.Name, categoryId);
                    return createdTopic;
                }
                else
                {
                    _logger.LogWarning("Failed to create topic {TopicName} in category {CategoryId}. Status: {StatusCode}", topic.Name, categoryId, response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating topic {TopicName} in category {CategoryId}", topic.Name, categoryId);
                return null;
            }
        }

        public async Task<bool> DeleteTopicAsync(int topicId)
        {
            try
            {
                _logger.LogInformation("Deleting topic {TopicId} via API", topicId);
                var response = await _httpClient.DeleteAsync($"/api/forumcategories/topics/{topicId}");
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully deleted topic {TopicId}", topicId);
                    return true;
                }
                else
                {
                    _logger.LogWarning("Failed to delete topic {TopicId}. Status: {StatusCode}", topicId, response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting topic {TopicId}", topicId);
                return false;
            }
        }
    }

    
    public class CategoryApiDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; } = true;  // Default to true if not provided by API
        public List<TopicApiDto> Topics { get; set; } = new List<TopicApiDto>();
    }

    public class TopicApiDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CategoryId { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; } = true;  // Default to true if not provided by API
        public int PostCount { get; set; } = 0;     // Default to 0 if not provided by API
    }

    public class CreateCategoryApiDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class UpdateCategoryApiDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateTopicApiDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }
}