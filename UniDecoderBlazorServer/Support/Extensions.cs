// <copyright file="Extensions.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UniDecoderBlazorServer.Support;

using System.Text.RegularExpressions;

/// <summary>
/// Various (string) extensions.
/// </summary>
public static partial class Extensions
{
    /// <summary>
    /// Converts the (upper case) input to Title Case.
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>The converted string.</returns>
    public static string ToTitleCase(this string input)
    {
        var ca = (input ?? string.Empty).ToCharArray();
        bool start = true;
        for (int i = 0; i < ca.Length; i++)
        {
            if (char.IsWhiteSpace(ca[i]))
            {
                start = true;
            }
            else if (start)
            {
                start = false;
            }
            else if (char.IsLetter(ca[i]))
            {
                ca[i] = char.ToLowerInvariant(ca[i]);
            }
        }

        return new string(ca);
    }

    /// <summary>
    /// Converts the PascalCased string into the separate words.
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>A string.</returns>
    public static string ToSeparateWords(this string input)
    {
        return string.IsNullOrEmpty(input)
                    ? string.Empty
                    : WordBreakFinder().Replace(input, " $1$2"); // insert space before capital letter
    }

    /// <summary>
    /// Enumerates the code points in the string. Surrogate pairs are combined; a lone surrogate is returned as is
    /// (unlike <see cref="string.EnumerateRunes"/>, which replaces it with U+FFFD).
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>The code points.</returns>
    public static IEnumerable<int> EnumerateCodePoints(this string input)
    {
        for (var i = 0; i < input.Length; i++)
        {
            if (char.IsHighSurrogate(input[i]) && i + 1 < input.Length && char.IsLowSurrogate(input[i + 1]))
            {
                yield return char.ConvertToUtf32(input[i], input[i + 1]);
                i++;
            }
            else
            {
                yield return input[i];
            }
        }
    }

    /// <summary>
    /// Match either a capital after a lowercase or digit (Pascal[C]ase),
    /// or a capital, after a capital and before a lowercase (UI[F]unction)
    /// </summary>
    /// <returns></returns>
    [GeneratedRegex(@"(?<=[a-z0-9])([A-Z])|(?<=[A-Z])([A-Z])(?=[a-z])")]
    private static partial Regex WordBreakFinder();
}
