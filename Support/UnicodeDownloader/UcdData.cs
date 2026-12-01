// <copyright file="UcdData.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeDownloader;

using UnicodeData;

/// <summary>
/// The data read from the Unicode Character Database XML.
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
