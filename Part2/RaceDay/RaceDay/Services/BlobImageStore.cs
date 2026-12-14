using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace RaceDay.Services
{
    /* Stores images in Azure Blob Storage [4]. The blob URL is what gets saved in the database.
       The same code works against a real storage account or the local Azurite emulator,
       because only the connection string changes. */
    public class BlobImageStore : IImageStore
    {
        private readonly BlobContainerClient _container;

        public BlobImageStore(IConfiguration config)
        {
            string connection = config["AzureBlob:ConnectionString"]
                ?? throw new InvalidOperationException("AzureBlob:ConnectionString is not configured.");
            string containerName = config["AzureBlob:ContainerName"] ?? "raceday-images";
            _container = new BlobContainerClient(connection, containerName);
        }

        public async Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string folder)
        {
            string? error = ImageStorage.Validate(file);
            if (error != null)
            {
                return (null, error);
            }

            /* Created on first use. Blob-level public read lets the browser show the image from its URL. */
            await _container.CreateIfNotExistsAsync(PublicAccessType.Blob);

            string extension = Path.GetExtension(file!.FileName).ToLowerInvariant();
            var blob = _container.GetBlobClient($"{folder}/{Guid.NewGuid():N}{extension}");

            using var stream = file.OpenReadStream();
            await blob.UploadAsync(stream, new BlobHttpHeaders { ContentType = file.ContentType });

            return (blob.Uri.ToString(), null);
        }
    }
}
