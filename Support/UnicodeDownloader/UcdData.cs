// <copyright file="UcdData.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeDownloader;

/// <summary>
/// The data read from the Unicode Character Database.
/// </summary>
/// <param name="UnicodeVersion">The description of the UCD, e.g. "Unicode 17.0.0".</param>
/// <param name="Blocks">The Unicode blocks, in file order.</param>
/// <param name="Characters">The assigned characters, in code point order.</param>
public sealed record UcdData(string UnicodeVersion, IReadOnlyList<UnicodeBlock> Blocks, IReadOnlyList<UnicodeCharacter> Characters);

/// <summary>
/// The names of the property values, read from PropertyValueAliases.txt.
/// </summary>
/// <param name="Categories">The general categories.</param>
/// <param name="Scripts">The scripts.</param>
public sealed record PropertyValueAliases(IReadOnlyList<UnicodeCategory> Categories, IReadOnlyList<UnicodeScript> Scripts);

/// <summary>
/// A Unicode block.
/// </summary>
/// <param name="FirstCodePoint">The first code point of the block.</param>
/// <param name="LastCodePoint">The last code point of the block (inclusive).</param>
/// <param name="Name">The name of the block.</param>
public sealed record UnicodeBlock(int FirstCodePoint, int LastCodePoint, string Name);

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
/// <param name="CategoryCode">The general category code, e.g. "Lu".</param>
/// <param name="ScriptCode">The script code (ISO 15924), e.g. "Latn"; "Zyyy" is Common, "Zinh" is Inherited.</param>
/// <param name="ScriptExtensionCodes">The codes of all scripts the character is used with (Script_Extensions), e.g. ["Arab", "Syrc"].</param>
public sealed record UnicodeCharacter(
    int CodePoint,
    string Name,
    IReadOnlyList<string> AlternateNames,
    string CategoryCode,
    string ScriptCode,
    IReadOnlyList<string> ScriptExtensionCodes);
