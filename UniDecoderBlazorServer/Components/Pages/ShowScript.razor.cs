using Microsoft.AspNetCore.Components;

using UniDecoderBlazorServer.Models;
using UniDecoderBlazorServer.Components.Shared;

namespace UniDecoderBlazorServer.Components.Pages
{
    public partial class ShowScript
    {
        ElementReference dropdownElement;

        [CascadingParameter]
        public CascadingAppState AppState { get; set; } = null!;

        [Parameter]
        public string? ScriptName { get; set; }

        private List<CodepointInfo>? Characters { get; set; }

        private List<string>? Scripts { get; set; }

        protected override void OnInitialized()
        {
            Scripts = [.. myservice.GetAllScripts().Values];
        }

        protected override void OnParametersSet()
        {
            if (string.IsNullOrEmpty(ScriptName))
            {
                ScriptName = AppState?.ScriptName ?? "Latin";
            }

            PerformSearch();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            // "autofocus" doesn't work in Blazor
            await dropdownElement.FocusAsync();
        }

        private void UpdateScript(string? scriptName)
        {
            ScriptName = scriptName;
            PerformSearch();
        }

        private void PerformSearch()
        {
            if (!string.IsNullOrEmpty(ScriptName))
            {
                // links may use a script code ("Grek") or the name as written in the UCD files ("Old_Italic")
                ScriptName = myservice.GetScriptName(ScriptName) ?? ScriptName;
                Characters = myservice.GetCharactersOfScript(ScriptName);
                AppState?.ScriptName = ScriptName;
            }
            else
            {
                Characters = [];
            }
        }
    }
}
