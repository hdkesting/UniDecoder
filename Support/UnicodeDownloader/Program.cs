// <copyright file="Program.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

using UnicodeData;

using UnicodeDownloader;

// Downloads the Unicode Character Database (flat XML version, plus the property value aliases for the category and script names)
// and writes derived data files.
// Usage: UnicodeDownloader [output-folder]   (default: "output" in the current folder)
var ucdUrl = new Uri("https://www.unicode.org/Public/UCD/latest/ucdxml/ucd.all.flat.zip");
var aliasesUrl = new Uri("https://www.unicode.org/Public/UCD/latest/ucd/PropertyValueAliases.txt");
var outputFolder = Path.GetFullPath(args.Length > 0 ? args[0] : "output");
Directory.CreateDirectory(outputFolder);

var zipPath = Path.Combine(outputFolder, "ucd.all.flat.zip");
await DownloadAsync(ucdUrl, zipPath);

var aliasesPath = Path.Combine(outputFolder, "PropertyValueAliases.txt");
await DownloadAsync(aliasesUrl, aliasesPath);

Console.WriteLine("Reading UCD ...");
var ucd = UcdReader.Read(zipPath);
var aliases = PropertyValueAliasReader.Read(aliasesPath);
Console.WriteLine($"{ucd.UnicodeVersion}: {ucd.Blocks.Count} blocks, {aliases.Categories.Count} categories, "
    + $"{aliases.Scripts.Count} scripts, {ucd.Characters.Count} characters.");

// Every category and script a character refers to must be in the lists.
EnsureKnown("general categories", ucd.Characters.Select(c => c.CategoryCode), aliases.Categories.Select(c => c.Code));
EnsureKnown(
    "scripts",
    ucd.Characters.SelectMany(c => (c.ScriptExtensionCodes ?? []).Append(c.ScriptCode)),
    aliases.Scripts.Select(s => s.Code));

var data = new UnicodeDataSet(ucd.UnicodeVersion, ucd.Blocks, aliases.Categories, aliases.Scripts, ucd.Characters);
await UnicodeDataFiles.WriteAsync(data, outputFolder);
Console.WriteLine($"Written {UnicodeDataFiles.BlocksFileName}, {UnicodeDataFiles.CategoriesFileName}, "
    + $"{UnicodeDataFiles.ScriptsFileName} and {UnicodeDataFiles.CharactersFileName} to {outputFolder}");

static async Task DownloadAsync(Uri source, string targetPath)
{
    Console.WriteLine($"Checking {source} ...");
    var downloaded = await UcdDownloader.DownloadAsync(source, targetPath);
    Console.WriteLine(downloaded ? "  downloaded." : "  local copy is up to date.");
}

static void EnsureKnown(string kind, IEnumerable<string> used, IEnumerable<string> known)
{
    var knownSet = known.ToHashSet(StringComparer.Ordinal);
    var unknown = used.Where(c => !knownSet.Contains(c)).Distinct().ToList();
    if (unknown.Count > 0)
    {
        throw new InvalidDataException($"Unknown {kind}: {string.Join(", ", unknown)}.");
    }
}
