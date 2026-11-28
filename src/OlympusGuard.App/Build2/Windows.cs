using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OlympusGuard.App.Services;
namespace OlympusGuard.App.Build2;

public abstract class ModuleWindow : Window
{
    protected readonly StackPanel Header = new() { Margin = new Thickness(18) };
    protected readonly TextBlock Status = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightBlue, Margin = new Thickness(0,10,0,8) };
    protected readonly DockPanel Layout = new();
    protected ModuleWindow(string title, string subtitle)
    {
        Title = "Olympus Guard — " + title; Width = 980; Height = 660; MinWidth=650; MinHeight=430;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(9,19,34)); Foreground=Brushes.White;
        Header.Children.Add(new TextBlock { Text=title, FontSize=28, FontWeight=FontWeights.Bold, Foreground=Brushes.Wheat });
        Header.Children.Add(new TextBlock { Text=subtitle, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,8,0,8) });
        var bottom = new TextBlock { Text="L A Botelho • Build 2 • Operações somente leitura", Foreground=Brushes.Wheat, Margin=new Thickness(18) };
        DockPanel.SetDock(bottom,Dock.Bottom); Layout.Children.Add(bottom);
        DockPanel.SetDock(Header,Dock.Top); Layout.Children.Add(Header); Content=Layout;
    }
    protected static Button ButtonFor(string text) => new() { Content=text, Padding=new Thickness(14,9,14,9), Margin=new Thickness(0,5,8,5), MinHeight=38 };
    protected static DataGrid Table(params (string title,string path)[] columns)
    {
        var grid=new DataGrid { AutoGenerateColumns=false, IsReadOnly=true, CanUserAddRows=false, CanUserDeleteRows=false,
            EnableRowVirtualization=true, EnableColumnVirtualization=true, Margin=new Thickness(18,0,18,0) };
        foreach(var (title,path) in columns)
            grid.Columns.Add(new DataGridTextColumn { Header=title, Binding=new System.Windows.Data.Binding(path) });
        return grid;
    }
}

