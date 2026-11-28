using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OlympusGuard.App.Build3;

namespace OlympusGuard.App.Build6;

public sealed class HelpWindow:Build3Window
{
    public TextBlock Guide{get;}=new(){TextWrapping=TextWrapping.Wrap,FontSize=16,Margin=new Thickness(18)};
    public HelpWindow():base("Ajuda / Sobre",HelpContent.Product+" • "+HelpContent.Author+" • "+HelpContent.Version)
    {
        Guide.Text=HelpContent.Disclaimer+"\n\n"+string.Join("\n\n",HelpContent.Lines);
        Layout.Children.Add(new ScrollViewer{Content=Guide,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
    }
}
public sealed class GamesWindow:Build3Window
{
    public Button BackButton{get;}=ButtonFor("Voltar");
    public TextBlock Placeholder{get;}=new(){Text="Em breve",FontSize=32,Foreground=Brushes.Wheat,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
    public GamesWindow():base("Jogos","")
    {
        Header.Children.Add(BackButton);
        BackButton.Click+=(_,_)=>Close();
        Layout.Children.Add(Placeholder);
    }
}
