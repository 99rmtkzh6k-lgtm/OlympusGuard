using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OlympusGuard.App;
using OlympusGuard.App.Build6;
using OlympusGuard.App.Services;
using B2=OlympusGuard.App.Build2;
using B3=OlympusGuard.App.Build3;
using B4=OlympusGuard.App.Build4;
using B5=OlympusGuard.App.Build5;
using B6=OlympusGuard.App.Build6;

internal static class Program
{
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);count++;}
    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach(var item in LogicalTreeHelper.GetChildren(root))
            if(item is DependencyObject d){yield return d;foreach(var child in Descendants(d))yield return child;}
    }
    [STAThread] static int Main()
    {
        try{
            Check(HelpContent.Product=="OlympusGuard"&&HelpContent.Author=="L A Botelho"&&HelpContent.Version=="Build 6","B6-01 identity and version");
            Check(HelpContent.Disclaimer.Contains("não é um antivírus")&&HelpContent.Disclaimer.Contains("não detecta ameaças"),"B6-02 explicit no antivirus or detection claim");
            string[] expected={"Central de Segurança","Varredura Rápida","Iniciar inventário SHA-256","Varredura Completa","Iniciar inventário completo","Cancelar","Histórico","Atualizar","Quarentena","Restaurar","Ferramentas","Limpar Temp","Info do Sistema","Verificar Updates do Windows","Relatórios","Exportar Relatório CSV","Backup Local","Criar Backup","Verificar Integridade","Restaurar Config Padrão","Sim","Não","Configurações","Música","Volume","Jogos","Voltar","Ajuda / Sobre","Minimizar","Maximizar / Restaurar tamanho","Fechar"};
            Check(expected.All(label=>HelpContent.Lines.Count(x=>x.StartsWith(label+" — ",StringComparison.Ordinal))==1)&&HelpContent.Lines.Count==expected.Length,"B6-03 one guide line for each listed control");
            Check(HelpContent.Lines.All(x=>!x.Contains('\n')&&!x.Contains('\r')),"B6-04 guide is one logical line per control");
            Check(HelpContent.Lines.Any(x=>x.Contains("catálogo local offline"))&&HelpContent.Lines.Any(x=>x.Contains("sem exclusão")),"B6-05 limitations described");
            var app=new Application();
            var main=new MainWindow();
            B2.Navigation.Attach(main);B3.Navigation.Attach(main);B4.Navigation.Attach(main);B5.Navigation.Attach(main);
            var panel=(Panel)((Button)main.FindName("SettingsButton")).Parent;
            var before=panel.Children.OfType<Button>().ToArray();
            var previous=before.Where(x=>!ReferenceEquals(x,main.FindName("GamesButton"))).Select(x=>(Button:x,Content:x.Content,Enabled:x.IsEnabled)).ToArray();
            B6.Navigation.Attach(main);B6.Navigation.Attach(main);
            Check(panel.Children.OfType<Button>().Count(x=>Equals(x.Content,"Ajuda / Sobre"))==1,"B6-06 help menu once");
            var game=(Button)main.FindName("GamesButton");
            Check(game.IsEnabled&&Equals(game.Content,"Jogos"),"B6-07 games menu opens placeholder");
            Check(previous.All(x=>panel.Children.Contains(x.Button)&&Equals(x.Button.Content,x.Content)&&x.Button.IsEnabled==x.Enabled)&&panel.Children.OfType<Button>().Count()==before.Length+1,"B6-08 previous navigation untouched");
            var help=new HelpWindow();
            Check(help.Title.Contains("Ajuda / Sobre")&&help.Guide.Text.Contains(HelpContent.Disclaimer)&&HelpContent.Lines.All(x=>help.Guide.Text.Contains(x)),"B6-09 actual help window constructed");
            Check(!Descendants(help).OfType<Button>().Any()&&!Descendants(help).OfType<TextBox>().Any(),"B6-10 help has no action or editable field");
            var games=new GamesWindow();
            var buttons=Descendants(games).OfType<Button>().ToArray();
            Check(games.Title.EndsWith("Jogos")&&games.Placeholder.Text=="Em breve"&&buttons.Length==1&&ReferenceEquals(buttons[0],games.BackButton)&&Equals(games.BackButton.Content,"Voltar")&&games.BackButton.IsEnabled,"B6-11 games exactly one back button");
            bool closed=false;games.Closed+=(_,_)=>closed=true;
            games.BackButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,games.BackButton));
            Check(closed,"B6-12 back routed event closes unshown games window");
            Check(!Directory.Exists(LocalData.DirectoryPath),"B6-13 no local app data created by new screens and test navigation");
            Console.WriteLine($"TOTAL PASS: {count}/13");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);Console.WriteLine($"TOTAL PASS BEFORE FAILURE: {count}/13");return 1;}
    }
}
