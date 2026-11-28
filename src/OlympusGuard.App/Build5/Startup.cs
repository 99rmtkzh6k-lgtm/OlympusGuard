using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace OlympusGuard.App
{
    public partial class App
    {
        private readonly bool build5Registration=Build5.Navigation.Register();
    }
}
namespace OlympusGuard.App.Build5
{
    public static class Navigation
    {
        private static bool registered;
        private static readonly ConditionalWeakTable<MainWindow,object> Attached=new();
        public static bool Register()
        {
            if(registered)return true;
            EventManager.RegisterClassHandler(typeof(MainWindow),FrameworkElement.LoadedEvent,new RoutedEventHandler((sender,_)=>{
                if(sender is MainWindow w)w.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
                    new Action(()=>{if(w.IsLoaded)Attach(w);}));
            }));
            registered=true;return true;
        }
        public static void Attach(MainWindow window)
        {
            if(Attached.TryGetValue(window,out _))return;
            var settings=window.FindName("SettingsButton") as Button??throw new InvalidOperationException("Menu ausente.");
            if(settings.Parent is not Panel panel)throw new InvalidOperationException("Menu ausente.");
            var backup=new Button{Content="Backup Local",Style=settings.Style,IsEnabled=true};
            backup.Click+=(_,_)=>{var child=new BackupWindow(window){Owner=window};child.ShowDialog();};
            panel.Children.Insert(panel.Children.IndexOf(settings),backup);
            Attached.Add(window,new object());
        }
    }
}
