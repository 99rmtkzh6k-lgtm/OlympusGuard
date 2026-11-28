using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace OlympusGuard.App
{
    public partial class App
    {
        public App() => Build4.Navigation.Register();
    }
}
namespace OlympusGuard.App.Build4
{
    public static class Navigation
    {
        private static readonly ConditionalWeakTable<MainWindow,object> Attached=new();
        private static bool registered;
        public static void Register()
        {
            if(registered)return;
            registered=true;
            EventManager.RegisterClassHandler(typeof(MainWindow),FrameworkElement.LoadedEvent,
                new RoutedEventHandler((sender,_)=>{
                    if(sender is MainWindow w)
                        w.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
                            new Action(()=>{if(w.IsLoaded)Attach(w);}));
                }));
        }
        public static void Attach(MainWindow window)
        {
            if(Attached.TryGetValue(window,out _))return;
            var settings=window.FindName("SettingsButton") as Button ?? throw new InvalidOperationException("SettingsButton ausente.");
            if(settings.Parent is not Panel panel)throw new InvalidOperationException("Menu ausente.");
            window.AttachBuild4Settings();
            var reports=new Button{Content="Relatórios",Style=settings.Style,IsEnabled=true};
            reports.Click+=(_,_)=>{var child=new ReportsWindow{Owner=window};child.ShowDialog();};
            panel.Children.Insert(panel.Children.IndexOf(settings),reports);
            Attached.Add(window,new object());
        }
    }
}
