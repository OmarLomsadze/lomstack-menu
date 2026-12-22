using System.Text.RegularExpressions;
using Menu.Core.Extraction;
using Menu.Core.Model;

namespace Menu.Api;

public static partial class OwnerEdits
{
    public static readonly string[] AllergenVocabulary = ["gluten", "crustaceans", "eggs", "fish", "peanuts", "soy", "milk", "nuts", "celery", "mustard", "sesame", "sulphites", "lupin", "molluscs"];
    public static readonly string[] DietaryVocabulary = ["vegetarian", "vegan", "spicy", "gluten-free", "halal", "lenten"];

    private static readonly HashSet<string> Reserved = ["admin", "api", "m", "edit", "new", "report", "about", "privacy", "terms", "sample", "lomstack", "www", "help", "how-it-works"];

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{1,38}[a-z0-9])$")]
    private static partial Regex SlugPattern();

    public static MenuDocument Apply(MenuDocument submitted, MenuDocument current, string source)
    {
        var validated = SourceCheck.Validate(submitted, source);
        validated.Language = current.Language;
        validated.TranslationLanguage = current.TranslationLanguage;
        validated.TranslationStatus = current.TranslationStatus;
        var submittedItems = submitted.Sections.SelectMany(s => s.Items.Where(i => SourceCheck.Clean(i.Name, SourceCheck.MaxNameLength).Length > 0)).ToList();
        var validatedItems = validated.AllItems.ToList();
        for (var i = 0; i < validatedItems.Count && i < submittedItems.Count; i++)
        {
            var from = submittedItems[i];
            var to = validatedItems[i];
            to.Allergens = from.Allergens.Select(a => a.Trim().ToLowerInvariant()).Where(AllergenVocabulary.Contains).Distinct().ToList();
            to.Dietary = from.Dietary.Select(d => d.Trim().ToLowerInvariant()).Where(DietaryVocabulary.Contains).Distinct().ToList();
            to.NameTranslated = from.NameTranslated is null ? null : SourceCheck.Clean(from.NameTranslated, SourceCheck.MaxNameLength);
            to.DescriptionTranslated = from.DescriptionTranslated is null ? null : SourceCheck.Clean(from.DescriptionTranslated, SourceCheck.MaxDescriptionLength);
            to.Flags.Remove(ItemFlags.NameNotInSource);
            if (from.Flags.Contains("confirmed"))
            {
                to.Flags.Clear();
                to.Flags.Add("confirmed");
            }
        }

        var submittedSections = submitted.Sections.Where(s => s.Items.Any(i => SourceCheck.Clean(i.Name, 1).Length > 0)).ToList();
        for (var i = 0; i < validated.Sections.Count && i < submittedSections.Count; i++)
        {
            validated.Sections[i].TitleTranslated = submittedSections[i].TitleTranslated is null ? null : SourceCheck.Clean(submittedSections[i].TitleTranslated, 80);
        }

        return validated;
    }

    public static MenuDocument ForPublishing(MenuDocument draft, string name)
    {
        var published = draft.Clone();
        published.Name = SourceCheck.Clean(name, 80);
        foreach (var item in published.AllItems)
        {
            item.Flags.Clear();
            item.SourcePage = null;
        }

        return published;
    }

    public static string? SlugError(string? slug)
    {
        if (slug is null || !SlugPattern().IsMatch(slug))
        {
            return "Use 3–40 lowercase letters, numbers and hyphens, starting and ending with a letter or number.";
        }

        return Reserved.Contains(slug) ? "That address is reserved. Choose another." : null;
    }

    public static int OpenFlags(MenuDocument draft) =>
        draft.AllItems.Count(i => i.Flags.Any(f => f is ItemFlags.PriceNotInSource or ItemFlags.NoPrice or ItemFlags.Suspicious));
}
