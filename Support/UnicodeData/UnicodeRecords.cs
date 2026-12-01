// <copyright file="UnicodeRecords.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeData;

using System.Text.Json.Serialization;

/// <summary>
/// A Unicode block.
/// </summary>
/// <param name="Id">The id of the block: its index in the list of blocks, which is sorted by code point.</param>
/// <param name="FirstCodePoint">The first code point of the block.</param>
/// <param name="LastCodePoint">The last code point of the block (inclusive).</param>
/// <param name="Name">The name of the block.</param>
public sealed record UnicodeBlock(
    int Id,
    [property: JsonPropertyName("first")] int FirstCodePoint,
    [property: JsonPropertyName("last")] int LastCodePoint,
    string Name);

/// <summary>
/// A Unicode general category.
/// </summary>
/// <param name="Code">The short code, e.g. "Lu".</param>
/// <param name="Name">The descriptive name, e.g. "Uppercase Letter".</param>
public sealed record UnicodeCategory(string Code, string Name);

/// <summary>
/// A Unicode script.
/// </summary>
/// <param name="Code">The ISO 15924 code, e.g. "Latn".</param>
/// <param name="Name">The descriptive name, e.g. "Latin" or "Old Italic".</param>
public sealed record UnicodeScript(string Code, string Name);

/// <summary>
/// An assigned Unicode character.
/// </summary>
/// <param name="CodePoint">The code point.</param>
/// <param name="Name">The character name; empty for characters without one (such as controls).</param>
/// <param name="AlternateNames">The Unicode 1.0 name and the formal name aliases.</param>
/// <param name="BlockId">The <see cref="UnicodeBlock.Id"/> of the block containing the character, if any.</param>
/// <param name="CategoryCode">The <see cref="UnicodeCategory.Code"/> of the general category, e.g. "Lu".</param>
/// <param name="ScriptCode">The <see cref="UnicodeScript.Code"/> of the script, e.g. "Latn"; "Zyyy" is Common, "Zinh" is Inherited.</param>
/// <param name="ScriptExtensionCodes">
/// The codes of all scripts the character is used with (Script_Extensions), e.g. ["Arab", "Syrc"];
/// <see langword="null"/> when that is just <paramref name="ScriptCode"/>.
/// </param>
public sealed record UnicodeCharacter(
    int CodePoint,
    string Name,
    IReadOnlyList<string> AlternateNames,
    [property: JsonPropertyName("block"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? BlockId,
    [property: JsonPropertyName("category")] string CategoryCode,
    [property: JsonPropertyName("script")] string ScriptCode,
    [property: JsonPropertyName("scriptExtensions"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? ScriptExtensionCodes);

/// <summary>
/// All generated Unicode data.
/// </summary>
/// <param name="UnicodeVersion">The Unicode version, e.g. "Unicode 18.0.0".</param>
/// <param name="Blocks">The blocks, sorted by code point.</param>
/// <param name="Categories">The general categories.</param>
/// <param name="Scripts">The scripts.</param>
/// <param name="Characters">The assigned characters, sorted by code point.</param>
public sealed record UnicodeDataSet(
    string UnicodeVersion,
    IReadOnlyList<UnicodeBlock> Blocks,
    IReadOnlyList<UnicodeCategory> Categories,
    IReadOnlyList<UnicodeScript> Scripts,
    IReadOnlyList<UnicodeCharacter> Characters);
