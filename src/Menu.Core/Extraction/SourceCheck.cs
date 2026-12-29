using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Menu.Core.Model;

namespace Menu.Core.Extraction;

public static partial class SourceCheck
{
    public const int MaxNameLength = 120;
    public const int MaxDescriptionLength = 300;
    public const int MaxSections = 40;
    public const int MaxItems = 400;

    [GeneratedRegex(@"\d{1,3}(?:[ \u00a0]\d{3})+(?:[.,]\d{1,2})?|\d+(?:[.,]\d{1,2})?")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"(https?://|www\.|<[a-z/]|javascript:|ignore (all|previous|the above)|system prompt|you are now|instruction)", RegexOptions.IgnoreCase)]
    private static partial Regex SuspiciousPattern();

    public static bool IsSuspicious(string text) => SuspiciousPattern().IsMatch(text);

    public static HashSet<decimal> PricesIn(string source)
    {
        var prices = new HashSet<decimal>();
        foreach (Match match in NumberPattern().Matches(source))
        {
            if (TryParsePrice(match.Value, out var value))
            {
                prices.Add(value);
            }
        }

        return prices;
    }

    public static bool TryParsePrice(string text, out decimal value)
    {
        var cleaned = text.Replace(" ", "").Replace("\u00a0", "").Replace(',', '.');
        return decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value >= 0 && value < 100000;
    }

    public static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormKC).ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static MenuDocument Validate(MenuDocument document, string source)
    {
        var prices = PricesIn(source);
        var normalizedSource = Normalize(source);
        var result = new MenuDocument
        {
            Name = Clean(document.Name, 80),
            Language = document.Language is "en" or "ka" or "ru" ? document.Language : "en",
            Currency = "GEL",
        };

        foreach (var section in document.Sections.Take(MaxSections))
        {
            var cleanSection = new MenuSection { Title = Clean(section.Title, 80) };
            foreach (var item in section.Items)
            {
                if (result.AllItems.Count() + cleanSection.Items.Count >= MaxItems)
                {
                    break;
                }

                var name = Clean(item.Name, MaxNameLength);
                if (name.Length == 0)
                {
                    continue;
                }

                var clean = new MenuItem
                {
                    Name = name,
                    Description = item.Description is null ? null : Clean(item.Description, MaxDescriptionLength) is { Length: > 0 } d ? d : null,
                    Price = item.Price is { } p && p >= 0 && p < 100000 ? decimal.Round(p, 2) : null,
                    SourcePage = item.SourcePage,
                };

                if (clean.Price is null)
                {
                    clean.Flags.Add(ItemFlags.NoPrice);
                }
                else if (!prices.Contains(clean.Price.Value))
                {
                    clean.Flags.Add(ItemFlags.PriceNotInSource);
                }

                if (!AppearsIn(Normalize(name), normalizedSource))
                {
                    clean.Flags.Add(ItemFlags.NameNotInSource);
                }

                if (IsSuspicious(name) || (clean.Description is not null && IsSuspicious(clean.Description)))
                {
                    clean.Flags.Add(ItemFlags.Suspicious);
                }

                cleanSection.Items.Add(clean);
            }

            if (cleanSection.Items.Count > 0)
            {
                result.Sections.Add(cleanSection);
            }
        }

        return result;
    }

    private static bool AppearsIn(string normalizedName, string normalizedSource)
    {
        if (normalizedName.Length == 0)
        {
            return false;
        }

        if (normalizedSource.Contains(normalizedName, StringComparison.Ordinal))
        {
            return true;
        }

        var words = normalizedName.Split(' ').Where(w => w.Length > 2).ToList();
        return words.Count > 0 && words.Count(w => normalizedSource.Contains(w, StringComparison.Ordinal)) * 2 >= words.Count + 1;
    }

    public static string Clean(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var builder = new StringBuilder();
        foreach (var c in text)
        {
            if (!char.IsControl(c) && c is not ('<' or '>'))
            {
                builder.Append(c);
            }
        }

        var collapsed = string.Join(' ', builder.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= max ? collapsed : collapsed[..max].TrimEnd();
    }
}
