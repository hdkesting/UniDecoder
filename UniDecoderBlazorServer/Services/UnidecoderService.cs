using System.Collections.Frozen;

using UniDecoderBlazorServer.Models;
using UniDecoderBlazorServer.Support;

using UnicodeData;

namespace UniDecoderBlazorServer.Services;

/// <summary>
/// Finds Unicode characters, using the data in <see cref="UnicodeDataCache"/>.
/// </summary>
public class UnidecoderService
{
    private const int MaxResultCount = 80;
    private const int LowestPossibleCodepoint = 0x0000;
    private const int HighestPossibleCodepoint = 0x10FFFF;

    // categories that have no (named) characters in the data
    private const string SurrogateCategory = "Cs";
    private const string PrivateUseCategory = "Co";
    private const string UnassignedCategory = "Cn";
    private const string UnknownScript = "Zzzz";

    // block name for code points outside any block
    private const string NoBlock = "No_Block";

    private static readonly char[] wordSeparator = [' '];

    /// <summary>
    /// Category names used by earlier versions of this app (from .NET's UnicodeCategory) that differ from the
    /// Unicode names, so that old links and stored preferences still work. Keys are without spaces.
    /// </summary>
    private static readonly FrozenDictionary<string, string> LegacyCategoryCodes = new Dictionary<string, string>
    {
        ["NonSpacingMark"] = "Mn",
        ["SpacingCombiningMark"] = "Mc",
        ["DecimalDigitNumber"] = "Nd",
        ["InitialQuotePunctuation"] = "Pi",
        ["FinalQuotePunctuation"] = "Pf",
        ["OtherNotAssigned"] = UnassignedCategory,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public int MaxResults => MaxResultCount;

    /// <summary>
    /// Lists the characters in the supplied <paramref name="input"/>.
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>A list of <see cref="CodepointInfo"/>.</returns>
    public List<CodepointInfo> ListCharacters(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return [];
        }

        return [.. input.EnumerateCodePoints().Select(GetInfo)];
    }

    public List<StringElement> ListElements(string input)
    {
        System.Globalization.TextElementEnumerator charEnum = System.Globalization.StringInfo.GetTextElementEnumerator(input);
        var res = new List<StringElement>();
        while (charEnum.MoveNext())
        {
            var se = new StringElement(charEnum.GetTextElement());
            se.Codepoints.AddRange(se.Element.EnumerateCodePoints().Select(GetInfo));
            res.Add(se);
        }

        return res;
    }

    /// <summary>
    /// Gets all categories that contain characters (so not surrogates, private use or unassigned).
    /// </summary>
    /// <returns>A dictionary combining an index and the name.</returns>
    public Dictionary<int, string> GetAllCategories()
    {
        return UnicodeDataCache.Categories.Values
            .Where(c => c.Code is not (SurrogateCategory or PrivateUseCategory or UnassignedCategory))
            .Select(c => c.Name)
            .Order(StringComparer.Ordinal)
            .Select((name, i) => (name, i))
            .ToDictionary(c => c.i, c => c.name);
    }

    /// <summary>
    /// Gets the Unicode name of a category, also accepting the category code and names used by earlier
    /// versions of this app. Case and spaces are ignored.
    /// </summary>
    /// <param name="categoryName">The name (or code) of the category.</param>
    /// <returns>The category name, or <see langword="null"/> when the category is unknown.</returns>
    public string? GetCategoryName(string categoryName) => FindCategory(categoryName)?.Name;

    /// <summary>
    /// Gets all scripts that contain characters (so not "Unknown"), ordered by name.
    /// </summary>
    /// <returns>A dictionary combining an index and the name.</returns>
    public Dictionary<int, string> GetAllScripts()
    {
        var usedCodes = UnicodeDataCache.CharacterList.Select(c => c.ScriptCode).ToHashSet();

        return UnicodeDataCache.Scripts.Values
            .Where(s => usedCodes.Contains(s.Code))
            .Select(s => s.Name)
            .Order(StringComparer.Ordinal)
            .Select((name, i) => (name, i))
            .ToDictionary(s => s.i, s => s.name);
    }

