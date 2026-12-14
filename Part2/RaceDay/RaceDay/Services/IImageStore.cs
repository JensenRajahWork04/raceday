namespace RaceDay.Services
{
    /* Where uploaded images are kept. The controllers only know this interface, so they do not care
       whether the image ends up in Azure Blob Storage or in the local uploads folder. */
    public interface IImageStore
    {
        /* Returns (url, error). If error is not null, the upload was rejected. */
        Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string folder);
    }
}
