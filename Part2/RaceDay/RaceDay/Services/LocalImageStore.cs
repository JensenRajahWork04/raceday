namespace RaceDay.Services
{
    /* Fallback used when no Azure connection string is configured: saves under /uploads like Part 2 did. */
    public class LocalImageStore : IImageStore
    {
        private readonly string _contentRoot;

        public LocalImageStore(string contentRoot)
        {
            _contentRoot = contentRoot;
        }

        public Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string folder)
        {
            return ImageStorage.SaveAsync(file, folder, _contentRoot);
        }
    }
}
