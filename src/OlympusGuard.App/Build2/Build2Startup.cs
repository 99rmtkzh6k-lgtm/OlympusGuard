using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace OlympusGuard.App;

public partial class App
{
    protected override void OnStartup(StartupEventArgs e)
    {
        EventManager.RegisterClassHandler(typeof(MainWindow), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, args) =>
            {
                if (sender is MainWindow window)
                    window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
                        new Action(() => { if (window.IsLoaded) Build2.Navigation.Attach(window); }));
            }));
        base.OnStartup(e);
    }
}
