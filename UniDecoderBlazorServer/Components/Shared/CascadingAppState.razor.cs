using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace UniDecoderBlazorServer.Components.Shared;

public partial class CascadingAppState
{
    private string? _nameSearchText;
    private string? _textSplitText;
    private string? _blockName;
    private string? _categoryName;
    private string? _scriptName;

    [Parameter]
    public RenderFragment ChildContent { get; set; } = null!;

    public string? NameSearchText
    {
        get => _nameSearchText;
        set
        {
            _nameSearchText = value;
            _ = InvokeAsync(() => Update(value));
        }
    }

    public string? TextSplitText
    {
        get => _textSplitText;
        set
        {
            _textSplitText = value;
            _ = InvokeAsync(() => Update(value));
        }
    }

    public string? BlockName
    {
        get => _blockName;
        set
        {
            _blockName = value;
            _ = InvokeAsync(() => Update(value));
        }
    }

    public string? CategoryName
    {
        get => _categoryName;
        set
        {
            _categoryName = value;
            _ = InvokeAsync(() => Update(value));
        }
    }

    public string? ScriptName
    {
        get => _scriptName;
        set
        {
            _scriptName = value;
            _ = InvokeAsync(() => Update(value));
        }
    }

    ///* this works locally, but not when deployed to Azure ??
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        // NB localStorage persists across browser restarts and tabs
        // sessionStorage is local to tab
        // use AfterRender lifecycle event, to have the SignalR link up-and-running
        // assign to the backing fields, so as not to invoke Update
        _nameSearchText = await localStorage.GetItemAsync<string>(nameof(NameSearchText));
        _textSplitText = await localStorage.GetItemAsync<string>(nameof(TextSplitText));
        _blockName = await localStorage.GetItemAsync<string>(nameof(BlockName));
        _categoryName = await localStorage.GetItemAsync<string>(nameof(CategoryName));
        _scriptName = await localStorage.GetItemAsync<string>(nameof(ScriptName));
    }

    private async Task Update(string? value, [CallerMemberName] string member = "")
    {
        try
        {
            if (value is not null)
            {
                await localStorage.SetItemAsync(member, value);
            }
            else
            {
                await localStorage.RemoveItemAsync(member);
            }
        }
        catch (JSDisconnectedException)
        {
            // the circuit is gone (tab closed or connection lost): nothing left to store into
        }
        catch (TaskCanceledException)
        {
            // idem
        }
    }
}
