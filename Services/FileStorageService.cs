using Microsoft.AspNetCore.StaticFiles;

namespace HospitalSystem.Services;

public sealed class FileStorageService(IWebHostEnvironment environment, IConfiguration configuration) : IFileStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".pdf", ".dcm" };
    private readonly string _root = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", "files");
    private readonly long _maxBytes = configuration.GetValue("Files:MaxBytes", 25L * 1024 * 1024);

    public async Task<(string StoredName, string ContentType)> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0 || file.Length > _maxBytes) throw new InvalidDataException("The file is empty or exceeds the 25 MB limit.");
        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension)) throw new InvalidDataException("Allowed file types are JPG, PNG, PDF, and DICOM.");
        await using var input = file.OpenReadStream();
        var header = new byte[Math.Min(132, (int)file.Length)];
        var read = await input.ReadAsync(header, cancellationToken);
        if (!HasValidSignature(extension, header.AsSpan(0, read))) throw new InvalidDataException("The file contents do not match the selected file type.");
        Directory.CreateDirectory(_root);
        var storedName = Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
        await using var output = File.Create(GetPath(storedName));
        input.Position = 0;
        await input.CopyToAsync(output, cancellationToken);
        var provider = new FileExtensionContentTypeProvider();
        if (!provider.TryGetContentType("file" + extension, out var contentType)) contentType = "application/octet-stream";
        if (extension.Equals(".dcm", StringComparison.OrdinalIgnoreCase)) contentType = "application/dicom";
        return (storedName, contentType);
    }

    public string GetPath(string storedName)
    {
        if (Path.GetFileName(storedName) != storedName) throw new InvalidDataException("Invalid storage name.");
        return Path.Combine(_root, storedName);
    }

    public void Delete(string storedName)
    {
        var path = GetPath(storedName);
        if (File.Exists(path)) File.Delete(path);
    }

    private static bool HasValidSignature(string extension, ReadOnlySpan<byte> bytes) => extension.ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        ".png" => bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        ".pdf" => bytes.Length >= 5 && bytes[..5].SequenceEqual("%PDF-"u8),
        ".dcm" => bytes.Length >= 132 && bytes.Slice(128, 4).SequenceEqual("DICM"u8),
        _ => false
    };
}
