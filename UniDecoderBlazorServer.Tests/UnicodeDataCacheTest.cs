namespace UniDecoderBlazorServer.Tests;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using UniDecoderBlazorServer.Services;

using UnicodeData;

[TestClass]
public class UnicodeDataCacheTest
{
    private string folder = null!;

    [TestInitialize]
    public void CreateFolder()
    {
        folder = Path.Combine(Path.GetTempPath(), "UnicodeDataCacheTest", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void Load_ReadsFilesInDownloaderFormat()
    {
        // The exact format UnicodeDownloader writes (characters.json without indentation, optional fields left out).
        WriteFile(UnicodeDataFiles.BlocksFileName, """
            {
              "unicodeVersion": "Unicode 18.0.0",
              "blocks": [
                { "id": 0, "first": 0, "last": 127, "name": "Basic Latin" },
                { "id": 1, "first": 128, "last": 255, "name": "Latin-1 Supplement" }
              ]
            }
            """);
        WriteFile(UnicodeDataFiles.CategoriesFileName, """
            { "unicodeVersion": "Unicode 18.0.0", "categories": [ { "code": "Lu", "name": "Uppercase Letter" }, { "code": "Po", "name": "Other Punctuation" } ] }
            """);
        WriteFile(UnicodeDataFiles.ScriptsFileName, """
            { "unicodeVersion": "Unicode 18.0.0", "scripts": [ { "code": "Latn", "name": "Latin" }, { "code": "Zyyy", "name": "Common" }, { "code": "Arab", "name": "Arabic" } ] }
            """);
        WriteFile(UnicodeDataFiles.CharactersFileName, """
            {"unicodeVersion":"Unicode 18.0.0","characters":[{"codePoint":65,"name":"LATIN CAPITAL LETTER A","alternateNames":[],"block":0,"category":"Lu","script":"Latn"},{"codePoint":197,"name":"LATIN CAPITAL LETTER A WITH RING ABOVE","alternateNames":["LATIN CAPITAL LETTER A RING"],"block":1,"category":"Lu","script":"Latn"},{"codePoint":183,"name":"MIDDLE DOT","alternateNames":[],"block":1,"category":"Po","script":"Zyyy","scriptExtensions":["Arab","Latn"]}]}
            """);

        UnicodeDataCache.Load(folder);

        Assert.IsTrue(UnicodeDataCache.IsLoaded);
        Assert.AreEqual("Unicode 18.0.0", UnicodeDataCache.UnicodeVersion);
        Assert.HasCount(2, UnicodeDataCache.Blocks);
        Assert.AreEqual(new UnicodeBlock(1, 128, 255, "Latin-1 Supplement"), UnicodeDataCache.Blocks[1]);
        Assert.AreEqual("Uppercase Letter", UnicodeDataCache.Categories["Lu"].Name);
        Assert.AreEqual("Common", UnicodeDataCache.Scripts["Zyyy"].Name);

        var a = UnicodeDataCache.Characters[65];
        Assert.AreEqual("LATIN CAPITAL LETTER A", a.Name);
        Assert.IsEmpty(a.AlternateNames);
        Assert.AreEqual("Basic Latin", UnicodeDataCache.GetBlock(a)?.Name);
        Assert.AreEqual("Lu", a.CategoryCode);
        Assert.AreEqual("Latn", a.ScriptCode);
        Assert.IsNull(a.ScriptExtensionCodes);
        CollectionAssert.AreEqual(new[] { "Latin" }, UnicodeDataCache.GetScriptExtensions(a).Select(s => s.Name).ToList());

        CollectionAssert.AreEqual(new[] { "LATIN CAPITAL LETTER A RING" }, UnicodeDataCache.Characters[197].AlternateNames.ToList());

        var middleDot = UnicodeDataCache.Characters[183];
        Assert.AreEqual("Zyyy", middleDot.ScriptCode);
        CollectionAssert.AreEqual(new[] { "Arabic", "Latin" }, UnicodeDataCache.GetScriptExtensions(middleDot).Select(s => s.Name).ToList());
    }

    [TestMethod]
    public async Task Load_ReadsWhatUnicodeDataFilesWrites()
    {
        var character = new UnicodeCharacter(0x0A, string.Empty, ["LINE FEED (LF)", "LF"], BlockId: 0, "Cc", "Zyyy", ["Latn"]);
        var data = new UnicodeDataSet(
            "Unicode 99.0.0",
            [new UnicodeBlock(0, 0, 127, "Basic Latin")],
            [new UnicodeCategory("Cc", "Control")],
            [new UnicodeScript("Zyyy", "Common"), new UnicodeScript("Latn", "Latin")],
            [character]);
        await UnicodeDataFiles.WriteAsync(data, folder);

        UnicodeDataCache.Load(folder);

        Assert.AreEqual("Unicode 99.0.0", UnicodeDataCache.UnicodeVersion);
        var read = UnicodeDataCache.Characters[0x0A];
        Assert.AreEqual(character.Name, read.Name);
        CollectionAssert.AreEqual(character.AlternateNames.ToList(), read.AlternateNames.ToList());
        Assert.AreEqual(character.BlockId, read.BlockId);
        Assert.AreEqual(character.CategoryCode, read.CategoryCode);
        Assert.AreEqual(character.ScriptCode, read.ScriptCode);
        CollectionAssert.AreEqual(character.ScriptExtensionCodes!.ToList(), read.ScriptExtensionCodes!.ToList());
    }

    [TestMethod]
    public async Task Load_FilesOfDifferentVersions_Throws()
    {
        var data = new UnicodeDataSet("Unicode 99.0.0", [], [], [], []);
        await UnicodeDataFiles.WriteAsync(data, folder);
        WriteFile(UnicodeDataFiles.ScriptsFileName, """{ "unicodeVersion": "Unicode 98.0.0", "scripts": [] }""");

        Assert.ThrowsExactly<InvalidDataException>(() => UnicodeDataCache.Load(folder));
    }

    [TestMethod]
    public void Load_DataFolderOfApp_ContainsLatinCapitalA()
    {
        TestData.LoadAppData();

        var a = UnicodeDataCache.Characters['A'];
        Assert.AreEqual("LATIN CAPITAL LETTER A", a.Name);
        Assert.AreEqual("Basic Latin", UnicodeDataCache.GetBlock(a)?.Name);
        Assert.AreEqual("Uppercase Letter", UnicodeDataCache.Categories[a.CategoryCode].Name);
        Assert.AreEqual("Latin", UnicodeDataCache.Scripts[a.ScriptCode].Name);
    }

    private void WriteFile(string fileName, string json) => File.WriteAllText(Path.Combine(folder, fileName), json);
}
