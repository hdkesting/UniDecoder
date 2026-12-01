namespace UniDecoderBlazorServer.Tests;

using System;
using System.Linq;

using UniDecoderBlazorServer.Services;

/// <summary>
/// Tests of <see cref="UnidecoderService"/> on the app's generated Unicode data. The expected values are what
/// the service returned when it used the UnicodeInformation package, unless noted otherwise.
/// </summary>
[TestClass]
public class UnidecoderServiceTest
{
    private readonly UnidecoderService service = new();

    [TestInitialize]
    public void LoadData() => TestData.LoadAppData();

    [TestMethod]
    [DataRow(0x0061, "0061", "Latin Small Letter A", "Basic Latin", "Lowercase Letter")]
    [DataRow(0x000A, "240A", "", "Basic Latin", "Control")] // shown as a Control Picture
    [DataRow(0x0020, "2420", "Space", "Basic Latin", "Space Separator")]
    [DataRow(0x0301, "25CC 0301", "Combining Acute Accent", "Combining Diacritical Marks", "Nonspacing Mark")] // on a dotted circle
    [DataRow(0xE0041, "0041", "Tag Latin Capital Letter A", "Tags", "Format")] // shown as its ASCII equivalent
    [DataRow(0x1F600, "1F600", "Grinning Face", "Emoticons", "Other Symbol")]
    [DataRow(0xE000, "E000", "Private Use-e000", "Private Use Area", "Private Use")]
    [DataRow(0x100000, "100000", "Plane 16 Private Use-100000", "Supplementary Private Use Area-B", "Private Use")]
    [DataRow(0xD800, "FFFD", "Non Private Use High Surrogate-d800", "High Surrogates", "Surrogate")] // a lone surrogate
    [DataRow(0xDC00, "FFFD", "Low Surrogate-dc00", "Low Surrogates", "Surrogate")]
    [DataRow(0x0378, "0378", "", "Greek and Coptic", "Unassigned")] // was "Other Not Assigned"
    [DataRow(0x50000, "50000", "", "No_Block", "Unassigned")]
    public void ListCharacters_ReturnsDetails(int codepoint, string displayCodepoints, string name, string block, string category)
    {
        // Passed as numbers: MSTest can't pass a string with a lone surrogate, and invisible characters are unreadable.
        var input = codepoint <= 0xFFFF ? ((char)codepoint).ToString() : char.ConvertFromUtf32(codepoint);

        var info = service.ListCharacters(input).Single();

        Assert.AreEqual(displayCodepoints, string.Join(" ", info.Character.EnumerateRunes().Select(r => r.Value.ToString("X4"))));
        Assert.AreEqual(name, info.Name);
        Assert.AreEqual(block, info.Block);
        Assert.AreEqual(category, info.CategoryName);
    }

    [TestMethod]
    [DataRow(0x0061, "Latin")]
    [DataRow(0x0391, "Greek")]
    [DataRow(0x0020, "Common")]
    [DataRow(0x0301, "Inherited")] // combining marks take the script of their base character
    [DataRow(0xE000, "Unknown")] // private use: not in the data
    [DataRow(0xD800, "Unknown")] // surrogate: not in the data
    [DataRow(0x0378, "Unknown")] // unassigned
    public void ListCharacters_ReturnsScript(int codepoint, string script)
    {
        var input = codepoint <= 0xFFFF ? ((char)codepoint).ToString() : char.ConvertFromUtf32(codepoint);

        var info = service.ListCharacters(input).Single();

        Assert.AreEqual(script, info.Script);
    }

    [TestMethod]
    public void ListElements_CombinesCodepointsOfOneElement()
    {
        var elements = service.ListElements("e\u0301\U0001F468\u200D\U0001F469");

        Assert.HasCount(2, elements);
        CollectionAssert.AreEqual(new[] { 0x65, 0x301 }, elements[0].Codepoints.Select(c => c.Codepoint).ToList());
        CollectionAssert.AreEqual(new[] { 0x1F468, 0x200D, 0x1F469 }, elements[1].Codepoints.Select(c => c.Codepoint).ToList());
    }

    [TestMethod]
    public void GetAllCategories_LeavesOutCategoriesWithoutCharacters()
    {
        var names = service.GetAllCategories().Values.ToList();

        Assert.HasCount(27, names);
        CollectionAssert.Contains(names, "Nonspacing Mark");
        CollectionAssert.Contains(names, "Control");
        CollectionAssert.DoesNotContain(names, "Surrogate");
        CollectionAssert.DoesNotContain(names, "Private Use");
        CollectionAssert.DoesNotContain(names, "Unassigned");
    }

    [TestMethod]
    [DataRow("Nonspacing Mark", "Nonspacing Mark")]
    [DataRow("nonspacingmark", "Nonspacing Mark")]
    [DataRow("Mn", "Nonspacing Mark")]
    [DataRow("Non Spacing Mark", "Nonspacing Mark")] // names of earlier versions of the app
    [DataRow("Spacing Combining Mark", "Spacing Mark")]
    [DataRow("Decimal Digit Number", "Decimal Number")]
    [DataRow("Initial Quote Punctuation", "Initial Punctuation")]
    [DataRow("Final Quote Punctuation", "Final Punctuation")]
    [DataRow("Other Not Assigned", "Unassigned")]
    public void GetCategoryName_AcceptsNamesCodesAndOldNames(string input, string expected)
    {
        Assert.AreEqual(expected, service.GetCategoryName(input));
    }

