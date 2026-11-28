using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OlympusGuard.App.Build2;
using OlympusGuard.App.Services;

namespace OlympusGuard.App.Build3;

public abstract class Build3Window : Window
{
    protected readonly StackPanel Header=new(){Margin=new Thickness(18)};
    protected readonly TextBlock Status=new(){TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightBlue,Margin=new Thickness(0,8,0,8)};
    protected readonly DockPanel Layout=new();
    protected Build3Window(string title,string subtitle)
    {
        Title="Olympus Guard — "+title;Width=1050;Height=700;MinWidth=650;MinHeight=450;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Background=new SolidColorBrush(Color.FromRgb(9,19,34));Foreground=Brushes.White;
        Header.Children.Add(new TextBlock{Text=title,FontSize=28,FontWeight=FontWeights.Bold,Foreground=Brushes.Wheat});
        Header.Children.Add(new TextBlock{Text=subtitle,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)});
        var footer=new TextBlock{Text="L A Botelho • Build 3 • Inventário local, sem detecção de ameaças",Foreground=Brushes.Wheat,Margin=new Thickness(18)};
        DockPanel.SetDock(footer,Dock.Bottom);Layout.Children.Add(footer);
        DockPanel.SetDock(Header,Dock.Top);Layout.Children.Add(Header);Content=Layout;
    }
    protected static Button ButtonFor(string s)=>new(){Content=s,Padding=new Thickness(14,8,14,8),Margin=new Thickness(0,5,8,5),MinHeight=38};
    protected static DataGrid Table(params (string title,string path)[] columns)
    {
        var g=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,CanUserDeleteRows=false,
            EnableRowVirtualization=true,EnableColumnVirtualization=true,Margin=new Thickness(18,0,18,0)};
        foreach(var (title,path) in columns)g.Columns.Add(new DataGridTextColumn{Header=title,Binding=new System.Windows.Data.Binding(path)});
        return g;
    }
}
public sealed class FullWindow : Build3Window
{
    public Button StartButton{get;}=ButtonFor("Iniciar inventário completo");
    public Button CancelButton{get;}=ButtonFor("Cancelar");
    public Button HistoryButton{get;}=ButtonFor("Histórico");
    public ProgressBar ProgressBar{get;}=new(){Height=12,Visibility=Visibility.Collapsed};
    public DataGrid Results{get;}=Table(("Nome","Name"),("Caminho","Path"),("Bytes","Bytes"),("SHA-256","Sha256"),("Estado","Status"));
    private readonly TextBox issues=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=95,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    private CancellationTokenSource? active;private bool closed;
    public FullWindow():base("Varredura Completa","Downloads, Documentos, Desktop e Imagens: subpastas locais, contagem, tamanho e SHA-256. Não é varredura de malware.")
    {
        var bar=new WrapPanel();bar.Children.Add(StartButton);bar.Children.Add(CancelButton);bar.Children.Add(HistoryButton);
        Header.Children.Add(bar);Header.Children.Add(ProgressBar);Header.Children.Add(Status);Header.Children.Add(issues);Layout.Children.Add(Results);
        CancelButton.IsEnabled=false;Status.Text="Nenhuma leitura iniciada.";
        StartButton.Click+=async(_,_)=>await Scan();
        CancelButton.Click+=(_,_)=>{CancelButton.IsEnabled=false;active?.Cancel();Status.Text="Cancelando…";};
        HistoryButton.Click+=(_,_)=>{var w=new HistoryWindow{Owner=this};w.ShowDialog();};
        Closed+=(_,_)=>{closed=true;active?.Cancel();};
    }
    private async Task Scan()
    {
        if(active!=null)return;
        using var cts=new CancellationTokenSource();active=cts;
        StartButton.IsEnabled=false;CancelButton.IsEnabled=true;HistoryButton.IsEnabled=false;
        Results.ItemsSource=null;issues.Clear();ProgressBar.IsIndeterminate=true;ProgressBar.Visibility=Visibility.Visible;
        Status.Text="Inventariando… (total final ainda desconhecido)";
        try
        {
            var progress=new Progress<ScanProgress>(p=>{
                if(!closed&&ReferenceEquals(active,cts)&&!cts.IsCancellationRequested)
                    Status.Text=$"Em andamento: {p.Files:N0} arquivos | {p.KnownBytes:N0} bytes conhecidos | {p.Hashed:N0} hashes | {p.Issues:N0} ocorrências de pasta";
            });
            var result=await Task.Run(()=>FullInventory.ScanAsync(FullInventory.Roots(),progress,cts.Token),cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            if(closed)return;
            Results.ItemsSource=result.Files;
            Status.Text=$"Concluído: {result.Files.Count:N0} arquivos | {result.TotalBytes:N0} bytes conhecidos | {result.Hashed:N0} hashes | {result.Files.Count-result.Hashed:N0} sem hash | {result.Issues.Count:N0} ocorrências de pasta.";
            issues.Text=string.Join(Environment.NewLine,result.Issues);
            try{HistoryStore.Add(LocalData.DatabasePath,HistoryStore.FullFolders,result.Files.Count,result.TotalBytes,DateTimeOffset.UtcNow);Status.Text+=" Resumo salvo localmente.";}
            catch{Status.Text+=" Não foi possível salvar o histórico.";}
        }
        catch(OperationCanceledException){if(!closed)Status.Text="Cancelado; nenhum resumo de conclusão salvo.";}
        catch(Exception ex){if(!closed)Status.Text="Inventário indisponível: "+ex.Message;}
        finally{active=null;if(!closed){ProgressBar.IsIndeterminate=false;ProgressBar.Visibility=Visibility.Collapsed;StartButton.IsEnabled=true;CancelButton.IsEnabled=false;HistoryButton.IsEnabled=true;}}
    }
}
public sealed class HistoryWindow : Build3Window
{
    public DataGrid Results{get;}=Table(("Data (UTC)","Date"),("Pastas","Folders"),("Arquivos","Count"),("Bytes conhecidos","TotalBytes"));
    private readonly string database;
    public HistoryWindow():this(LocalData.DatabasePath){}
    public HistoryWindow(string database):base("Histórico","Resumos locais de varreduras concluídas. Nenhum nome, caminho individual ou hash de arquivo é armazenado.")
    {
        this.database=database;var refresh=ButtonFor("Atualizar");
        Header.Children.Add(refresh);Header.Children.Add(Status);Layout.Children.Add(Results);
        Loaded+=(_,_)=>Refresh();refresh.Click+=(_,_)=>Refresh();
    }
    public void Refresh()
    {
        try{var rows=HistoryStore.Read(database);Results.ItemsSource=rows;Status.Text=$"{rows.Count:N0} registros de varredura.";}
        catch{Results.ItemsSource=null;Status.Text="Histórico indisponível.";}
    }
}
