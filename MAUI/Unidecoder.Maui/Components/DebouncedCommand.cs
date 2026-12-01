using System.Windows.Input;

namespace Unidecoder.Maui.Components;

internal class DebouncedCommand(TimeSpan delay, Func<Task> action) : ICommand
{
    // based on https://www.codingwithcalvin.net/xamarin-forms-debouncing-an-entry-field/


    private CancellationTokenSource _throttleCts = new ();

    // CanExecute never changes, so there is nothing to raise; subscriptions are ignored.
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => action is not null;

    public void Execute(object? parameter)
	{
        _ = DebouncedSearch();
	}

    private async Task DebouncedSearch()
    {
        try
        {
            Interlocked.Exchange(ref _throttleCts, new CancellationTokenSource()).Cancel();

            //NOTE THE 'delay' HERE - WHICH IS THE TIME TO WAIT
            await Task.Delay(delay, _throttleCts.Token)

                //NOTICE THE "ACTUAL" SEARCH METHOD HERE
                .ContinueWith(async _ => await action(),
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnRanToCompletion,
                    TaskScheduler.FromCurrentSynchronizationContext());
        }
        catch
        {
            //Ignore any Threading errors
        }
    }
}