    /// <summary>
    /// Gets the name of a script, also accepting the script code. Case, spaces and underscores are ignored.
    /// </summary>
    /// <param name="scriptName">The name (or code) of the script.</param>
    /// <returns>The script name, or <see langword="null"/> when the script is unknown.</returns>
    public string? GetScriptName(string scriptName) => FindScript(scriptName)?.Name;

    /// <summary>
    /// Gets all blocks.
    /// </summary>
    /// <returns>A dictionary combining the block id and the name.</returns>
    public Dictionary<int, string> GetAllBlocks()
    {
        return UnicodeDataCache.Blocks.ToDictionary(b => b.Id, b => b.Name);
    }

    /// <summary>
    /// Gets the count of all known characters.
    /// </summary>
    /// <returns>The count.</returns>
    public int GetTotalCharacterCount() => UnicodeDataCache.Characters.Count;

    /// <summary>
    /// Gets the count of all known characters.
    /// </summary>
    /// <returns>The count.</returns>
    public Task<int> GetTotalCharacterCountAsync() => Task.FromResult(GetTotalCharacterCount());

    /// <summary>
    /// Gets the supported unicode version.
    /// </summary>
    /// <returns>The version.</returns>
    public Version GetUnicodeVersion()
    {
        // the data says e.g. "Unicode 18.0.0"
        var text = UnicodeDataCache.UnicodeVersion;
        return Version.Parse(text[(text.LastIndexOf(' ') + 1)..]);
    }

