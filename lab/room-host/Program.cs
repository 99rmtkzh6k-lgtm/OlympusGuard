using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ClassicsRoom;
internal sealed class RoomWindow : Window
{
    private const string Origin = "classics-room.invalid";
    private static readonly Uri Entry = new("https://"+Origin+"/index.html");
    private readonly WebView2 browser = new();
    private readonly string root = Path.Combine(AppContext.BaseDirectory,"nova-sala");
    private readonly TextBlock status = new(){Text="Abrindo sala local…",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)};
    private readonly Button fallback = new(){Content="Abrir sala local no navegador",Margin=new Thickness(12),Visibility=Visibility.Collapsed};
    private bool closed;
    internal RoomWindow()
    {
        Title="ZEUVORYX Classics / Olympus — Sala 03 LAB";
        Width=1380;Height=900;MinWidth=700;MinHeight=550;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var panel=new DockPanel();var bar=new StackPanel();bar.Children.Add(status);bar.Children.Add(fallback);DockPanel.SetDock(bar,Dock.Top);panel.Children.Add(bar);panel.Children.Add(browser);Content=panel;
        Loaded+=InitializeRoom;
        fallback.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo(Path.Combine(root,"index.html")){UseShellExecute=true});}catch(Exception ex){status.Text="Falha: "+ex.Message;}};
        Closed+=(_,_)=>{closed=true;browser.Dispose();};
    }
    private static bool IsLocal(string text)=>Uri.TryCreate(text,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&uri.Host==Origin&&uri.IsDefaultPort&&uri.AbsolutePath=="/index.html";
    private void OpenExternal(string address,bool userInitiated)
    {
        if(!userInitiated||!Uri.TryCreate(address,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!string.IsNullOrEmpty(uri.UserInfo)||uri.Host==Origin)return;
        try{Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
        catch(Exception ex){status.Visibility=Visibility.Visible;status.Text="Link não aberto: "+ex.Message;}
    }
    private async void InitializeRoom(object sender,RoutedEventArgs e)
    {
        Loaded-=InitializeRoom;
        try
        {
            if(!File.Exists(Path.Combine(root,"index.html")))throw new FileNotFoundException("Sala não encontrada na pasta local.");
            string profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZEUVORYX-Classics","WebView2");
            var env=await CoreWebView2Environment.CreateAsync(userDataFolder:profile);
            if(closed)return;
            await browser.EnsureCoreWebView2Async(env);
            if(closed)return;
            var core=browser.CoreWebView2;
            core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;core.Settings.AreDevToolsEnabled=false;
            core.Settings.AreDefaultContextMenusEnabled=false;
            core.SetVirtualHostNameToFolderMapping(Origin,root,CoreWebView2HostResourceAccessKind.Deny);
            core.NavigationStarting+=(_,a)=>{if(!IsLocal(a.Uri)){a.Cancel=true;OpenExternal(a.Uri,a.IsUserInitiated);}};
            core.NewWindowRequested+=(_,a)=>{a.Handled=true;OpenExternal(a.Uri,a.IsUserInitiated);};
            core.PermissionRequested+=(_,a)=>a.State=CoreWebView2PermissionState.Deny;
            core.DownloadStarting+=(_,a)=>{a.Cancel=true;a.Handled=true;};
            core.NavigationCompleted+=(_,a)=>{if(closed)return;status.Visibility=a.IsSuccess?Visibility.Collapsed:Visibility.Visible;if(!a.IsSuccess)status.Text="Página local indisponível: "+a.WebErrorStatus;};
            browser.Source=Entry;
        }
        catch(Exception ex)
        {
            if(closed)return;
            browser.Visibility=Visibility.Collapsed;
            status.Text="A sala WebView2 não pôde abrir. Verifique se o runtime Microsoft Edge WebView2 está instalado. Nenhuma configuração do Windows foi alterada. "+ex.Message;
            fallback.Visibility=File.Exists(Path.Combine(root,"index.html"))?Visibility.Visible:Visibility.Collapsed;
        }
    }
}
internal static class Program
{
    [STAThread] public static void Main()
    {
        using var one=new Mutex(true,@"Local\ZEUVORYX.Olympus.ClassicsRoom.03",out var owns);
        if(!owns){MessageBox.Show("A sala de jogos já está aberta.","Classics");return;}
        try{var app=new Application();app.Run(new RoomWindow());}finally{one.ReleaseMutex();}
    }
}
