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
public static class ClassicsLauncher
{
    public static string HostPath(string baseDirectory)=>System.IO.Path.Combine(baseDirectory,"ClassicsRoom","ClassicsRoom.exe");
    public static void Open(Window owner)
    {
        try
        {
            var host=HostPath(System.AppContext.BaseDirectory);
            if(!System.IO.File.Exists(host)){MessageBox.Show(owner,"O módulo Classics 03 LAB não foi instalado. Use o pacote validado.","Sala de jogos");return;}
            var p=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(host){UseShellExecute=false,WorkingDirectory=System.IO.Path.GetDirectoryName(host)!});
            p?.Dispose();
        }
        catch(System.Exception ex){MessageBox.Show(owner,"Não foi possível abrir a sala: "+ex.Message,"Sala de jogos");}
    }
}
