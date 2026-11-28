using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using OlympusGuard.App.Services;
namespace OlympusGuard.App;
public partial class MainWindow : Window
{
 readonly SystemMetrics metrics=new(); readonly DispatcherTimer metricTimer=new(),defenderTimer=new(); readonly MediaPlayer player=new();
 UserConfig config=new(); Dictionary<string,string> lang=new(); bool ready,checking,closing,audioOpened;
 string T(string key,string fallback)=>lang.TryGetValue(key,out var s)?s:fallback;
 public MainWindow(){InitializeComponent();Loaded+=Start;Closed+=Stop;}
 async void Start(object sender,RoutedEventArgs e)
 {
  if(ready)return; string? configIssue=null;
  try{config=LocalData.LoadConfig();lang=LocalData.LoadLanguage();}catch(Exception ex){configIssue="Configuração/idioma: "+ex.Message;}
  CentralButton.Content=CentralTitle.Text=T("central","Central de Segurança");SettingsButton.Content=SettingsTitle.Text=T("settings","Configurações");
  void Soon(System.Windows.Controls.Button b,string k,string fallback)=>b.Content=new System.Windows.Controls.TextBlock{Text=T(k,fallback)+"\n"+T("soon","Em breve"),TextAlignment=TextAlignment.Center};
  Soon(QuickButton,"quick","Varredura Rápida");Soon(FullButton,"full","Varredura Completa");Soon(QuarantineButton,"quarantine","Quarentena");Soon(ToolsButton,"tools","Ferramentas");Soon(GamesButton,"games","Jogos");
  CpuLabel.Text=T("cpu","CPU");RamLabel.Text=T("ram","RAM");DiskLabel.Text=T("disk","Disco do Windows");VolumeLabel.Text=T("volume","Volume da música");VolumeSlider.Value=config.MusicVolume;
  player.Volume=config.MusicVolume;player.MediaOpened+=(_,_)=>{audioOpened=true;if(config.MusicEnabled&&!closing)player.Play();};player.MediaEnded+=(_,_)=>{if(config.MusicEnabled&&!closing){player.Position=TimeSpan.Zero;player.Play();}};player.MediaFailed+=(_,_)=>{config.MusicEnabled=false;audioOpened=false;UpdateMusicLabel();SettingsStatus.Text="Áudio indisponível.";Save();};
  try{player.Open(new Uri(Path.Combine(AppContext.BaseDirectory,"Assets","Audio","seikilos.wav"),UriKind.Absolute));}catch(Exception ex){config.MusicEnabled=false;SettingsStatus.Text="Áudio: "+ex.Message;}
  ready=true;UpdateMusicLabel();if(configIssue!=null)SettingsStatus.Text=configIssue;
  metricTimer.Interval=TimeSpan.FromSeconds(config.MetricIntervalSeconds);metricTimer.Tick+=(_,_)=>RefreshMetrics();RefreshMetrics();metricTimer.Start();
  defenderTimer.Interval=TimeSpan.FromSeconds(config.DefenderIntervalSeconds);defenderTimer.Tick+=async (_,_)=>await RefreshDefender();defenderTimer.Start();
  DataStatus.Text="Inicializando banco local…";try{await Task.Run(LocalData.InitializeDatabase);if(!closing)DataStatus.Text=T("databaseReady","Banco local inicializado")+" • "+LocalData.DatabasePath;}catch(Exception ex){if(!closing)DataStatus.Text=T("databaseError","Falha no banco local")+": "+ex.Message;}
  if(!closing)await RefreshDefender();
 }
 void RefreshMetrics(){CpuGauge.Value=metrics.Cpu();RamGauge.Value=SystemMetrics.Ram();DiskGauge.Value=SystemMetrics.Disk();}
 async Task RefreshDefender(){if(checking||closing)return;checking=true;ProtectionText.Text=T("checking","Verificando Microsoft Defender…");ProtectionText.Foreground=Brushes.LightBlue;var pending=Task.Run(DefenderStatus.Read);try{var s=await pending.WaitAsync(TimeSpan.FromSeconds(10));if(closing)return;ProtectionText.Text=s switch{ProtectionState.Verified=>T("verified","Proteção verificada"),ProtectionState.NotConfirmed=>T("unverified","Proteção não confirmada"),_=>T("unknown","Não foi possível verificar o Defender")};ProtectionText.Foreground=s==ProtectionState.Verified?Brushes.LightGreen:Brushes.Gold;LastCheck.Text="Consulta: "+DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");}catch{if(!closing){ProtectionText.Text=T("unknown","Não foi possível verificar o Defender");ProtectionText.Foreground=Brushes.Gold;LastCheck.Text="Consulta sem resposta: "+DateTime.Now.ToString("HH:mm:ss");}}finally{try{await pending;}catch{/* The failed query was already reported above. */}finally{checking=false;}}}
 void ShowCentral(object sender,RoutedEventArgs e){CentralPanel.Visibility=Visibility.Visible;SettingsPanel.Visibility=Visibility.Collapsed;}
 void ShowSettings(object sender,RoutedEventArgs e){CentralPanel.Visibility=Visibility.Collapsed;SettingsPanel.Visibility=Visibility.Visible;}
 void ToggleMusic(object sender,RoutedEventArgs e){if(!ready)return;config.MusicEnabled=!config.MusicEnabled;if(config.MusicEnabled){if(audioOpened)player.Play();else{try{player.Open(new Uri(Path.Combine(AppContext.BaseDirectory,"Assets","Audio","seikilos.wav"),UriKind.Absolute));}catch{config.MusicEnabled=false;SettingsStatus.Text="Áudio indisponível.";}}}else player.Pause();UpdateMusicLabel();Save();}
 void VolumeChanged(object sender,RoutedPropertyChangedEventArgs<double> e){if(!ready)return;config.MusicVolume=e.NewValue;player.Volume=e.NewValue;Save();}
 void UpdateMusicLabel()=>MusicButton.Content=config.MusicEnabled?T("musicOn","Música: ligada"):T("musicOff","Música: desligada");
 void Save(){try{LocalData.SaveConfig(config);}catch(Exception ex){SettingsStatus.Text="Não foi possível salvar: "+ex.Message;}}
 void Stop(object? sender,EventArgs e){closing=true;metricTimer.Stop();defenderTimer.Stop();player.Close();}
}
