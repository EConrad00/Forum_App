namespace Forum_App.Services
{
    public interface IFileUploadService
    {
        Task<string?> UploadProfilePictureAsync(IFormFile file, string userId);
        Task<bool> DeleteFileAsync(string filePath);
        bool IsValidImageFile(IFormFile file);
    }

    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileUploadService> _logger;
        private const int MaxFileSizeBytes = 5 * 1024 * 1024; 
        private readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
        private readonly string[] AllowedContentTypes = { "image/jpeg", "image/png", "image/gif" };

        public FileUploadService(IWebHostEnvironment environment, ILogger<FileUploadService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<string?> UploadProfilePictureAsync(IFormFile file, string userId)
        {
            try
            {
                if (!IsValidImageFile(file))
                {
                    return null;
                }

                
                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(uploadsPath);

                
                var extension = Path.GetExtension(file.FileName);
                var fileName = $"{userId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}{extension}";
                var filePath = Path.Combine(uploadsPath, fileName);

                
                await DeleteOldProfilePictureAsync(userId, uploadsPath);

                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                
                return $"/uploads/profiles/{fileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading profile picture for user {UserId}", userId);
                return null;
            }
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath))
                    return true;

                var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                
                if (File.Exists(fullPath))
                {
                    await Task.Run(() => File.Delete(fullPath));
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {FilePath}", filePath);
                return false;
            }
        }

        public bool IsValidImageFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            
            if (file.Length > MaxFileSizeBytes)
                return false;

            
            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
                return false;

            
            if (!AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
                return false;

            return true;
        }

        private async Task DeleteOldProfilePictureAsync(string userId, string uploadsPath)
        {
            try
            {
                var existingFiles = Directory.GetFiles(uploadsPath, $"{userId}_*");
                foreach (var existingFile in existingFiles)
                {
                    await Task.Run(() => File.Delete(existingFile));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete old profile pictures for user {UserId}", userId);
            }
        }
    }
}