public sealed class QuickWindow : ModuleWindow
{
    public Button StartButton { get; } = ButtonFor("Iniciar inventário SHA-256");
    public Button CancelButton { get; } = ButtonFor("Cancelar");
    public DataGrid Results { get; } = Table(("Nome","Name"),("Caminho","Path"),("Bytes","Bytes"),("SHA-256","Sha256"),("Estado","Status"));
    private readonly TextBox details = new() { IsReadOnly=true, TextWrapping=TextWrapping.Wrap, MaxHeight=120, VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
    private CancellationTokenSource? active;
    public QuickWindow() : base("Varredura Rápida","Downloads + Documentos, incluindo subpastas locais. Inventário e hash, não detecção de malware.")
    {
        var bar=new WrapPanel(); bar.Children.Add(StartButton); bar.Children.Add(CancelButton);
        Header.Children.Add(bar); Header.Children.Add(Status); Header.Children.Add(details); Layout.Children.Add(Results);
        CancelButton.IsEnabled=false; StartButton.Click+=async (_,_)=>await Scan(); CancelButton.Click+=(_,_)=>active?.Cancel();
        Closed+=(_,_)=>active?.Cancel(); Status.Text="Nenhuma leitura iniciada.";
    }
    private async Task Scan()
    {
        if(active!=null)return;
        using var cts=new CancellationTokenSource(); active=cts; StartButton.IsEnabled=false; CancelButton.IsEnabled=true;
        Results.ItemsSource=null; details.Text=""; Status.Text="Calculando hashes locais…";
        try
        {
            var roots=ReadOnlyServices.UserRoots();
            details.Text=string.Join(Environment.NewLine,roots);
            var result=await Task.Run(()=>ReadOnlyServices.InventoryAsync(roots,true,cts.Token),cts.Token);
            Results.ItemsSource=result.Files;
            Status.Text=$"Arquivos listados: {result.Files.Count} | SHA-256 calculados: {result.Hashed} | Não calculados: {result.Files.Count-result.Hashed} | Bytes conhecidos: {result.TotalBytes:N0} | Ocorrências de pasta: {result.Issues.Count}.";
            details.Text=string.Join(Environment.NewLine,roots.Concat(result.Issues));
        }
        catch(OperationCanceledException){Status.Text="Cancelado; nenhum resultado parcial apresentado.";}
        catch(Exception ex){Status.Text="Inventário indisponível: "+ex.Message;}
        finally{active=null;StartButton.IsEnabled=true;CancelButton.IsEnabled=false;}
    }
}

public sealed class QuarantineWindow : ModuleWindow
{
    public Button RestoreButton { get; } = ButtonFor("Restaurar — Em breve");
    public DataGrid Results { get; } = Table(("ID","Id"),("Origem","OriginalPath"),("Local de quarentena","StoredPath"));
    public QuarantineWindow() : base("Quarentena","Consulta local de registros. Não move, remove ou restaura arquivos.")
    {
        RestoreButton.IsEnabled=false; Header.Children.Add(RestoreButton); Header.Children.Add(Status); Layout.Children.Add(Results);
        Loaded+=(_,_)=>{
            try{var rows=ReadOnlyServices.Quarantine(LocalData.DatabasePath);Results.ItemsSource=rows;Status.Text=rows.Count==0?"Quarentena vazia: 0 registros.":$"{rows.Count} registros; restauração ainda não implementada.";}
            catch(Exception ex){Status.Text="Não foi possível consultar a quarentena: "+ex.Message;}
        };
    }
}

public sealed class ToolsWindow : ModuleWindow
{
    public Button TempButton { get; } = ButtonFor("Limpar Temp — consultar tamanho");
    public Button InfoButton { get; } = ButtonFor("Info do Sistema");
    public Button UpdateButton { get; } = ButtonFor("Verificar Updates do Windows");
    private readonly TextBox output=new(){ IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(18,0,18,0) };
    private CancellationTokenSource? active;
    public ToolsWindow() : base("Ferramentas","Somente leitura. Nenhum arquivo é apagado, nenhuma configuração é alterada.")
    {
        var bar=new WrapPanel();bar.Children.Add(TempButton);bar.Children.Add(InfoButton);bar.Children.Add(UpdateButton);Header.Children.Add(bar);Header.Children.Add(Status);Layout.Children.Add(output);
        Status.Text="Selecione uma consulta.";
        TempButton.Click+=async (_,_)=>await Execute(async ct=>{
            var root=Path.GetTempPath();
            var result=await Task.Run(()=>ReadOnlyServices.InventoryAsync(new[]{root},false,ct),ct);
            return $"Pasta: {root}\nArquivos listados: {result.Files.Count}\nBytes conhecidos: {result.TotalBytes:N0}\nArquivos sem tamanho: {result.Files.Count(f=>!f.Bytes.HasValue)}\nOcorrências: {result.Issues.Count}\nNenhuma exclusão foi realizada.\n"+string.Join(Environment.NewLine,result.Issues);
        });
        InfoButton.Click+=async (_,_)=>await Execute(ct=>Task.Run(ReadOnlyServices.SystemInfo,ct));
        UpdateButton.Click+=async (_,_)=>await Execute(async ct=>{var r=await ReadOnlyServices.UpdatesAsync(ct);return (r.Success?"Consulta concluída.\n":"Consulta parcial ou indisponível.\n")+r.Text;});
        Closed+=(_,_)=>active?.Cancel();
    }
    private async Task Execute(Func<CancellationToken,Task<string>> action)
    {
        if(active!=null)return;using var cts=new CancellationTokenSource();active=cts;
        TempButton.IsEnabled=InfoButton.IsEnabled=UpdateButton.IsEnabled=false;Status.Text="Consultando…";output.Clear();
        try{output.Text=await action(cts.Token);Status.Text="Resultado da consulta";}
        catch(OperationCanceledException){Status.Text="Consulta cancelada.";}
        catch(Exception ex){Status.Text="Consulta indisponível: "+ex.Message;}
        finally{active=null;TempButton.IsEnabled=InfoButton.IsEnabled=UpdateButton.IsEnabled=true;}
    }
}
