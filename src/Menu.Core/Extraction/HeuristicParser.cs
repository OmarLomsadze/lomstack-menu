using System.Text.RegularExpressions;
using Menu.Core.Model;

namespace Menu.Core.Extraction;

public static partial class HeuristicParser
{
    [GeneratedRegex(@"^(?<name>.+?)[\s.·…_\-–—:]*(?<price>\d{1,4}(?:[.,]\d{1,2})?)\s*(?:₾|gel|ლ\.?|ლარი|lari|руб|₽|\$|€)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ItemLine();

    [GeneratedRegex(@"^(?:₾|gel)\s*(?<price>\d{1,4}(?:[.,]\d{1,2})?)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex PriceOnly();

    public static MenuDocument Parse(string text, string language)
    {
        var document = new MenuDocument { Language = language };
        MenuSection? section = null;
        MenuItem? last = null;
        string? pendingName = null;
        var page = 1;

        foreach (var raw in text.Split('\n'))
        {
            if (raw.Contains('\f'))
            {
                page++;
            }

            var line = raw.Replace('\f', ' ').Trim();
            if (line.Length == 0)
            {
                last = null;
                continue;
            }

            if (pendingName is not null && PriceOnly().Match(line) is { Success: true } lone && SourceCheck.TryParsePrice(lone.Groups["price"].Value, out var lonePrice))
            {
                last = Add(ref section, document, pendingName, lonePrice, page);
                pendingName = null;
                continue;
            }

            var match = ItemLine().Match(line);
            if (match.Success && SourceCheck.TryParsePrice(match.Groups["price"].Value, out var price) && match.Groups["name"].Value.Trim().Length >= 2 && !LooksLikeNoise(match.Groups["name"].Value))
            {
                if (pendingName is not null)
                {
                    StartSection(ref section, document, pendingName);
                }

                pendingName = null;
                last = Add(ref section, document, match.Groups["name"].Value.Trim(' ', '.', '·', '-', '–', ':'), price, page);
                continue;
            }

            if (pendingName is not null)
            {
                StartSection(ref section, document, pendingName);
                pendingName = null;
            }

            if (last is not null && LooksLikeDescription(line))
            {
                last.Description = last.Description is null ? line : $"{last.Description} {line}";
                continue;
            }

            if (document.Name.Length == 0 && document.Sections.Count == 0 && section is null)
            {
                document.Name = line;
                continue;
            }

            pendingName = line;
            last = null;
        }

        if (section is { Items.Count: > 0 } && !document.Sections.Contains(section))
        {
            document.Sections.Add(section);
        }

        return document;
    }

    private static MenuItem Add(ref MenuSection? section, MenuDocument document, string name, decimal price, int page)
    {
        if (section is null)
        {
            section = new MenuSection { Title = "Menu" };
            document.Sections.Add(section);
        }

        var item = new MenuItem { Name = name, Price = price, SourcePage = page };
        section.Items.Add(item);
        return item;
    }

    private static void StartSection(ref MenuSection? section, MenuDocument document, string title)
    {
        section = new MenuSection { Title = title.Trim(':', ' ') };
        document.Sections.Add(section);
    }

    private static bool LooksLikeDescription(string line)
    {
        if (SourceCheck.IsSuspicious(line))
        {
            return false;
        }

        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var list = words.Length >= 3 && line.Contains(',');
        if (line[0] is >= 'ა' and <= 'ჿ')
        {
            return list || words.Length >= 5;
        }

        if (char.IsLower(line[0]))
        {
            return line.Length > 12;
        }

        var lowercase = words.Skip(1).Count(w => char.IsLower(w[0]));
        return line.StartsWith("With ", StringComparison.Ordinal) || (lowercase * 2 >= words.Length - 1 && (list || words.Length >= 4));
    }

    private static bool LooksLikeNoise(string name) =>
        name.Any(char.IsDigit) && name.Count(char.IsLetter) < 3;
}
