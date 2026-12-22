using Menu.Core.Model;

namespace Menu.Api;

public static class Dto
{
    public static async Task<object> ForOwnerAsync(MenuRow menu, MenuStore store, CancellationToken ct)
    {
        var job = await store.LatestJobAsync(menu.Id, ct);
        return new
        {
            menu.Id,
            menu.Status,
            job = job is null ? null : new { job.Kind, job.Status, job.Stage, error = job.Status == "failed" ? job.ErrorMessage : null },
            menu.Language,
            menu.FileKind,
            menu.PageCount,
            menu.Extractor,
            menu.Neurons,
            extractionSeconds = menu.ExtractionMs is { } ms ? Math.Round(ms / 1000.0, 1) : (double?)null,
            menu.SourceText,
            draft = menu.Draft,
            openFlags = menu.Draft is null ? 0 : OwnerEdits.OpenFlags(menu.Draft),
            menu.Slug,
            menu.Theme,
            menu.Accent,
            menu.PublishedAt,
            publicUrl = menu.Slug is null ? null : $"m/{menu.Slug}",
            filesDeleted = menu.FilesDeletedAt is not null,
            menu.TakenDownReason,
            allergens = OwnerEdits.AllergenVocabulary,
            dietary = OwnerEdits.DietaryVocabulary,
            isSample = menu.Id == Sample.Id,
        };
    }
}
