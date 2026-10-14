namespace GiveAid.Web.Services;

/// <summary>Saves and removes uploaded images under wwwroot/uploads.</summary>
public interface IFileStorage
{
    Task<(string? Path, string? Error)> SaveImageAsync(IFormFile file, string folder);
    void Delete(string? webPath);
}

public class FileStorage : IFileStorage
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".jfif", ".png", ".gif", ".webp" };
    private const long MaxBytes = 3 * 1024 * 1024; // 3 MB

    private readonly IWebHostEnvironment _env;

    public FileStorage(IWebHostEnvironment env) => _env = env;

    /// <summary>Validates extension, size and file signature, then stores the image with a random name.</summary>
    public async Task<(string? Path, string? Error)> SaveImageAsync(IFormFile file, string folder)
    {
        if (file == null || file.Length == 0) return (null, "Please choose an image file.");
        if (file.Length > MaxBytes) return (null, "Image must be 3 MB or smaller.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return (null, "Only JPG, PNG, GIF or WEBP images are allowed.");

        // Read the first bytes and confirm the content really is an image (not just a renamed file).
        var header = new byte[12];
        using (var s = file.OpenReadStream())
        {
            var read = await s.ReadAsync(header, 0, header.Length);
            if (read < 12 || !HasImageSignature(header)) return (null, "The file is not a valid image.");
        }

        var safeFolder = new string(folder.Where(char.IsLetterOrDigit).ToArray());
        var dir = Path.Combine(_env.WebRootPath, "uploads", safeFolder);
        Directory.CreateDirectory(dir);

        var name = Guid.NewGuid().ToString("N") + ext;
        using (var fs = new FileStream(Path.Combine(dir, name), FileMode.Create))
        {
            await file.CopyToAsync(fs);
        }
        return ($"/uploads/{safeFolder}/{name}", null);
    }

    /// <summary>Deletes a previously uploaded file (seed images under /images are never deleted).</summary>
    public void Delete(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/uploads/")) return;
        var full = Path.GetFullPath(Path.Combine(_env.WebRootPath, webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
        var root = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads")) + Path.DirectorySeparatorChar;
        if (full.StartsWith(root) && File.Exists(full)) File.Delete(full);
    }

    private static bool HasImageSignature(byte[] h)
    {
        bool jpeg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
        bool png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
        bool gif = h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38;
        bool webp = h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
                    h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50;
        return jpeg || png || gif || webp;
    }
}
