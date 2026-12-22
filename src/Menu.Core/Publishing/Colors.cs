using System.Globalization;

namespace Menu.Core.Publishing;

public sealed record Theme(string Key, string Label, string Background, string Surface, string Text, string Muted, string Line, string DefaultAccent);

public static class Themes
{
    public static readonly Theme Paper = new("paper", "Paper", "#faf7f0", "#ffffff", "#1d1b16", "#5c574c", "#e6dfd0", "#9a3412");
    public static readonly Theme Slate = new("slate", "Slate", "#14171c", "#1c2027", "#f2f0ea", "#b5b9c2", "#2c313a", "#f0b45a");
    public static readonly Theme Garden = new("garden", "Garden", "#f1f5ee", "#ffffff", "#17241b", "#4f5f53", "#d5e0d3", "#2f6b3f");

    public static readonly IReadOnlyList<Theme> All = [Paper, Slate, Garden];

    public static Theme Get(string? key) => All.FirstOrDefault(t => t.Key == key) ?? Paper;
}

public static class Colors
{
    public static bool TryParse(string? hex, out (double R, double G, double B) rgb)
    {
        rgb = default;
        if (hex is null || hex.Length != 7 || hex[0] != '#')
        {
            return false;
        }

        if (!int.TryParse(hex[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        rgb = (((value >> 16) & 0xFF) / 255.0, ((value >> 8) & 0xFF) / 255.0, (value & 0xFF) / 255.0);
        return true;
    }

    public static double Luminance((double R, double G, double B) c)
    {
        static double Channel(double v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    public static double Contrast(string a, string b)
    {
        if (!TryParse(a, out var ca) || !TryParse(b, out var cb))
        {
            return 1;
        }

        var la = Luminance(ca);
        var lb = Luminance(cb);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    public static string CorrectForContrast(string? accent, string background, double target = 4.5)
    {
        if (!TryParse(accent, out var color) || !TryParse(background, out var bg))
        {
            return "#000000";
        }

        var darken = Luminance(bg) > 0.4;
        var current = color;
        for (var step = 0; step < 60; step++)
        {
            var hex = ToHex(current);
            if (Contrast(hex, background) >= target)
            {
                return hex;
            }

            current = darken
                ? (current.R * 0.94, current.G * 0.94, current.B * 0.94)
                : (current.R + (1 - current.R) * 0.08, current.G + (1 - current.G) * 0.08, current.B + (1 - current.B) * 0.08);
        }

        return darken ? "#000000" : "#ffffff";
    }

    public static string ToHex((double R, double G, double B) c) =>
        $"#{(int)Math.Round(Math.Clamp(c.R, 0, 1) * 255):x2}{(int)Math.Round(Math.Clamp(c.G, 0, 1) * 255):x2}{(int)Math.Round(Math.Clamp(c.B, 0, 1) * 255):x2}";
}
