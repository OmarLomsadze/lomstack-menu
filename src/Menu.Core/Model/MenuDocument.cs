using System.Text.Json;
using System.Text.Json.Serialization;

namespace Menu.Core.Model;

public sealed class MenuDocument
{
    public string Name { get; set; } = "";
    public string Language { get; set; } = "en";
    public string Currency { get; set; } = "GEL";
    public List<MenuSection> Sections { get; set; } = [];
    public string? TranslationLanguage { get; set; }
    public string TranslationStatus { get; set; } = "none";

    public IEnumerable<MenuItem> AllItems => Sections.SelectMany(s => s.Items);

    public MenuDocument Clone() => JsonSerializer.Deserialize<MenuDocument>(JsonSerializer.Serialize(this, MenuJson.Options), MenuJson.Options)!;
}

public sealed class MenuSection
{
    public string Title { get; set; } = "";
    public string? TitleTranslated { get; set; }
    public List<MenuItem> Items { get; set; } = [];
}

public sealed class MenuItem
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal? Price { get; set; }
    public string? NameTranslated { get; set; }
    public string? DescriptionTranslated { get; set; }
    public List<string> Allergens { get; set; } = [];
    public List<string> Dietary { get; set; } = [];
    public int? SourcePage { get; set; }
    public List<string> Flags { get; set; } = [];
}

public static class ItemFlags
{
    public const string PriceNotInSource = "price_not_in_source";
    public const string NoPrice = "no_price";
    public const string NameNotInSource = "name_not_in_source";
    public const string Suspicious = "suspicious_text";
}

public static class MenuJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
