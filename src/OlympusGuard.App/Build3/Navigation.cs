using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using OlympusGuard.App.Build2;
using OlympusGuard.App.Services;

namespace OlympusGuard.App.Build3;

public static class Navigation
{
    private static readonly ConditionalWeakTable<MainWindow, object> Attached = new();
    private static readonly ConditionalWeakTable<QuickWindow, object> Observed = new();
    public static void Attach(MainWindow window)
    {
        if (Attached.TryGetValue(window, out _)) return;
        var full = window.FindName("FullButton") as Button ?? throw new InvalidOperationException("FullButton ausente.");
        if (full.Parent is not Panel panel) throw new InvalidOperationException("Menu não encontrado.");
        Attached.Add(window, new object());
        full.Content = "Varredura Completa";
        full.IsEnabled = true;
        full.Click += (_, _) => Open(new FullWindow(), window);
        var history = new Button { Content = "Histórico", Style = full.Style, IsEnabled = true };
        history.Click += (_, _) => Open(new HistoryWindow(), window);
        panel.Children.Insert(panel.Children.IndexOf(full)+1, history);
    }
    private static void Open(Window child, Window owner) { child.Owner=owner; child.ShowDialog(); }

    // Existing quick inventory and its result are not modified. Observe only successful completion.
    public static void ObserveQuick(QuickWindow window, string database)
    {
        if (Observed.TryGetValue(window, out _)) return;
        var descriptor=DependencyPropertyDescriptor.FromProperty(ItemsControl.ItemsSourceProperty, typeof(DataGrid))
            ?? throw new InvalidOperationException("Observador de resultados indisponível.");
        Observed.Add(window,new object());
        var note=new TextBlock { TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,6,0,0) };
        if (window.Content is DockPanel dock && dock.Children.OfType<StackPanel>().FirstOrDefault() is StackPanel header)
            header.Children.Add(note);
        object? last=null;
        EventHandler handler=(_,_)=>{
            if (window.Results.ItemsSource is not IReadOnlyList<FileRow> rows) { last=null; return; }
            if (ReferenceEquals(last,rows)) return;
            last=rows;
            try
            {
                HistoryStore.Add(database, HistoryStore.QuickFolders, rows.Count,
                    rows.Where(r=>r.Bytes.HasValue).Sum(r=>r.Bytes!.Value), DateTimeOffset.UtcNow);
                note.Text="Resumo local registrado no histórico.";
            }
            catch { note.Text="Inventário concluído; não foi possível registrar o histórico local."; }
        };
        descriptor.AddValueChanged(window.Results,handler);
        window.Closed+=(_,_)=>descriptor.RemoveValueChanged(window.Results,handler);
    }
}
