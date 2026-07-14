using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using MoveIt.Models;

namespace MoveIt.Services;

public interface IImageService
{
    Task<TicketImage> UploadImageStreamingAsync(HttpRequest request, string ticketId, string stepKey, string uploadedBy, CancellationToken ct);
}

public class ImageService : IImageService
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ImageService> _logger;
    private readonly MockDataService _data;
    private readonly int MaxPhotosPerTicketPerDay = 60;
    private readonly long MaxFileSizeInBytes = 15 * 1024 * 1024; // 15MB

    public ImageService(IWebHostEnvironment env, ILogger<ImageService> logger, MockDataService data)
    {
        _env = env;
        _logger = logger;
        _data = data;
    }

    public async Task<TicketImage> UploadImageStreamingAsync(HttpRequest request, string ticketId, string stepKey, string uploadedBy, CancellationToken ct)
    {
        // Check daily limit
        var todayCount = _data.GetTodayImageCount(ticketId);
        if (todayCount >= MaxPhotosPerTicketPerDay)
        {
            throw new InvalidOperationException($"Daily limit of {MaxPhotosPerTicketPerDay} photos reached for ticket {ticketId}");
        }

        var boundary = GetBoundary(MediaTypeHeaderValue.Parse(request.ContentType));
        var reader = new MultipartReader(boundary, request.Body);

        // Build folder: /uploads/{ticketId}/{date}/
        var dateFolder = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var uploadsRoot = Path.Combine(_env.ContentRootPath, "uploads", ticketId, dateFolder);
        Directory.CreateDirectory(uploadsRoot);

        var thumbRoot = Path.Combine(uploadsRoot, "thumbs");
        Directory.CreateDirectory(thumbRoot);

        string? originalPath = null;
        long fileSize = 0;
        string? originalFileName = null;

        var section = await reader.ReadNextSectionAsync(ct);
        while (section != null)
        {
            var disposition = ContentDispositionHeaderValue.Parse(section.ContentDisposition);
            if (disposition.Name.Value == "image")
            {
                originalFileName = $"img_{DateTime.UtcNow:yyyyMMddHHmmssfff}.jpg";
                originalPath = Path.Combine(uploadsRoot, originalFileName);

                // Stream directly to disk - never buffer in RAM
                using var fileStream = new FileStream(
                    originalPath, FileMode.Create, FileAccess.Write,
                    FileShare.None, bufferSize: 65536, useAsync: true);

                await section.Body.CopyToAsync(fileStream, ct);
                fileSize = fileStream.Length;

                if (fileSize > MaxFileSizeInBytes)
                {
                    File.Delete(originalPath);
                    throw new InvalidOperationException($"File too large: {fileSize / 1024 / 1024}MB. Maximum is {MaxFileSizeInBytes / 1024 / 1024}MB.");
                }

                _logger.LogInformation("Streamed image to disk: {Path} ({Size} bytes)", originalPath, fileSize);
            }
            section = await reader.ReadNextSectionAsync(ct);
        }

        if (originalPath == null || originalFileName == null)
        {
            throw new InvalidOperationException("No image file found in request.");
        }

        // Save DB record immediately - thumbnail generated asynchronously
        var thumbName = $"thumb_{originalFileName}";
        var thumbPath = Path.Combine(thumbRoot, thumbName);

        var image = _data.AddImage(new TicketImage
        {
            TicketId = ticketId,
            StepKey = stepKey,
            OriginalPath = originalPath,
            ThumbPath = thumbPath,
            OriginalUrl = $"/uploads/{ticketId}/{dateFolder}/{originalFileName}",
            ThumbUrl = $"/uploads/{ticketId}/{dateFolder}/thumbs/{thumbName}",
            FileSizeInBytes = fileSize,
            Status = "processing",
            UploadedBy = uploadedBy,
            UploadedAt = DateTime.UtcNow
        });

        // Generate thumbnail in background - don't block the response pipeline
        _ = Task.Run(async () =>
        {
            try
            {
                await GenerateThumbnailAsync(originalPath, thumbPath, 300, 300, CancellationToken.None);
                image.Status = "done";
                _logger.LogInformation("Thumbnail generated for image {Id}", image.Id);
            }
            catch (Exception ex)
            {
                image.Status = "failed";
                _logger.LogError(ex, "Thumbnail generation failed for image {Id}", image.Id);
            }
        }, CancellationToken.None);

        return image;
    }

    private async Task GenerateThumbnailAsync(string sourcePath, string thumbPath, int maxWidth, int maxHeight, CancellationToken ct)
    {
        // In production: use SixLabors.ImageSharp
        // Install-Package SixLabors.ImageSharp
        //
        // using var img = await Image.LoadAsync(sourcePath, ct);
        // img.Mutate(x => x.Resize(new ResizeOptions {
        //     Size = new Size(maxWidth, maxHeight),
        //     Mode = ResizeMode.Max
        // }));
        // await img.SaveAsJpegAsync(thumbPath, new JpegEncoder { Quality = 85 }, ct);

        // Mock: Just copy the file (simulates thumbnail in dev environment)
        await Task.Delay(200, ct);
        File.Copy(sourcePath, thumbPath, overwrite: true);
    }

    private static string GetBoundary(MediaTypeHeaderValue contentType)
    {
        var boundary = HeaderUtilities.RemoveQuotes(contentType.Boundary).Value;
        if (string.IsNullOrWhiteSpace(boundary))
        {
            throw new InvalidDataException("Missing content-type boundary.");
        }
        if (boundary.Length > 70)
        {
            throw new InvalidDataException("Multipart boundary too long.");
        }
        return boundary;
    }
}