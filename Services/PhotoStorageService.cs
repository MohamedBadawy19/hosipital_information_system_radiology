namespace HospitalSystem.Services;


public interface IPhotoStorageService
{
    /// <summary>Returns null if the file is a valid image, otherwise a human-readable error message.</summary>
    Task<string?> ValidateAsync(IFormFile file, CancellationToken ct = default);

    /// <summary>Saves the image under wwwroot/uploads/patients and returns the web path to store in the database.</summary>
    Task<string> SaveAsync(IFormFile file, CancellationToken ct = default);

    /// <summary>Deletes a previously saved image. Safe to call with null or a missing file.</summary>
    void Delete(string? photoPath);
}

public class PhotoStorageService : IPhotoStorageService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly IWebHostEnvironment _env;

    // ASP.NET Core injects IWebHostEnvironment automatically
    public PhotoStorageService(IWebHostEnvironment env)
    {
        _env = env;
    }

    // <project>/wwwroot/uploads/patients  (anything inside wwwroot is served as a public static file)
    private string UploadFolder =>
        Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads", "patients");

    public async Task<string?> ValidateAsync(IFormFile file, CancellationToken ct = default)
    {
        if (file.Length == 0)
            return "The selected file is empty.";

        if (file.Length > MaxFileSizeBytes)
            return "The photo is too large. The maximum size is 5 MB.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return "Only JPG, PNG, or WebP images are allowed.";

        // The extension can be faked (a .exe renamed to .jpg), so also check the first bytes of the file.
        if (!await HasValidSignatureAsync(file, extension, ct))
            return "The file is not a valid image.";

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        var error = await ValidateAsync(file, ct);
        if (error != null)
            throw new InvalidOperationException(error);

        Directory.CreateDirectory(UploadFolder); // does nothing if it already exists

        // A random name avoids clashes and ignores whatever name the user's file had.
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(UploadFolder, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, ct);
        }

        // This web path (not the disk path) is what goes into patients.photo_path
        // and what <img src="..."> uses in the browser.
        return $"/uploads/patients/{fileName}";
    }

    public void Delete(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath))
            return;

        // GetFileName keeps only the last part, so a bad value like "../../x" cannot escape the uploads folder.
        var fileName = Path.GetFileName(photoPath);
        if (string.IsNullOrEmpty(fileName))
            return;

        var fullPath = Path.Combine(UploadFolder, fileName);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string extension, CancellationToken ct)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        if (read < header.Length)
            return false;

        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            // WebP files start with "RIFF" and have "WEBP" at bytes 8-11.
            ".webp" => header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                       && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }
}
