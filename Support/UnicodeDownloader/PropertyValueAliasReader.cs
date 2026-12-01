// <copyright file="PropertyValueAliasReader.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeDownloader;

using UnicodeData;

/// <summary>
/// Reads the general category and script names from PropertyValueAliases.txt,
/// as the UCD XML only contains their codes.
/// </summary>
public static class PropertyValueAliasReader
{
    /// <summary>
    /// Reads the general categories and scripts from PropertyValueAliases.txt.
    /// </summary>
    /// <param name="path">The path of PropertyValueAliases.txt.</param>
    /// <returns>The categories and scripts, in file order.</returns>
    public static PropertyValueAliases Read(string path)
    {
        // Lines look like "sc ; Ital ; Old_Italic" or "gc ; Nd ; Decimal_Number ; digit" (extra aliases are ignored).
        // Category groups such as "gc ; L ; Letter # Ll | Lm | Lo | Lt | Lu" have a comment listing their members;
        // those are skipped, as a character always has exactly one of the member categories.
        var categories = new List<UnicodeCategory>();
        var scripts = new List<UnicodeScript>();
        foreach (var line in File.ReadLines(path))
        {
            var commentStart = line.IndexOf('#', StringComparison.Ordinal);
            var fields = (commentStart >= 0 ? line[..commentStart] : line).Split(';', StringSplitOptions.TrimEntries);
            if (fields.Length < 3)
            {
                continue;
            }

            var name = fields[2].Replace('_', ' ');
            switch (fields[0])
            {
                case "gc" when commentStart < 0:
                    categories.Add(new UnicodeCategory(fields[1], name));
                    break;

                case "sc":
                    scripts.Add(new UnicodeScript(fields[1], name));
                    break;
            }
        }

        if (categories.Count == 0 || scripts.Count == 0)
        {
            throw new InvalidDataException($"No categories or scripts found in {path}.");
        }

        return new PropertyValueAliases(categories, scripts);
    }
}
