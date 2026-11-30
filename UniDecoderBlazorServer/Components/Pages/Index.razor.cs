using System.Globalization;

using UniDecoderBlazorServer.Models;

namespace UniDecoderBlazorServer.Components.Pages
{
    public partial class Index
    {
        string unicodeVersion = "?";
        string characterCount = "…";
        CodepointInfo sample = null !;

        protected override async Task OnInitializedAsync()
        {
            unicodeVersion = myservice.GetUnicodeVersion().ToString();
            sample = myservice.ListCharacters("a").Single();

            // the page renders (showing "…") while the count is being calculated
            var count = await myservice.GetTotalCharacterCountAsync();
            var ci = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            ci.NumberFormat.NumberGroupSeparator = " "; // "thin space"
            characterCount = count.ToString("#,#", ci);
        }
    }
}