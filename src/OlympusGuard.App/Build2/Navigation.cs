using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
namespace OlympusGuard.App.Build2;

public static class Navigation
{
    private static readonly ConditionalWeakTable<Window, object> Attached = new();
    public static void Attach(MainWindow window)
    {
        if (Attached.TryGetValue(window, out _)) return;
        var names = new[] { "QuickButton", "QuarantineButton", "ToolsButton" };
        var buttons = names.Select(name => window.FindName(name) as Button
            ?? throw new InvalidOperationException("Controle ausente: " + name)).ToArray();
        Attached.Add(window, new object());
        Wire(buttons[0], "Varredura Rápida", () => new QuickWindow(), window);
        Wire(buttons[1], "Quarentena", () => new QuarantineWindow(), window);
        Wire(buttons[2], "Ferramentas", () => new ToolsWindow(), window);
    }
    private static void Wire(Button button, string label, Func<Window> create, Window owner)
    {
        button.Content = label;
        button.IsEnabled = true;
        button.Click += (_, _) => { var w = create(); w.Owner = owner; w.ShowDialog(); };
    }
}
