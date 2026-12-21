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
    private readonly string _verificationBasePath;

    public LocalPhotoStorage(IHostEnvironment environment)
    {
        // Stored outside wwwroot (NFR-SEC-04, NFR-SEC-03)
        _basePath = Path.Combine(environment.ContentRootPath, "AppData", "listing-photos");
        _verificationBasePath = Path.Combine(environment.ContentRootPath, "AppData", "verification-photos");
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

    public (Stream? Stream, string? ContentType) OpenRead(string relativePath) =>
        OpenReadFrom(_basePath, relativePath);

    public void DeletePhoto(string relativePath)
    {
        var fullPath = Path.Combine(_basePath, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    public async Task<string> SaveVerificationPhotoAsync(Guid submissionId, string side, PhotoUploadFile file, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var dir = Path.Combine(_verificationBasePath, submissionId.ToString());
        Directory.CreateDirectory(dir);

        var fileName = $"{side}{ext}";
        var fullPath = Path.Combine(dir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await file.Content.CopyToAsync(stream, cancellationToken);

        return Path.Combine(submissionId.ToString(), fileName);
    }

    public (Stream? Stream, string? ContentType) OpenVerificationRead(string relativePath) =>
        OpenReadFrom(_verificationBasePath, relativePath);

    public void DeleteVerificationPhoto(string relativePath)
    {
        var fullPath = Path.Combine(_verificationBasePath, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static (Stream? Stream, string? ContentType) OpenReadFrom(string root, string relativePath)
    {
        var fullPath = Path.Combine(root, relativePath);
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
