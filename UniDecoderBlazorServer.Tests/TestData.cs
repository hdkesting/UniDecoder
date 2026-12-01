// UnicodeDataCache is static, and tests load different data into it: they must not run in parallel.
[assembly: DoNotParallelize]

namespace UniDecoderBlazorServer.Tests;

using System;
using System.IO;

using UniDecoderBlazorServer.Services;

using UnicodeData;

/// <summary>
/// Access to the app's generated Unicode data (the JSON files in the Data folder).
/// </summary>
internal static class TestData
{
    /// <summary>
    /// Loads the app's Unicode data into <see cref="UnicodeDataCache"/>, or marks the test inconclusive when the
    /// generated files are missing (they are not in Git, they are copied to the build output when present).
    /// </summary>
    public static void LoadAppData()
    {
        var dataFolder = Path.Combine(AppContext.BaseDirectory, UnicodeDataCache.DataFolderName);
        if (!File.Exists(Path.Combine(dataFolder, UnicodeDataFiles.CharactersFileName)))
        {
            Assert.Inconclusive($"No generated Unicode data in {dataFolder}.");
        }

        UnicodeDataCache.Load(dataFolder);
    }
}
