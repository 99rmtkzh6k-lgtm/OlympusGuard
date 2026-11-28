using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OlympusGuard.App.Build3;
using OlympusGuard.App.Services;

namespace OlympusGuard.App.Build4;

public sealed class ReportsWindow : Build3Window
{
    private readonly string database;
    private IReadOnlyList<HistoryEntry>? rows;
    public Button ExportButton{get;}=ButtonFor("Exportar Relatório CSV");
    public TextBlock SummaryText{get;}=new(){TextWrapping=TextWrapping.Wrap,FontSize=20,Margin=new Thickness(18)};
    public ReportsWindow():this(LocalData.DatabasePath){}
    public ReportsWindow(string database):base("Relatórios","Resumos locais do histórico. Os totais somam as varreduras registradas, inclusive arquivos repetidos entre varreduras. Bytes conhecidos; sem detecção de ameaças.")
    {
        this.database=database;
        ExportButton.IsEnabled=false;
        Header.Children.Add(ExportButton);Header.Children.Add(Status);Layout.Children.Add(SummaryText);
        Loaded+=(_,_)=>Refresh();
        ExportButton.Click+=(_,_)=>Export();
    }
    public void Refresh()
    {
        rows=null;ExportButton.IsEnabled=false;SummaryText.Text="";
        try
        {
            var loaded=Reports.Read(database);var s=Reports.Summarize(loaded);
            SummaryText.Text=$"Total de varreduras: {s.Scans:N0}\n\nTotal de arquivos: {s.Files:N0}\n\nTotal de bytes conhecidos: {s.Bytes:N0}\n\nÚltima varredura: {s.LastDate??"Nenhuma"}";
            rows=loaded;ExportButton.IsEnabled=true;Status.Text="Consulta local concluída. Banco não alterado.";
        }
        catch{Status.Text="Relatório indisponível; nenhum dado exportado.";}
    }
    private void Export()
    {
        if(rows is null)return;
        var dialog=new SaveFileDialog{Title="Salvar resumos do histórico",Filter="CSV (*.csv)|*.csv",DefaultExt=".csv",AddExtension=true,
            FileName="OlympusGuard-relatorio.csv",CheckPathExists=true,OverwritePrompt=true};
        if(dialog.ShowDialog(this)!=true)return;
        try{Reports.ExportNewLocalFile(dialog.FileName,rows);Status.Text="CSV salvo. Somente os resumos foram exportados.";}
        catch(System.IO.IOException){Status.Text="Não foi possível criar o CSV. Escolha um nome novo em pasta local; arquivos existentes não são substituídos.";}
        catch{Status.Text="Não foi possível exportar o CSV.";}
    }
}
