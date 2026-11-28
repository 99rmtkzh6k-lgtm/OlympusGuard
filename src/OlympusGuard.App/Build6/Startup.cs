using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace OlympusGuard.App
{
    public partial class App
    {
        private readonly bool build6Registration=Build6.Navigation.Register();
    }
}
namespace OlympusGuard.App.Build6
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
            var games=window.FindName("GamesButton") as Button??throw new InvalidOperationException("GamesButton ausente.");
            var settings=window.FindName("SettingsButton") as Button??throw new InvalidOperationException("SettingsButton ausente.");
            if(settings.Parent is not Panel panel)throw new InvalidOperationException("Menu ausente.");
            games.Content="Jogos";games.IsEnabled=true;
            games.Click+=(_,_)=>Open(new GamesWindow(),window);
            var help=new Button{Content="Ajuda / Sobre",Style=settings.Style,IsEnabled=true};
            help.Click+=(_,_)=>Open(new HelpWindow(),window);
            panel.Children.Insert(panel.Children.IndexOf(settings)+1,help);
            Attached.Add(window,new object());
        }
        private static void Open(Window child,Window owner){child.Owner=owner;child.ShowDialog();}
    }
}
