using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace OlympusGuard.App.Build4
{
    public static class MusicPresets
    {
        public const double Low=0.12;
        public const double High=0.25;
        public static double Next(double current)=>current>=High-0.000001?Low:High;
        public static string Label(double current)=>Math.Abs(current-Low)<0.000001?"Volume baixo (12%)":
            Math.Abs(current-High)<0.000001?"Volume alto (25%)":$"Volume atual ({current:P0}) — alternar";
    }
}
namespace OlympusGuard.App
{
    public partial class MainWindow
    {
        private bool build4SettingsAttached;
        public void AttachBuild4Settings()
        {
            if(build4SettingsAttached)return;
            if(SettingsPanel.Content is not StackPanel panel)throw new InvalidOperationException("Painel de configurações ausente.");
            var music=new Button{Name="Build4MusicToggle",Style=SettingsButton.Style};
            var volume=new Button{Name="Build4VolumeToggle",Style=SettingsButton.Style};
            music.SetBinding(ContentControl.ContentProperty,new Binding(nameof(ContentControl.Content)){Source=MusicButton,Mode=BindingMode.OneWay});
            music.Click+=(_,_)=>ToggleMusic(MusicButton,new RoutedEventArgs(Button.ClickEvent,MusicButton));
            void UpdateVolumeLabel()=>volume.Content=Build4.MusicPresets.Label(VolumeSlider.Value);
            volume.Click+=(_,_)=>{
                if(!ready)return;
                // Existing slider handler changes the original player's volume and persists config.json.
                VolumeSlider.Value=Build4.MusicPresets.Next(VolumeSlider.Value);
            };
            VolumeSlider.ValueChanged+=(_,_)=>UpdateVolumeLabel();
            UpdateVolumeLabel();
            // Preserve the original controls and handler; hide only the superseded slider UI.
            VolumeSlider.Visibility=Visibility.Collapsed;
            VolumeLabel.Visibility=Visibility.Collapsed;
            var i=panel.Children.IndexOf(VolumeSlider);
            panel.Children.Insert(i+1,music);panel.Children.Insert(i+2,volume);
            build4SettingsAttached=true;
        }
    }
}
