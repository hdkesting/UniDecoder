// <copyright file="UcdReader.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeDownloader;

using System.Globalization;
using System.IO.Compression;
using System.Xml;

using UnicodeData;

/// <summary>
/// Reads the relevant parts of the flat UCD XML file (ucd.all.flat.xml).
/// </summary>
public static class UcdReader
{
    /// <summary>
    /// The XML namespace of the UCD XML format.
    /// </summary>
    public const string UcdNamespace = "http://www.unicode.org/ns/2003/ucd/1.0";

    /// <summary>
    /// Reads the UCD data from the downloaded zip archive.
    /// </summary>
    /// <param name="zipPath">The path of ucd.all.flat.zip.</param>
    /// <returns>The data read.</returns>
    public static UcdData Read(string zipPath)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        var entry = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"No XML file found in {zipPath}.");

        using var stream = entry.Open();
        return Read(stream);
    }

    /// <summary>
    /// Reads the UCD data from a stream containing the flat UCD XML.
    /// </summary>
    /// <param name="xmlStream">The XML stream.</param>
    /// <returns>The data read.</returns>
    public static UcdData Read(Stream xmlStream)
    {
        using var reader = XmlReader.Create(xmlStream, new XmlReaderSettings { IgnoreWhitespace = true, IgnoreComments = true });

        var version = string.Empty;
        var blocks = new List<UnicodeBlock>();
        var characters = new List<UnicodeCharacter>();

        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.NamespaceURI != UcdNamespace)
            {
                continue;
            }

            switch (reader.LocalName)
            {
                case "description":
                    version = reader.ReadElementContentAsString().Trim();
                    break;

                case "char":
                    // Ranges (first-cp/last-cp) are only used for the private use areas, which have no names.
                    if (reader.GetAttribute("cp") is not null)
                    {
                        characters.Add(ReadCharacter(reader));
                    }

                    break;

                case "block":
                    blocks.Add(new UnicodeBlock(
                        blocks.Count,
                        ParseCodePoint(reader.GetAttribute("first-cp")),
                        ParseCodePoint(reader.GetAttribute("last-cp")),
                        reader.GetAttribute("name") ?? string.Empty));
                    break;
            }
        }

        // The blocks follow the characters in the file, so the block references are filled in afterwards.
        var withBlocks = characters.Select(c => c with { BlockId = FindBlockId(blocks, c.CodePoint) }).ToList();
        return new UcdData(version, blocks, withBlocks);
    }

    /// <summary>
    /// Finds the id of the block containing <paramref name="codePoint"/>; blocks are sorted and do not overlap.
    /// </summary>
    private static int? FindBlockId(List<UnicodeBlock> blocks, int codePoint)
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
                return blocks[mid].Id;
            }
        }

        return null;
    }

    private static UnicodeCharacter ReadCharacter(XmlReader reader)
    {
        var codePoint = ParseCodePoint(reader.GetAttribute("cp"));
        var hex = codePoint.ToString("X4", CultureInfo.InvariantCulture);

        // Names of ideographs and similar are stored as a pattern, e.g. "CJK UNIFIED IDEOGRAPH-#".
        var name = (reader.GetAttribute("na") ?? string.Empty).Replace("#", hex, StringComparison.Ordinal);
        var category = reader.GetAttribute("gc") ?? throw new InvalidDataException($"Missing category for {hex}.");
        var script = reader.GetAttribute("sc") ?? throw new InvalidDataException($"Missing script for {hex}.");
        var scriptExtensions = (reader.GetAttribute("scx") ?? throw new InvalidDataException($"Missing script extensions for {hex}."))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var alternateNames = new List<string>();
        AddAlternateName(alternateNames, name, reader.GetAttribute("na1"));

        if (!reader.IsEmptyElement)
        {
            using var children = reader.ReadSubtree();
            while (children.Read())
            {
                if (children.NodeType == XmlNodeType.Element && children.LocalName == "name-alias")
                {
                    AddAlternateName(alternateNames, name, children.GetAttribute("alias"));
                }
            }
        }

        // Script extensions are only kept when they say more than the script itself.
        var extensions = scriptExtensions.Length == 1 && scriptExtensions[0] == script ? null : scriptExtensions;

        return new UnicodeCharacter(codePoint, name, alternateNames, BlockId: null, category, script, extensions);
    }

    private static void AddAlternateName(List<string> alternateNames, string name, string? alternate)
    {
        if (!string.IsNullOrEmpty(alternate) && alternate != name && !alternateNames.Contains(alternate))
        {
            alternateNames.Add(alternate);
        }
    }

    private static int ParseCodePoint(string? hex)
    {
        if (string.IsNullOrEmpty(hex))
        {
            throw new InvalidDataException("Missing code point attribute.");
        }

        return int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
}