    [TestMethod]
    public void GetCategoryName_UnknownCategory_ReturnsNull()
    {
        Assert.IsNull(service.GetCategoryName("No Such Category"));
    }

    [TestMethod]
    public void GetCharactersOfCategory_OldName_ReturnsCharacters()
    {
        var chars = service.GetCharactersOfCategory("Non Spacing Mark");

        Assert.IsGreaterThan(1900, chars.Count);
        Assert.IsTrue(chars.All(c => c.CategoryCode == "Mn"));
    }

    [TestMethod]
    public void GetAllScripts_LeavesOutScriptsWithoutCharacters()
    {
        var names = service.GetAllScripts().Values.ToList();

        CollectionAssert.Contains(names, "Latin");
        CollectionAssert.Contains(names, "Common");
        CollectionAssert.Contains(names, "Inherited");
        CollectionAssert.Contains(names, "Canadian Aboriginal");
        CollectionAssert.DoesNotContain(names, "Unknown");
        CollectionAssert.DoesNotContain(names, "Katakana Or Hiragana"); // an alias only: characters are either Katakana or Hiragana
        CollectionAssert.AreEqual(names.Order(StringComparer.Ordinal).ToList(), names);
    }

    [TestMethod]
    [DataRow("Greek", "Greek")]
    [DataRow("greek", "Greek")]
    [DataRow("Grek", "Greek")]
    [DataRow("canadianaboriginal", "Canadian Aboriginal")]
    [DataRow("Canadian_Aboriginal", "Canadian Aboriginal")] // the name as it appears in the UCD files
    public void GetScriptName_AcceptsNamesAndCodes(string input, string expected)
    {
        Assert.AreEqual(expected, service.GetScriptName(input));
    }

    [TestMethod]
    public void GetScriptName_UnknownScript_ReturnsNull()
    {
        Assert.IsNull(service.GetScriptName("No Such Script"));
    }

    [TestMethod]
    public void GetCharactersOfScript_ReturnsNamedCharactersOfScript()
    {
        var chars = service.GetCharactersOfScript("greek");

        Assert.HasCount(520, chars);
        Assert.IsTrue(chars.All(c => c.Script == "Greek"));
        Assert.IsEmpty(service.GetCharactersOfScript("No Such Script"));
    }

    [TestMethod]
    public void GetCharactersOfBlock_ReturnsNamedCharactersOfBlock()
    {
        var chars = service.GetCharactersOfBlock("basic latin");

        Assert.HasCount(95, chars); // 0x20 .. 0x7E; the controls have no name
        Assert.AreEqual(0x20, chars[0].Codepoint);
        Assert.AreEqual(0x7E, chars[^1].Codepoint);
        Assert.IsEmpty(service.GetCharactersOfBlock("No Such Block"));
    }

    [TestMethod]
    public void FindByName_MatchesWordStartsAndExcludesNegatedWords()
    {
        var chars = service.FindByName("greek alpha -small", capped: false);

        Assert.IsTrue(chars.Count > 0);
        Assert.IsTrue(chars.All(c => c.Name.Contains("Greek") && c.Name.Contains("Alpha") && !c.Name.Contains("Small")));
        Assert.HasCount(service.MaxResults, service.FindByName("latin"));
    }

    [TestMethod]
    [DataRow("line feed", 0x0A)] // a control character: no name, only alternate names
    [DataRow("latin capital a ring -above", 0xC5)] // its Unicode 1 name; the name says "WITH RING ABOVE"
    [DataRow("byte order mark", 0xFEFF)] // an alias of ZERO WIDTH NO-BREAK SPACE
    public void FindByName_MatchesAlternateNames(string searchText, int expectedCodepoint)
    {
        var chars = service.FindByName(searchText, capped: false);

        CollectionAssert.Contains(chars.Select(c => c.Codepoint).ToList(), expectedCodepoint);
    }

    [TestMethod]
    public void FindAroundValue_IncludesPrivateUseButNotUnassigned()
    {
        CollectionAssert.AreEqual(Enumerable.Range(57, 16).ToList(), service.FindAroundValue(0x41).Select(c => c.Codepoint).ToList());
        CollectionAssert.AreEqual(Enumerable.Range(0x10FFF7, 7).ToList(), service.FindAroundValue(0x10FFFF).Select(c => c.Codepoint).ToList());
    }

    [TestMethod]
    public void GetUnicodeVersionAndCount_ComeFromData()
    {
        Assert.AreEqual(UnicodeDataCache.UnicodeVersion, "Unicode " + service.GetUnicodeVersion());
        Assert.AreEqual(UnicodeDataCache.Characters.Count, service.GetTotalCharacterCount());
    }
}
