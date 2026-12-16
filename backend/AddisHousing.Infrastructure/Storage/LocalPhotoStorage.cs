using AddisHousing.Application.Interfaces;
using Microsoft.Extensions.Hosting;

namespace AddisHousing.Infrastructure.Storage;

public class LocalPhotoStorage
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private readonly string _basePath;

    public LocalPhotoStorage(IHostEnvironment environment)
    {
        // Stored outside wwwroot (NFR-SEC-04)
        _basePath = Path.Combine(environment.ContentRootPath, "AppData", "listing-photos");
    }

    public static string? ValidatePhotos(IReadOnlyList<PhotoUploadFile> photos)
    {
        if (photos.Count < 1 || photos.Count > 10)
        {
            return "A listing must have between 1 and 10 photos.";
        }

        foreach (var photo in photos)
        {
            if (photo.Length <= 0 || photo.Length > MaxFileSizeBytes)
            {
                return $"Photo '{photo.FileName}' must be between 1 byte and 5 MB.";
            }

            var ext = Path.GetExtension(photo.FileName);
            if (!AllowedContentTypes.Contains(photo.ContentType) || !AllowedExtensions.Contains(ext))
            {
                return $"Photo '{photo.FileName}' must be JPEG, PNG, or WebP.";
            }
        }

        return null;
    }

    public async Task<string> SavePhotoAsync(Guid listingId, Guid photoId, PhotoUploadFile file, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var dir = Path.Combine(_basePath, listingId.ToString());
        Directory.CreateDirectory(dir);

        var fileName = $"{photoId}{ext}";
        var fullPath = Path.Combine(dir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await file.Content.CopyToAsync(stream, cancellationToken);

        return Path.Combine(listingId.ToString(), fileName);
    }

    public (Stream? Stream, string? ContentType) OpenRead(string relativePath)
    {
        var fullPath = Path.Combine(_basePath, relativePath);
        if (!File.Exists(fullPath))
        {
            return (null, null);
        }

        var ext = Path.GetExtension(fullPath).ToLowerInvariant();
        var contentType = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        return (new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read), contentType);
    }
}