    /// <summary>
    /// Finds the characters by their name or one of their alternate names (such as "LINE FEED" or "BYTE ORDER MARK"),
    /// returning the first <see cref="MaxResults"/> matches. Each name is matched on its own.
    /// </summary>
    /// <param name="searchText">The search text.</param>
    /// <returns>A list of <see cref="CodepointInfo"/>.</returns>
    public List<CodepointInfo> FindByName(string searchText, bool capped = true)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return [];
        }

        searchText = searchText.Trim();

        var list = UnicodeDataCache.CharacterList
            .Where(x => NameMatches(searchText, x.Name) || x.AlternateNames.Any(n => NameMatches(searchText, n)))
            .Select(GetInfo);

        if (capped)
        {
            list = list.Take(MaxResultCount);
        }

        return [.. list];
    }

    /// <summary>
    /// Finds characters the around the supplied codepoint value.
    /// </summary>
    /// <param name="codepoint">The codepoint.</param>
    /// <returns>A list of <see cref="CodepointInfo"/>.</returns>
    public List<CodepointInfo> FindAroundValue(int codepoint)
    {
        const int halfRange = 8;

        var list = Enumerable.Range(codepoint - halfRange, halfRange * 2)
            .Where(n => n >= LowestPossibleCodepoint && n <= HighestPossibleCodepoint)
            .Select(GetInfo)
            .Where(it => it.CategoryCode != UnassignedCategory)
            .ToList();

        return list;
    }

    /// <summary>
    /// Gets all the characters of a named block.
    /// </summary>
    /// <param name="blockName">Name of the block.</param>
    /// <returns>A list of <see cref="CodepointInfo"/>.</returns>
    public List<CodepointInfo> GetCharactersOfBlock(string blockName)
    {
        var block = UnicodeDataCache.Blocks.FirstOrDefault(b => b.Name.Equals(blockName, StringComparison.OrdinalIgnoreCase));

        if (block is null)
        {
            return [];
        }

        var list = UnicodeDataCache.CharacterList
            .Where(c => c.BlockId == block.Id && !string.IsNullOrEmpty(c.Name))
            .Select(GetInfo)
            .ToList();

        return list;
    }

    /// <summary>
    /// Gets all the characters in the specified category.
    /// </summary>
    /// <param name="categoryName">Name of the category.</param>
    /// <returns>A list of <see cref="CodepointInfo"/>.</returns>
    public List<CodepointInfo> GetCharactersOfCategory(string categoryName)
    {
        var category = FindCategory(categoryName);
        if (category is null)
        {
            return [];
        }

        var list = UnicodeDataCache.CharacterList
            .Where(c => c.CategoryCode == category.Code && !string.IsNullOrEmpty(c.Name))
            .Select(GetInfo)
            .ToList();

        return list;
    }

    /// <summary>
    /// Gets all the characters in the specified script.
    /// </summary>
    /// <param name="scriptName">Name (or code) of the script.</param>
    /// <returns>A list of <see cref="CodepointInfo"/>.</returns>
    public List<CodepointInfo> GetCharactersOfScript(string scriptName)
    {
        var script = FindScript(scriptName);
        if (script is null)
        {
            return [];
        }

        var list = UnicodeDataCache.CharacterList
            .Where(c => c.ScriptCode == script.Code && !string.IsNullOrEmpty(c.Name))
            .Select(GetInfo)
            .ToList();

        return list;
    }

    private static UnicodeScript? FindScript(string scriptName)
    {
        var key = scriptName.Replace(" ", string.Empty).Replace("_", string.Empty);

        return UnicodeDataCache.Scripts.Values.FirstOrDefault(s =>
            s.Code.Equals(key, StringComparison.OrdinalIgnoreCase)
            || s.Name.Replace(" ", string.Empty).Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    private static UnicodeCategory? FindCategory(string categoryName)
    {
        var key = categoryName.Replace(" ", string.Empty); // remove all spaces
        if (LegacyCategoryCodes.TryGetValue(key, out var legacyCode))
        {
            key = legacyCode;
        }

        return UnicodeDataCache.Categories.Values.FirstOrDefault(c =>
            c.Code.Equals(key, StringComparison.OrdinalIgnoreCase)
            || c.Name.Replace(" ", string.Empty).Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    private static CodepointInfo GetInfo(UnicodeCharacter character)
    {
        return new CodepointInfo(
            character.CodePoint,
            character.Name,
            UnicodeDataCache.GetBlock(character)?.Name ?? NoBlock,
            character.CategoryCode,
            UnicodeDataCache.Categories[character.CategoryCode].Name,
            UnicodeDataCache.Scripts[character.ScriptCode].Name);
    }

    private static CodepointInfo GetInfo(int codepoint)
    {
        if (UnicodeDataCache.Characters.TryGetValue(codepoint, out var character))
        {
            return GetInfo(character);
        }

        // Not in the data: surrogates, private use characters (both with a generated name) or unassigned.
        var (label, categoryCode) = codepoint switch
        {
            >= 0xD800 and <= 0xDB7F => ("NON PRIVATE USE HIGH SURROGATE", SurrogateCategory),
            >= 0xDB80 and <= 0xDBFF => ("PRIVATE USE HIGH SURROGATE", SurrogateCategory),
            >= 0xDC00 and <= 0xDFFF => ("LOW SURROGATE", SurrogateCategory),
            >= 0xE000 and <= 0xF8FF => ("PRIVATE USE", PrivateUseCategory),
            >= 0xF0000 and <= 0xFFFFD => ("PLANE 15 PRIVATE USE", PrivateUseCategory),
            >= 0x100000 and <= 0x10FFFD => ("PLANE 16 PRIVATE USE", PrivateUseCategory),
            _ => (null, UnassignedCategory),
        };

        return new CodepointInfo(
            codepoint,
            label is null ? string.Empty : $"{label}-{codepoint:X4}",
            UnicodeDataCache.FindBlock(codepoint)?.Name ?? NoBlock,
            categoryCode,
            UnicodeDataCache.Categories[categoryCode].Name,
            UnicodeDataCache.Scripts[UnknownScript].Name);
    }

    private static bool NameMatches(string match, string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return false;
        }

        var searchwords = match.Split(wordSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var sourcewords = source.Split(wordSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var word in searchwords)
        {
            if (word.StartsWith('-'))
            {
                var notword = word[1..];
                if (sourcewords.Any(w => w.StartsWith(notword, StringComparison.OrdinalIgnoreCase)))
                {
                    return false;
                }
            }
            else if (sourcewords.All(w => !w.StartsWith(word, StringComparison.OrdinalIgnoreCase)))
            {
                return false; // no match for this search word
            }
        }

        return true;
    }
}
