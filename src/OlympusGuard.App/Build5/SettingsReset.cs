using System.Windows;
using OlympusGuard.App.Services;

namespace OlympusGuard.App.Build5
{
    public static class SettingsReset
    {
        // Only the two authorized preferences are reset. Persist before changing live state.
        public static bool Apply(bool confirmed,UserConfig current,Action<UserConfig> persist)
        {
            if(!confirmed)return false;
            var updated=new UserConfig{Language=current.Language,MetricIntervalSeconds=current.MetricIntervalSeconds,
                DefenderIntervalSeconds=current.DefenderIntervalSeconds,MusicEnabled=true,MusicVolume=0.12};
            persist(updated);
            current.MusicEnabled=updated.MusicEnabled;current.MusicVolume=updated.MusicVolume;
            return true;
        }
    }
}
namespace OlympusGuard.App
{
    public partial class MainWindow
    {
        public bool RestoreBuild5Preferences(bool confirmed)
        {
            if(!confirmed)return false;
            if(!ready||closing)throw new InvalidOperationException("Configurações ainda indisponíveis.");
            if(!Build5.SettingsReset.Apply(true,config,LocalData.SaveConfig))return false;
            // Keep original player and settings bindings, avoid a second write via slider.
            ready=false;
            try{VolumeSlider.Value=config.MusicVolume;player.Volume=config.MusicVolume;}
            finally{ready=true;}
            try
            {
                if(audioOpened)player.Play();
                else player.Open(new Uri(System.IO.Path.Combine(AppContext.BaseDirectory,"Assets","Audio","seikilos.wav"),UriKind.Absolute));
                UpdateMusicLabel();
            }
            catch(Exception ex)
            {
                // Preference was saved; do not claim audible playback.
                SettingsStatus.Text="Preferência salva; áudio indisponível: "+ex.Message;
                UpdateMusicLabel();
            }
            return true;
        }
    }
}
