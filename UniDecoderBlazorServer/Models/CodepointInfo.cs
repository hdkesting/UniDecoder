// <copyright file="CodepointInfo.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UniDecoderBlazorServer.Models;

using UniDecoderBlazorServer.Support;

/// <summary>
/// Information about a single unicode codepoint.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CodepointInfo"/> class.
/// </remarks>
/// <param name="codepoint">The codepoint.</param>
/// <param name="name">The (upper case) Unicode name; empty when it has none.</param>
/// <param name="block">The name of the block.</param>
/// <param name="categoryCode">The general category code, e.g. "Lu".</param>
/// <param name="categoryName">The general category name, e.g. "Uppercase Letter".</param>
/// <param name="script">The name of the script, e.g. "Latin".</param>
public class CodepointInfo(int codepoint, string name, string block, string categoryCode, string categoryName, string script)
{
    /// <summary>
    /// Gets the character itself.
    /// </summary>
    /// <value>
    /// The character.
    /// </value>
    public string Character { get; } = GetDisplayText(codepoint, categoryCode);

    /// <summary>
    /// Gets the name of the character.
    /// </summary>
    /// <value>
    /// The name.
    /// </value>
    public string Name { get; } = name.ToTitleCase();

    /// <summary>
    /// Gets the block where the character appears.
    /// </summary>
    /// <value>
    /// The block.
    /// </value>
    public string Block { get; } = block;

    /// <summary>
    /// Gets the codepoint of the character.
    /// </summary>
    /// <value>
    /// The integer codepoint.
    /// </value>
    public int Codepoint { get; } = codepoint;

    /// <summary>
    /// Gets the codepoint of the character in hexadecimal.
    /// </summary>
    /// <value>
    /// The hexadecimal codepoint .
    /// </value>
    public string CodepointHex => Codepoint.ToString("X4");

    /// <summary>
    /// Gets the Unicode general category code, e.g. "Lu".
    /// </summary>
    /// <value>
    /// The category code.
    /// </value>
    public string CategoryCode { get; } = categoryCode;

    /// <summary>
    /// Gets the name of the Unicode category.
    /// </summary>
    public string CategoryName { get; } = categoryName;

    /// <summary>
    /// Gets the name of the Unicode script, e.g. "Latin", "Common" or "Inherited".
    /// </summary>
    public string Script { get; } = script;

    public override string ToString() => $"{Character} - '{Name}'";

    /// <summary>
    /// Gets a text to display the code point: control characters and invisible tag characters are replaced
    /// by a visible equivalent, nonspacing marks are shown on a dotted circle.
    /// </summary>
    private static string GetDisplayText(int codepoint, string categoryCode) => codepoint switch
    {
        <= 0x20 => char.ConvertFromUtf32(0x2400 + codepoint), // C0 controls and space: Control Pictures (␀ .. ␠)
        >= 0xD800 and <= 0xDFFF => "\uFFFD", // a lone surrogate can't be displayed
        >= 0xE0020 and <= 0xE007E => char.ConvertFromUtf32(codepoint - 0xE0000), // tag characters: their ASCII equivalent
        _ when categoryCode == "Mn" => "\u25CC" + char.ConvertFromUtf32(codepoint), // nonspacing mark on a dotted circle
        _ => char.ConvertFromUtf32(codepoint),
    };
}
