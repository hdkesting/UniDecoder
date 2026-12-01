// <copyright file="UcdJsonWriter.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeDownloader;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Writes the UCD data as JSON files: blocks, categories, scripts and characters.
/// </summary>
/// <remarks>
/// Code points are written as integers.
/// A character refers to its block by the block's <c>id</c>, to its category by the category's <c>code</c>
/// and to its script and script extensions by the script's <c>code</c>.
/// Script extensions are only written when they differ from the script itself.
/// </remarks>
public static class UcdJsonWriter
{
    private static readonly JsonSerializerOptions IndentedOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions CompactOptions = new(IndentedOptions)
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Writes the list of blocks.
    /// </summary>
    /// <param name="ucd">The UCD data.</param>
    /// <param name="path">The file to write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public static Task WriteBlocksAsync(UcdData ucd, string path)
    {
        var content = new
        {
            ucd.UnicodeVersion,
            Blocks = ucd.Blocks.Select((b, i) => new
            {
                Id = i,
                First = b.FirstCodePoint,
                Last = b.LastCodePoint,
                b.Name,
            }),
        };

        return WriteAsync(path, content, IndentedOptions);
    }

    /// <summary>
    /// Writes the list of general categories.
    /// </summary>
    /// <param name="ucd">The UCD data.</param>
    /// <param name="aliases">The property value names, from PropertyValueAliases.txt.</param>
    /// <param name="path">The file to write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public static Task WriteCategoriesAsync(UcdData ucd, PropertyValueAliases aliases, string path)
    {
        var content = new
        {
            ucd.UnicodeVersion,
            aliases.Categories,
        };

        return WriteAsync(path, content, IndentedOptions);
    }

    /// <summary>
    /// Writes the list of scripts.
    /// </summary>
    /// <param name="ucd">The UCD data.</param>
    /// <param name="aliases">The property value names, from PropertyValueAliases.txt.</param>
    /// <param name="path">The file to write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public static Task WriteScriptsAsync(UcdData ucd, PropertyValueAliases aliases, string path)
    {
        var content = new
        {
            ucd.UnicodeVersion,
            aliases.Scripts,
        };

        return WriteAsync(path, content, IndentedOptions);
    }

    /// <summary>
    /// Writes the list of characters. This file is large, so it is written without indentation.
    /// </summary>
    /// <param name="ucd">The UCD data.</param>
    /// <param name="aliases">The property value names, from PropertyValueAliases.txt, to validate the references.</param>
    /// <param name="path">The file to write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public static Task WriteCharactersAsync(UcdData ucd, PropertyValueAliases aliases, string path)
    {
        EnsureKnown("general categories", ucd.Characters.Select(c => c.CategoryCode), aliases.Categories.Select(c => c.Code));
        EnsureKnown("scripts", ucd.Characters.SelectMany(c => c.ScriptExtensionCodes.Append(c.ScriptCode)), aliases.Scripts.Select(s => s.Code));

        var content = new
        {
            ucd.UnicodeVersion,
            Characters = ucd.Characters.Select(c => new
            {
                c.CodePoint,
                c.Name,
                c.AlternateNames,
                Block = FindBlockId(ucd.Blocks, c.CodePoint),
                Category = c.CategoryCode,
                Script = c.ScriptCode,
                ScriptExtensions = c.ScriptExtensionCodes.Count == 1 && c.ScriptExtensionCodes[0] == c.ScriptCode
                    ? null
                    : c.ScriptExtensionCodes,
            }),
        };

        return WriteAsync(path, content, CompactOptions);
    }

    private static void EnsureKnown(string kind, IEnumerable<string> used, IEnumerable<string> known)
    {
        var knownSet = known.ToHashSet(StringComparer.Ordinal);
        var unknown = used.Where(c => !knownSet.Contains(c)).Distinct().ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidDataException($"Unknown {kind}: {string.Join(", ", unknown)}.");
        }
    }

    private static async Task WriteAsync<T>(string path, T content, JsonSerializerOptions options)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, content, options);
    }

    /// <summary>
    /// Finds the index of the block containing <paramref name="codePoint"/>; blocks are sorted and do not overlap.
    /// </summary>
    private static int? FindBlockId(IReadOnlyList<UnicodeBlock> blocks, int codePoint)
    {
        int low = 0, high = blocks.Count - 1;
        while (low <= high)
        {
            var mid = (low + high) / 2;
            if (codePoint < blocks[mid].FirstCodePoint)
            {
                high = mid - 1;
            }
            else if (codePoint > blocks[mid].LastCodePoint)
            {
                low = mid + 1;
            }
            else
            {
                return mid;
            }
        }

        return null;
    }
}
