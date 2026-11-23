/// <summary>
/// One note written in the curator's hand (GDD: "notes he wrote in the margins of books").
/// A note can be written backwards (read it in the mirror) and can have invisible ink (UV Lantern).
/// </summary>
public class Note
{
    public string id = "";
    public string title = "A note";
    public string body = "";

    /// <summary>Extra text that only shows while the armed UV Lantern is selected.</summary>
    public string hiddenInk = "";

    /// <summary>True = shown as mirror writing until the player looks at it in the Stacks mirror.</summary>
    public bool backwards;

    public bool HasInk => !string.IsNullOrEmpty(hiddenInk);

    public string DisplayBody(bool uvOn)
    {
        string text = backwards ? Mirror(body) : body;
        if (uvOn && HasInk) text += "\n\n[ UV ink ]\n" + hiddenInk;
        return text;
    }

    /// <summary>Reverses every line, like text seen in a mirror.</summary>
    public static string Mirror(string text)
    {
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            char[] chars = lines[i].ToCharArray();
            System.Array.Reverse(chars);
            lines[i] = new string(chars);
        }
        return string.Join("\n", lines);
    }
}

/// <summary>True while the armed UV Lantern is the selected item. Set by WeaponUser.</summary>
public static class UVReveal
{
    public static bool Active;
}
