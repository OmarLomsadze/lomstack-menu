using System.Diagnostics;
using System.Text;
using PDFtoImage;
using SkiaSharp;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Menu.Worker.Pipeline;

public sealed record PageContent(int Page, string Text, byte[] Jpeg, bool FromOcr);

public sealed class InputRejected(string message) : Exception(message);

public sealed class DocumentReader(ILogger<DocumentReader> logger)
{
    public const int MaxPages = 8;
    public const int MinTextCharsPerPage = 40;
    private const int RenderDpi = 120;
    private const int MaxImageSide = 2000;

    public static string Detect(byte[] data)
    {
        if (data.Length > 4 && data[0] == '%' && data[1] == 'P' && data[2] == 'D' && data[3] == 'F')
        {
            return "application/pdf";
        }

        if (data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length > 8 && data[0] == 0x89 && data[1] == 'P' && data[2] == 'N' && data[3] == 'G')
        {
            return "image/png";
        }

        if (data.Length > 12 && Encoding.ASCII.GetString(data, 0, 4) == "RIFF" && Encoding.ASCII.GetString(data, 8, 4) == "WEBP")
        {
            return "image/webp";
        }

        return "unknown";
    }

    public async Task<List<PageContent>> ReadPdfAsync(byte[] pdf, Func<string, Task> progress, CancellationToken ct)
    {
        var texts = new List<string>();
        try
        {
            using var document = PdfDocument.Open(pdf, new ParsingOptions { UseLenientParsing = true });
            if (document.NumberOfPages > MaxPages)
            {
                throw new InputRejected($"The PDF has {document.NumberOfPages} pages. The limit is {MaxPages}.");
            }

            foreach (var page in document.GetPages())
            {
                texts.Add(ContentOrderTextExtractor.GetText(page));
            }
        }
        catch (InputRejected)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogInformation("PdfPig could not read the file: {Message}", ex.Message);
            throw new InputRejected("That PDF couldn't be opened. It may be damaged or password-protected.");
        }

        var pages = new List<PageContent>();
        var index = 0;
        foreach (var bitmap in Conversion.ToImages(pdf, options: new RenderOptions(Dpi: RenderDpi, WithAnnotations: false, WithFormFill: false)))
        {
            using var page = bitmap;
            ct.ThrowIfCancellationRequested();
            var text = index < texts.Count ? texts[index] : "";
            var useOcr = text.Count(char.IsLetterOrDigit) < MinTextCharsPerPage;
            if (useOcr)
            {
                await progress("ocr");
                text = await OcrAsync(page, ct);
            }

            pages.Add(new PageContent(index + 1, text, Jpeg(page), useOcr));
            index++;
            if (index >= MaxPages)
            {
                break;
            }
        }

        return pages;
    }

    public async Task<List<PageContent>> ReadImagesAsync(IReadOnlyList<byte[]> images, Func<string, Task> progress, CancellationToken ct)
    {
        var pages = new List<PageContent>();
        await progress("ocr");
        for (var i = 0; i < images.Count; i++)
        {
            using var decoded = SKBitmap.Decode(images[i]) ?? throw new InputRejected($"Photo {i + 1} couldn't be read as an image.");
            using var scaled = Downscale(decoded);
            var text = await OcrAsync(scaled, ct);
            pages.Add(new PageContent(i + 1, text, Jpeg(scaled), true));
        }

        return pages;
    }

    private static SKBitmap Downscale(SKBitmap source)
    {
        var scale = Math.Min(1.0, (double)MaxImageSide / Math.Max(source.Width, source.Height));
        var info = new SKImageInfo((int)(source.Width * scale), (int)(source.Height * scale), SKColorType.Rgba8888, SKAlphaType.Premul);
        return source.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell)) ?? source.Copy();
    }

    private static byte[] Jpeg(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 72);
        return data.ToArray();
    }

    public async Task<string> OcrAsync(SKBitmap bitmap, CancellationToken ct)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ocr-{Guid.NewGuid():N}.png");
        try
        {
            using (var image = SKImage.FromBitmap(bitmap))
            using (var data = image.Encode(SKEncodedImageFormat.Png, 100))
            await using (var file = File.Create(path))
            {
                data.SaveTo(file);
            }

            var info = new ProcessStartInfo("tesseract")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (var arg in new[] { path, "stdout", "-l", "eng+kat+rus", "--psm", "4" })
            {
                info.ArgumentList.Add(arg);
            }

            info.Environment["OMP_THREAD_LIMIT"] = "1";
            using var process = Process.Start(info) ?? throw new InvalidOperationException("tesseract did not start");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(60));
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(true);
                throw new TimeoutException("Reading the page took too long.");
            }

            return await output;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
