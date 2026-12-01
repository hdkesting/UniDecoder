namespace Unidecoder.Maui;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets the current <see cref="App"/> instance in use
    /// </summary>
    public new static App Current => (App)Application.Current!;

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Called to create each window, so Windows is still empty for the first one.
        return new Window(new AppShell());
    }
}