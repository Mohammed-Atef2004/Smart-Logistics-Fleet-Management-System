using Domain.Claims.Errors;
using Domain.SharedKernel;

namespace Domain.Claims.ValueObjects;

/// <summary>
/// Supporting document attached to a claim. The public record constructor is
/// kept for EF Core materialisation; application code goes through
/// <see cref="Create"/>, which validates the payload and enforces the size cap.
/// </summary>
public record ClaimDocument(
    string FileName,
    string FileUrl,
    string ContentType,
    long FileSizeBytes,
    DateTime UploadedAt)
{
    public const long MaxSizeBytes = 10 * 1024 * 1024; // 10MB
    public const int MaxFileNameLength = 255;
    public const int MaxFileUrlLength = 1000;
    public const int MaxContentTypeLength = 100;

    public static Result<ClaimDocument> Create(
        string? fileName,
        string? fileUrl,
        string? contentType,
        long fileSizeBytes)
    {
        var normalizedName = fileName?.Trim();
        var normalizedUrl = fileUrl?.Trim();
        var normalizedType = contentType?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedName)
            || string.IsNullOrWhiteSpace(normalizedUrl)
            || string.IsNullOrWhiteSpace(normalizedType)
            || fileSizeBytes <= 0)
            return Result<ClaimDocument>.Failure(ClaimErrors.InvalidDocument);

        if (normalizedName.Length > MaxFileNameLength
            || normalizedUrl.Length > MaxFileUrlLength
            || normalizedType.Length > MaxContentTypeLength)
            return Result<ClaimDocument>.Failure(ClaimErrors.InvalidDocument);

        if (fileSizeBytes > MaxSizeBytes)
            return Result<ClaimDocument>.Failure(ClaimErrors.DocumentTooLarge);

        return Result<ClaimDocument>.Success(
            new ClaimDocument(normalizedName, normalizedUrl, normalizedType, fileSizeBytes, DateTime.UtcNow));
    }

    public bool ExceedsMaxSize() => FileSizeBytes > MaxSizeBytes;

    public override string ToString() => $"{FileName} ({FileSizeBytes / 1024}KB)";
}
