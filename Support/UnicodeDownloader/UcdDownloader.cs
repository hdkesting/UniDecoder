// <copyright file="UcdDownloader.cs" company="Hans Kesting">
// Copyright (c) Hans Kesting. All rights reserved.
// </copyright>

namespace UnicodeDownloader;

using System.Net;

/// <summary>
/// Downloads the Unicode Character Database files, reusing a local copy when it is still up to date.
/// </summary>
public static class UcdDownloader
{
    /// <summary>
    /// Downloads the file at <paramref name="source"/> to <paramref name="targetPath"/>, unless the server reports
    /// that the existing local file is still up to date.
    /// </summary>
    /// <remarks>
    /// The local file gets the server's Last-Modified time as its last write time, which is sent back as
    /// If-Modified-Since on the next run. The server answers 304 Not Modified when the local copy is current.
    /// </remarks>
    /// <param name="source">The URL to download.</param>
    /// <param name="targetPath">The local file to write.</param>
    /// <returns><see langword="true"/> when the file was downloaded; <see langword="false"/> when the local copy was used.</returns>
    public static async Task<bool> DownloadAsync(Uri source, string targetPath)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("UnicodeDownloader/1.0");

        using var request = new HttpRequestMessage(HttpMethod.Get, source);
        if (File.Exists(targetPath))
        {
            request.Headers.IfModifiedSince = File.GetLastWriteTimeUtc(targetPath);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (response.StatusCode == HttpStatusCode.NotModified)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();

        var tempPath = targetPath + ".tmp";
        await using (var target = File.Create(tempPath))
        {
            await response.Content.CopyToAsync(target);
        }

        if (response.Content.Headers.LastModified is { } lastModified)
        {
            File.SetLastWriteTimeUtc(tempPath, lastModified.UtcDateTime);
        }

        File.Move(tempPath, targetPath, overwrite: true);
        return true;
    }
}
