using Menu.Worker.Pipeline;
using Microsoft.Extensions.Logging.Abstractions;

namespace Menu.Tests;

public class PdfReadingTests
{
    private static string TestSet => Path.Combine(AppContext.BaseDirectory, "menus");

    public static TheoryData<string> TextPdfs()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "menus"), "*-text*.pdf").Order())
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(TextPdfs))]
    public async Task Text_pdfs_are_read_without_ocr_and_parsed_offline(string file)
    {
        var processor = new MenuProcessor(new DocumentReader(NullLogger<DocumentReader>.Instance), new OfflineParser(), NullLogger<MenuProcessor>.Instance);
        var result = await processor.ProcessAsync("pdf", [await File.ReadAllBytesAsync(Path.Combine(TestSet, file))], null, _ => Task.CompletedTask, CancellationToken.None);
        Assert.Single(result.Pages);
        Assert.False(result.Pages[0].FromOcr);
        Assert.NotEmpty(result.Pages[0].Jpeg);
        Assert.True(result.Document.AllItems.Count() >= 4);
        Assert.All(result.Document.AllItems, i => Assert.DoesNotContain(Menu.Core.Model.ItemFlags.PriceNotInSource, i.Flags));
    }

    [Fact]
    public async Task A_file_that_is_not_a_pdf_is_refused()
    {
        var reader = new DocumentReader(NullLogger<DocumentReader>.Instance);
        await Assert.ThrowsAsync<InputRejected>(() => reader.ReadPdfAsync("%PDF-1.7 not really a pdf"u8.ToArray(), _ => Task.CompletedTask, CancellationToken.None));
    }

    [Fact]
    public void File_types_are_detected_from_their_bytes()
    {
        Assert.Equal("application/pdf", DocumentReader.Detect("%PDF-1.7"u8.ToArray()));
        Assert.Equal("image/jpeg", DocumentReader.Detect([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("unknown", DocumentReader.Detect("<html>"u8.ToArray()));
    }
}
