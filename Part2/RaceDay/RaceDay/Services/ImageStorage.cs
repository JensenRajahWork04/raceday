namespace RaceDay.Services
{
    /* Validates an uploaded image and saves it under /uploads/<folder>/.
       Part 3 will replace the saving step with Azure Blob Storage. */
    public static class ImageStorage
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxBytes = 2 * 1024 * 1024; /* 2 MB */

        /* Shared by the local and the Blob store. Returns an error message, or null when the file is acceptable. */
        public static string? Validate(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return "No file was uploaded.";
            }
            if (file.Length > MaxBytes)
            {
                return "File is too large (maximum 2 MB).";
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return "Only .jpg, .jpeg, .png and .webp images are allowed.";
            }
            return null;
        }

        /* Returns (url, error). If error is not null, the upload was rejected. */
        public static async Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string folder, string contentRoot)
        {
            string? error = Validate(file);
            if (error != null)
            {
                return (null, error);
            }

            string extension = Path.GetExtension(file!.FileName).ToLowerInvariant();
            string folderPath = Path.Combine(contentRoot, "uploads", folder);
            Directory.CreateDirectory(folderPath);

            /* A random name stops users overwriting each other's files or sneaking in odd paths */
            string fileName = Guid.NewGuid().ToString("N") + extension;
            using (var stream = File.Create(Path.Combine(folderPath, fileName)))
            {
                await file.CopyToAsync(stream);
            }
            return ($"/uploads/{folder}/{fileName}", null);
        }
    }
}