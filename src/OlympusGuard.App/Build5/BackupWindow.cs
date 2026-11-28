using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OlympusGuard.App.Build3;
using OlympusGuard.App.Services;

namespace OlympusGuard.App.Build5;

public sealed class BackupWindow:Build3Window
{
    private readonly string database;
    private readonly Func<bool,bool> restore;
    private bool busy;
    public Button BackupButton{get;}=ButtonFor("Criar Backup");
    public Button CheckButton{get;}=ButtonFor("Verificar Integridade");
    public Button ResetButton{get;}=ButtonFor("Restaurar Config Padrão");
    public TextBlock Result{get;}=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(18),FontSize=17};
    public BackupWindow(MainWindow owner):this(LocalData.DatabasePath,owner.RestoreBuild5Preferences){}
    public BackupWindow(string database,Func<bool,bool> restore):base("Backup Local","Cópia consistente do SQLite em arquivo novo escolhido por você. Sem envio de dados ou exclusão de arquivos.")
    {
        this.database=database;this.restore=restore;
        var bar=new WrapPanel();bar.Children.Add(BackupButton);bar.Children.Add(CheckButton);bar.Children.Add(ResetButton);
        Header.Children.Add(bar);Header.Children.Add(Status);Layout.Children.Add(new ScrollViewer{Content=Result,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Status.Text="Selecione uma operação.";
        BackupButton.Click+=async(_,_)=>await Backup();
        CheckButton.Click+=async(_,_)=>await Execute(()=>Format(BackupService.Check(database)));
        ResetButton.Click+=(_,_)=>Reset();
        Closing+=(_,e)=>{if(busy){e.Cancel=true;Status.Text="Operação em andamento; aguarde a conclusão para fechar."; }};
    }
    private static string Format(IntegrityResult r)=>$"Resultado: {(r.Ok?"OK":"ERRO")}\nquick_check: {string.Join("; ",r.Quick)}\nintegrity_check: {string.Join("; ",r.Full)}";
    private async Task Backup()
    {
        var dialog=new SaveFileDialog{Title="Salvar backup local do banco",Filter="SQLite (*.db)|*.db",DefaultExt=".db",
            AddExtension=true,FileName=BackupService.FileName(DateTime.Now),CheckPathExists=true,OverwritePrompt=true};
        if(dialog.ShowDialog(this)!=true)return;
        await Execute(()=>{var result=BackupService.Create(database,dialog.FileName);return "Backup aprovado. Original preservado.\n"+Format(result);});
    }
    private async Task Execute(Func<string> operation)
    {
        if(busy)return;busy=true;BackupButton.IsEnabled=CheckButton.IsEnabled=ResetButton.IsEnabled=false;
        Status.Text="Executando operação local…";Result.Text="";
        try{Result.Text=await Task.Run(operation);Status.Text="Operação concluída; consulte o resultado.";}
        catch(Exception ex){Status.Text="Operação não aprovada.";Result.Text=ex.Message+"\nSe um novo arquivo de backup foi criado antes da falha, ele foi mantido e não deve ser considerado válido.";}
        finally{busy=false;BackupButton.IsEnabled=CheckButton.IsEnabled=ResetButton.IsEnabled=true;}
    }
    private void Reset()
    {
        var answer=MessageBox.Show(this,"Restaurar somente a música para ligada e o volume para 12%? O banco e o histórico não serão alterados.",
            "Confirmar restauração",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No);
        if(answer!=MessageBoxResult.Yes){Status.Text="Cancelado. Nenhuma alteração.";return;}
        try{Status.Text=restore(true)?"Preferências musicais salvas. Reprodução audível depende do dispositivo.":"Nenhuma alteração.";}
        catch(Exception ex){Status.Text="Não foi possível restaurar: "+ex.Message;}
    }
}
