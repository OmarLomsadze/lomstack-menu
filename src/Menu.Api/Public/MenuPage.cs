using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Menu.Core.Model;
using Menu.Core.Publishing;

namespace Menu.Api.Public;

public static class MenuPage
{
    private static readonly HtmlEncoder Html = HtmlEncoder.Default;

    private static readonly Dictionary<string, (string En, string Ka)> Labels = new()
    {
        ["machine"] = ("Machine translation, not yet checked by the venue.", "მანქანური თარგმანი, დაწესებულებას ჯერ არ შეუმოწმებია."),
        ["responsibility"] = ("Prices, allergens and dietary information are provided by the venue, which is responsible for them. Ask staff if you have an allergy.", "ფასებზე, ალერგენებსა და კვებით ინფორმაციაზე პასუხისმგებელია დაწესებულება. ალერგიის შემთხვევაში ჰკითხეთ პერსონალს."),
        ["report"] = ("Report this page", "ამ გვერდის შესახებ შეტყობინება"),
        ["made"] = ("Made with LomStack Menu", "შექმნილია LomStack Menu-ით"),
        ["allergens"] = ("Contains", "შეიცავს"),
        ["sections"] = ("Sections", "განყოფილებები"),
    };

    public static (string Html, string StyleHash) Render(MenuDocument menu, string slug, string themeKey, string accent, bool translated, DateTimeOffset publishedAt)
    {
        var theme = Themes.Get(themeKey);
        var accentText = Colors.CorrectForContrast(Colors.CorrectForContrast(accent, theme.Background), theme.Surface);
        var lang = translated && menu.TranslationLanguage is { } t ? t : menu.Language;
        var ui = lang == "ka" ? 1 : 0;
        string L(string key) => ui == 1 ? Labels[key].Ka : Labels[key].En;
        var css = Css(theme, accentText);
        var styleHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(css)));

        var b = new StringBuilder(8192);
        b.Append("<!doctype html><html lang=\"").Append(lang).Append("\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        b.Append("<title>").Append(E(menu.Name)).Append("</title>");
        b.Append("<meta name=\"theme-color\" content=\"").Append(theme.Background).Append("\">");
        b.Append("<style>").Append(css).Append("</style></head><body>");
        b.Append("<header><h1>").Append(E(menu.Name)).Append("</h1>");
        if (menu.TranslationLanguage is { } other)
        {
            var other1 = translated ? menu.Language : other;
            b.Append("<p class=\"langs\"><a href=\"").Append(E(slug)).Append(translated ? "" : "?lang=" + E(other)).Append("\" hreflang=\"").Append(other1).Append("\" lang=\"").Append(other1).Append("\">")
                .Append(other1 == "ka" ? "ქართულად" : other1 == "ru" ? "По-русски" : "In English").Append("</a></p>");
        }

        if (translated && menu.TranslationStatus == "machine")
        {
            b.Append("<p class=\"note\">").Append(L("machine")).Append("</p>");
        }

        if (menu.Sections.Count > 1)
        {
            b.Append("<nav aria-label=\"").Append(L("sections")).Append("\"><ul>");
            for (var i = 0; i < menu.Sections.Count; i++)
            {
                b.Append("<li><a href=\"#s").Append(i).Append("\">").Append(E(SectionTitle(menu.Sections[i], translated))).Append("</a></li>");
            }

            b.Append("</ul></nav>");
        }

        b.Append("</header><main>");
        for (var i = 0; i < menu.Sections.Count; i++)
        {
            var section = menu.Sections[i];
            b.Append("<section aria-labelledby=\"s").Append(i).Append("\"><h2 id=\"s").Append(i).Append("\">").Append(E(SectionTitle(section, translated))).Append("</h2><ul class=\"items\">");
            foreach (var item in section.Items)
            {
                var name = translated && item.NameTranslated is { Length: > 0 } n ? n : item.Name;
                var description = translated ? item.DescriptionTranslated ?? item.Description : item.Description;
                b.Append("<li><div class=\"row\"><span class=\"name\">").Append(E(name)).Append("</span>");
                if (item.Price is { } price)
                {
                    b.Append("<span class=\"price\">").Append(price.ToString(price % 1 == 0 ? "0" : "0.00", CultureInfo.InvariantCulture)).Append("&nbsp;₾</span>");
                }

                b.Append("</div>");
                if (!string.IsNullOrWhiteSpace(description))
                {
                    b.Append("<p class=\"desc\">").Append(E(description)).Append("</p>");
                }

                if (item.Dietary.Count > 0 || item.Allergens.Count > 0)
                {
                    b.Append("<p class=\"tags\">");
                    foreach (var tag in item.Dietary)
                    {
                        b.Append("<span class=\"tag\">").Append(E(tag)).Append("</span> ");
                    }

                    if (item.Allergens.Count > 0)
                    {
                        b.Append("<span class=\"allergens\">").Append(L("allergens")).Append(": ").Append(E(string.Join(", ", item.Allergens))).Append("</span>");
                    }

                    b.Append("</p>");
                }

                b.Append("</li>");
            }

            b.Append("</ul></section>");
        }

        b.Append("</main><footer><p>").Append(L("responsibility")).Append("</p>");
        b.Append("<p><a href=\"../report/").Append(E(slug)).Append("\">").Append(L("report")).Append("</a> · <a href=\"../\">").Append(L("made")).Append("</a></p>");
        b.Append("<p class=\"date\">").Append(publishedAt.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)).Append("</p></footer></body></html>");
        return (b.ToString(), styleHash);
    }

    private static string SectionTitle(MenuSection section, bool translated) =>
        translated && section.TitleTranslated is { Length: > 0 } t ? t : section.Title;

    private static string E(string? value) => Html.Encode(value ?? "");

    private static string Css(Theme t, string accent) =>
        $$"""
        *{box-sizing:border-box}html{-webkit-text-size-adjust:100%}body{margin:0;background:{{t.Background}};color:{{t.Text}};font:16px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,"Noto Sans Georgian","Noto Sans",sans-serif}
        header,main,footer{max-width:40rem;margin:0 auto;padding:0 1.1rem}header{padding-top:2.2rem}h1{font-size:2rem;line-height:1.15;margin:0 0 .6rem;letter-spacing:-.01em}
        .langs{margin:.2rem 0 .6rem}a{color:{{accent}};text-underline-offset:.18em}a:focus-visible{outline:3px solid {{accent}};outline-offset:2px;border-radius:3px}
        .note{background:{{t.Surface}};border:1px solid {{t.Line}};border-radius:8px;padding:.55rem .8rem;font-size:.9rem;color:{{t.Muted}}}
        nav ul{list-style:none;display:flex;flex-wrap:wrap;gap:.4rem;padding:0;margin:.9rem 0 0}nav a{display:inline-block;padding:.35rem .8rem;border:1px solid {{t.Line}};border-radius:999px;text-decoration:none;background:{{t.Surface}};font-size:.92rem}
        section{margin-top:1.8rem}h2{font-size:1.25rem;margin:0 0 .4rem;padding-bottom:.35rem;border-bottom:2px solid {{accent}}}
        .items{list-style:none;margin:0;padding:0}.items li{padding:.75rem 0;border-bottom:1px solid {{t.Line}}}.row{display:flex;justify-content:space-between;gap:1rem;align-items:baseline}
        .name{font-weight:600}.price{font-weight:700;white-space:nowrap;font-variant-numeric:tabular-nums}.desc{margin:.2rem 0 0;color:{{t.Muted}};font-size:.94rem}
        .tags{margin:.35rem 0 0;font-size:.82rem;color:{{t.Muted}}}.tag{display:inline-block;border:1px solid {{t.Line}};border-radius:999px;padding:0 .5rem;margin-right:.2rem}
        footer{margin-top:2.5rem;padding-bottom:2.5rem;font-size:.85rem;color:{{t.Muted}}}footer p{margin:.4rem 0}.date{font-size:.78rem}
        """;
}
