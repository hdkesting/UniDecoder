// <copyright file="Program.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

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

await UcdJsonWriter.WriteBlocksAsync(ucd, Path.Combine(outputFolder, "blocks.json"));
await UcdJsonWriter.WriteCategoriesAsync(ucd, aliases, Path.Combine(outputFolder, "categories.json"));
await UcdJsonWriter.WriteScriptsAsync(ucd, aliases, Path.Combine(outputFolder, "scripts.json"));
await UcdJsonWriter.WriteCharactersAsync(ucd, aliases, Path.Combine(outputFolder, "characters.json"));
Console.WriteLine($"Written blocks.json, categories.json, scripts.json and characters.json to {outputFolder}");

static async Task DownloadAsync(Uri source, string targetPath)
{
    Console.WriteLine($"Checking {source} ...");
    var downloaded = await UcdDownloader.DownloadAsync(source, targetPath);
    Console.WriteLine(downloaded ? "  downloaded." : "  local copy is up to date.");
}
