using System.Windows;
using System.Windows.Threading;
namespace OlympusGuard.App;

public partial class MainWindow
{
    static MainWindow()
    {
        EventManager.RegisterClassHandler(typeof(MainWindow), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                if (sender is MainWindow w)
                    w.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
                        new Action(() => { if (w.IsLoaded) Build3.Navigation.Attach(w); }));
            }));
        EventManager.RegisterClassHandler(typeof(Build2.QuickWindow), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                if (sender is Build2.QuickWindow w)
                    Build3.Navigation.ObserveQuick(w, Services.LocalData.DatabasePath);
            }));
    }
}
