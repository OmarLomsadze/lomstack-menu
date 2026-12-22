namespace Menu.Worker.Pipeline;

public static class LanguageGuess
{
    public static string Of(string text)
    {
        int georgian = 0, cyrillic = 0, latin = 0;
        foreach (var c in text)
        {
            if (c is >= '\u10A0' and <= '\u10FF' or >= '\u1C90' and <= '\u1CBF')
            {
                georgian++;
            }
            else if (c is >= '\u0400' and <= '\u04FF')
            {
                cyrillic++;
            }
            else if (c is >= 'A' and <= 'Z' or >= 'a' and <= 'z')
            {
                latin++;
            }
        }

        if (georgian >= cyrillic && georgian >= latin && georgian > 0)
        {
            return "ka";
        }

        return cyrillic > latin ? "ru" : "en";
    }
}
