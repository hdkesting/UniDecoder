// <copyright file="UnicodeDataFiles.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeData;

using System.Text.Encodings.Web;
using System.Text.Json;

/// <summary>
/// Reads and writes the generated JSON files: blocks.json, categories.json, scripts.json and characters.json.
/// </summary>
/// <remarks>
/// Each file holds an object with the Unicode version and one list, e.g. <c>{ "unicodeVersion": "...", "blocks": [ ... ] }</c>.
/// Code points are integers. A character refers to its block by the block's <c>id</c>, to its category by the
/// category's <c>code</c> and to its script and script extensions by the script's <c>code</c>.
/// </remarks>
public static class UnicodeDataFiles
{
    /// <summary>The file name of the list of blocks.</summary>
    public const string BlocksFileName = "blocks.json";

    /// <summary>The file name of the list of general categories.</summary>
    public const string CategoriesFileName = "categories.json";

    /// <summary>The file name of the list of scripts.</summary>
    public const string ScriptsFileName = "scripts.json";

    /// <summary>The file name of the list of characters.</summary>
    public const string CharactersFileName = "characters.json";

    private static readonly JsonSerializerOptions IndentedOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // characters.json is large, so it is written without indentation
    private static readonly JsonSerializerOptions CompactOptions = new(IndentedOptions) { WriteIndented = false };

    /// <summary>
    /// Writes the four files to <paramref name="folder"/>, overwriting existing files.
    /// </summary>
    /// <param name="data">The data to write.</param>
    /// <param name="folder">The folder to write to.</param>
    /// <returns>A task that completes when the files are written.</returns>
    public static async Task WriteAsync(UnicodeDataSet data, string folder)
    {
        await WriteFileAsync(folder, BlocksFileName, new BlockList(data.UnicodeVersion, data.Blocks), IndentedOptions);
        await WriteFileAsync(folder, CategoriesFileName, new CategoryList(data.UnicodeVersion, data.Categories), IndentedOptions);
        await WriteFileAsync(folder, ScriptsFileName, new ScriptList(data.UnicodeVersion, data.Scripts), IndentedOptions);
        await WriteFileAsync(folder, CharactersFileName, new CharacterList(data.UnicodeVersion, data.Characters), CompactOptions);
    }

    /// <summary>
    /// Reads the four files from <paramref name="folder"/>.
    /// </summary>
    /// <param name="folder">The folder containing the files.</param>
    /// <returns>The data read.</returns>
    /// <exception cref="InvalidDataException">A file is empty or its contents don't match the others.</exception>
    public static UnicodeDataSet Read(string folder)
    {
        var blocks = ReadFile<BlockList>(folder, BlocksFileName);
        var categories = ReadFile<CategoryList>(folder, CategoriesFileName);
        var scripts = ReadFile<ScriptList>(folder, ScriptsFileName);
        var characters = ReadFile<CharacterList>(folder, CharactersFileName);

        var versions = new[] { blocks.UnicodeVersion, categories.UnicodeVersion, scripts.UnicodeVersion, characters.UnicodeVersion };
        if (versions.Distinct().Count() != 1)
        {
            throw new InvalidDataException($"The files in {folder} are from different Unicode versions: {string.Join(", ", versions)}.");
        }

        return new UnicodeDataSet(characters.UnicodeVersion, blocks.Blocks, categories.Categories, scripts.Scripts, characters.Characters);
    }

    private static async Task WriteFileAsync<T>(string folder, string fileName, T content, JsonSerializerOptions options)
    {
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await JsonSerializer.SerializeAsync(stream, content, options);
    }

    private static T ReadFile<T>(string folder, string fileName)
    {
        var path = Path.Combine(folder, fileName);
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<T>(stream, IndentedOptions)
            ?? throw new InvalidDataException($"{path} is empty.");
    }

    private sealed record BlockList(string UnicodeVersion, IReadOnlyList<UnicodeBlock> Blocks);

    private sealed record CategoryList(string UnicodeVersion, IReadOnlyList<UnicodeCategory> Categories);

    private sealed record ScriptList(string UnicodeVersion, IReadOnlyList<UnicodeScript> Scripts);

    private sealed record CharacterList(string UnicodeVersion, IReadOnlyList<UnicodeCharacter> Characters);
}
