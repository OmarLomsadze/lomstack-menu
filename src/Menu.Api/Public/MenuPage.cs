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
        b.Append("<style>").Append(css).Append("</style></head><body class=\"").Append(theme.Key).Append("\">");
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

        b.Append("</header>");
        if (menu.Sections.Count > 1)
        {
            b.Append("<nav aria-label=\"").Append(L("sections")).Append("\"><ul>");
            for (var i = 0; i < menu.Sections.Count; i++)
            {
                b.Append("<li><a href=\"#s").Append(i).Append("\">").Append(E(SectionTitle(menu.Sections[i], translated))).Append("</a></li>");
            }

            b.Append("</ul></nav>");
        }

        b.Append("<main>");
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
        b.Append("<p>").Append(publishedAt.ToString(lang == "en" ? "d MMMM yyyy" : "dd.MM.yyyy", CultureInfo.InvariantCulture)).Append("</p>");
        b.Append("<p class=\"links\"><a href=\"../report/").Append(E(slug)).Append("\">").Append(L("report")).Append("</a><a href=\"../\">").Append(L("made")).Append("</a></p></footer></body></html>");
        return (b.ToString(), styleHash);
    }

    private static string SectionTitle(MenuSection section, bool translated) =>
        translated && section.TitleTranslated is { Length: > 0 } t ? t : section.Title;

    private static string E(string? value) => Html.Encode(value ?? "");

    public static string Missing(bool removed) =>
        $$"""
        <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{{(removed ? "This menu was removed" : "Menu not found")}}</title><style>
        *{box-sizing:border-box}body{margin:0;min-height:100vh;display:grid;place-items:center;padding:1.5rem;background:#eae8f2;color:#24135f;font:18px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,"Noto Sans Georgian",sans-serif}
        main{width:min(100%,30rem);padding:3rem 2rem 2rem;background:#ffe26a;box-shadow:-.7rem .7rem 0 #fff}h1{margin:0;font-size:2.4rem;line-height:1.05;letter-spacing:-.03em}h2{margin:.6rem 0 0;font-size:1.4rem;line-height:1.3}p{margin:1.4rem 0 0}
        a{color:inherit;font-weight:700;display:inline-block;padding:.6rem 0;text-underline-offset:.2em}a:focus-visible{outline:3px solid #1757d6;outline-offset:2px}
        </style></head><body><main><h1>{{(removed ? "This menu was removed" : "Menu not found")}}</h1><h2 lang="ka">{{(removed ? "ეს მენიუ წაიშალა" : "მენიუ ვერ მოიძებნა")}}</h2><p>Ask the venue for its current menu.<br><span lang="ka">ჰკითხეთ დაწესებულებას მოქმედი მენიუ.</span></p><p><a href="../">LomStack Menu</a></p></main></body></html>
        """;

    private static string Css(Theme t, string accent) =>
        $$"""
        *{box-sizing:border-box}html{-webkit-text-size-adjust:100%;scroll-padding-top:4.5rem}body{margin:0;background:{{t.Background}};color:{{t.Text}};font:17px/1.45 system-ui,-apple-system,"Segoe UI",Roboto,"Noto Sans Georgian","Noto Sans",sans-serif;overflow-wrap:break-word}
        header,main,footer,nav ul{width:min(100% - 2.2rem,42rem);margin:0 auto}header{padding:2.4rem 0 1.2rem}h1{font-size:clamp(2.5rem,11vw,4rem);line-height:1;margin:0;letter-spacing:-.035em;font-weight:800;text-wrap:balance}h1:lang(ka),h2:lang(ka){letter-spacing:0;line-height:1.2}h1:lang(ka){font-size:clamp(2rem,8vw,3.1rem)}
        a{color:{{accent}};text-underline-offset:.2em}a:focus-visible{outline:3px solid {{accent}};outline-offset:2px;border-radius:3px}.langs{margin:.6rem 0 0}.langs a{display:inline-block;padding:.6rem 0;font-weight:600}
        .note{margin:.6rem 0 0;padding:.7rem .9rem;background:{{t.Surface}};color:{{t.Muted}};font-size:.94rem}
        nav{position:sticky;top:0;z-index:1;background:{{t.Background}};border-block:1px solid {{t.Line}}}nav ul{list-style:none;display:flex;gap:1.5rem;padding:0;overflow-x:auto;scrollbar-width:none}nav li{flex:none;max-width:75vw}nav a{display:block;padding:.75rem 0;min-height:2.9rem;font-weight:600;text-decoration:none;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}nav a:focus-visible{outline-offset:-3px}
        section{margin-top:2.4rem}h2{font-size:1.7rem;line-height:1.1;margin:0 0 .5rem;letter-spacing:-.02em;text-wrap:balance}
        .items{list-style:none;margin:0;padding:0}.items li{padding:.6rem 0}.row{display:flex;gap:.5rem;align-items:baseline}.row::before{content:"";order:1;flex:1 0 1rem}
        .name{font-weight:600}.price{order:2;font-weight:700;white-space:nowrap;font-variant-numeric:tabular-nums}.desc,.tags{margin:.15rem 3.5rem 0 0;color:{{t.Muted}};font-size:.95rem}.tag{font-weight:600;margin-right:.6rem}
        footer{margin-top:3.5rem;padding:1.2rem 0 2.5rem;border-top:1px solid {{t.Line}};font-size:.92rem;color:{{t.Muted}}}footer p{margin:0 0 .6rem}.links{display:flex;flex-wrap:wrap;gap:0 1.5rem}.links a{padding:.8rem 0}
        {{Look(t, accent)}}
        """;

    private static string Look(Theme t, string accent) => t.Key switch
    {
        "slate" => $$""".price{color:{{accent}};font-size:1.15rem}h2{font-size:clamp(2rem,8vw,2.8rem);font-weight:800;letter-spacing:-.035em}h2:lang(ka){font-size:clamp(1.6rem,6vw,2.2rem)}.items li{border-top:1px solid {{t.Line}};padding:.8rem 0}.name{font-size:1.1rem}""",
        "garden" => $$"""section{background:{{t.Surface}};border-radius:18px;padding:1.4rem 1.2rem 1rem;margin:1rem -.4rem 0}h2{color:{{accent}}}h1{font-weight:700}@media(min-width:48rem){section{padding:1.8rem 2rem 1.3rem} }""",
        _ => $$"""body{font-family:Georgia,"Noto Serif Georgian","Noto Serif","Times New Roman",serif}header{text-align:center}h1,h2{font-weight:700;letter-spacing:-.01em}h2{text-align:center;color:{{accent}};margin-bottom:.8rem}.row:has(.price)::before{border-bottom:2px dotted {{t.Muted}};opacity:.6}.price,.name{font-weight:400}.name{font-size:1.1rem}""",
    };
}
