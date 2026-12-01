using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NAudio.Wave;

namespace BirdNETGoControl
{
    public partial class SettingsWindow : System.Windows.Window
    {
        private bool _loading = true;
        private bool _suppressLang = false;

        // VU-mètre (aperçu local)
        private WaveInEvent? _vuWaveIn;
        private System.Timers.Timer? _vuTimer;
        private volatile float _lastPeak;

        private sealed class ComboItem
        {
            public int Value { get; init; }
            public string Display { get; init; } = "";
            public override string ToString() => Display;
        }

        public SettingsWindow()
        {
            InitializeComponent();
            var s = AppSettings.Current;

            ChkStartup.IsChecked = s.LaunchAtStartup;
            ChkAutoStart.IsChecked = s.AutoStartServer;
            ChkMinimize.IsChecked = s.MinimizeToTrayOnLaunch;
            ChkAutoRestart.IsChecked = s.AutoRestartOnCrash;
            ChkStopOnExit.IsChecked = s.StopServerOnExit;
            ChkNightly.IsChecked = s.AllowNightlyUpdates;
            ChkBalloon.IsChecked = s.ShowBalloonNotifications;
            TxtPort.Text = s.ServerPort.ToString();
            TxtLocation.Text = s.LastLocationQuery;

            int? enginePort = PortHelper.GetEnginePort();
            if (enginePort.HasValue)
            {
                TxtPort.Text = enginePort.Value.ToString();
                TxtLblPort.Text = Loc.T("LblPort") + " — " + Loc.T("PortFromEngine");
            }

            FillLanguageCombo(s.Language);
            FillNumericCombos(s);
            ApplyLanguage();
            LoadMicrophones();
            StartVuMeterPreview();

            Closing += (_, _) => StopVuMeter();

            _loading = false;
        }

        // ==================== MICROPHONE ====================
        private void LoadMicrophones()
        {
            try
            {
                CmbMicrophones.Items.Clear();
                CmbMicrophones.Items.Add(new ComboItem { Value = -1, Display = Loc.T("MicDefault") });

                int n = WaveIn.DeviceCount;
                for (int i = 0; i < n; i++)
                {
                    var caps = WaveIn.GetCapabilities(i);
                    CmbMicrophones.Items.Add(new ComboItem { Value = i, Display = caps.ProductName });
                }

                // Sélection mémorisée
                var s = AppSettings.Current;
                int wanted = s.SelectedMicDevice;
                bool found = false;
                foreach (var item in CmbMicrophones.Items)
                {
                    if (item is ComboItem ci && ci.Value == wanted && wanted >= 0)
                    {
                        CmbMicrophones.SelectedItem = ci;
                        found = true;
                        break;
                    }
                }
                if (!found)
                    CmbMicrophones.SelectedIndex = CmbMicrophones.Items.Count > 1 ? 1 : 0;
            }
            catch (Exception ex) { App.Log($"Erreur enum micros (settings) : {ex.Message}"); }
        }

        private void OnReloadMics(object sender, RoutedEventArgs e) => LoadMicrophones();

        private void OnMicChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            if (CmbMicrophones.SelectedItem is not ComboItem item) return;

            if (item.Value < 0) { StopVuMeter(); return; }
            StartVuMeterPreview(item.Value);
        }

        private void StartVuMeterPreview(int deviceNumber = -1)
        {
            StopVuMeter();
            try
            {
                int dev = deviceNumber;
                if (dev < 0 && CmbMicrophones.SelectedItem is ComboItem ci) dev = ci.Value;
                if (dev < 0) return;

                _vuWaveIn = new WaveInEvent
                {
                    DeviceNumber = dev,
                    WaveFormat = new WaveFormat(16000, 1),
                    BufferMilliseconds = 100
                };
                _vuWaveIn.DataAvailable += OnVuData;
                _vuWaveIn.StartRecording();

                _vuTimer = new System.Timers.Timer(80);
                _vuTimer.Elapsed += (_, _) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        VuMeter.Value = Math.Min(100, _lastPeak * 140);
                    });
                };
                _vuTimer.Start();
                TxtVuStatus.Text = Loc.T("VuActive");
            }
            catch (Exception ex)
            {
                App.Log($"Erreur VU (settings) : {ex.Message}");
                TxtVuStatus.Text = Loc.T("VuError");
            }
        }

        private void OnVuData(object? sender, WaveInEventArgs e)
        {
            float peak = 0;
            for (int i = 0; i + 1 < e.BytesRecorded; i += 2)
            {
                short s = BitConverter.ToInt16(e.Buffer, i);
                float v = Math.Abs(s / 32768f);
                if (v > peak) peak = v;
            }
            _lastPeak = peak;
        }

        private void StopVuMeter()
        {
            try
            {
                _vuTimer?.Stop();
                _vuTimer?.Dispose();
                _vuTimer = null;
                if (_vuWaveIn != null)
                {
                    _vuWaveIn.DataAvailable -= OnVuData;
                    _vuWaveIn.StopRecording();
                    _vuWaveIn.Dispose();
                    _vuWaveIn = null;
                }
                _lastPeak = 0;
                if (VuMeter != null) VuMeter.Value = 0;
            }
            catch { }
        }

        // ==================== LOCALISATION ====================
        private async void BtnLocate_Click(object sender, RoutedEventArgs e)
        {
            string query = TxtLocation.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(query)) return;

            BtnLocate.IsEnabled = false;
            TxtLocStatus.Text = Loc.T("LocSearching");

            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "BirdNET-Go-Control/1.0 (https://github.com/timeobonnin-prog/Installation-automatique-de-Birdnet-go)");

                string url = $"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(query)}&format=json&limit=1";
                string json = await http.GetStringAsync(url);

                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var arr = doc.RootElement;
                if (arr.GetArrayLength() == 0)
                {
                    TxtLocStatus.Text = Loc.T("LocNotFound");
                    return;
                }

                var first = arr[0];
                double lat = double.Parse(first.GetProperty("lat").GetString() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                double lon = double.Parse(first.GetProperty("lon").GetString() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                string displayName = first.TryGetProperty("display_name", out var dn) ? (dn.GetString() ?? query) : query;

                string? cfgPath = FindConfigYaml();
                if (cfgPath == null)
                {
                    TxtLocStatus.Text = Loc.T("LocNoConfig");
                    return;
                }

                string yaml = File.ReadAllText(cfgPath);
                yaml = UpdateYamlPathInText(yaml, "birdnet.latitude", lat.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture));
                yaml = UpdateYamlPathInText(yaml, "birdnet.longitude", lon.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture));
                File.WriteAllText(cfgPath, yaml);

                // mémoriser
                var s = AppSettings.Current;
                s.LastLocationQuery = query;
                s.LastLatitude = lat;
                s.LastLongitude = lon;
                s.Save();

                TxtLocStatus.Text = string.Format(Loc.T("LocSaved"), displayName, lat, lon);
            }
            catch (Exception ex)
            {
                TxtLocStatus.Text = string.Format(Loc.T("LocError"), ex.Message);
            }
            finally
            {
                BtnLocate.IsEnabled = true;
            }
        }

        private static string? FindConfigYaml()
        {
            string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            var candidates = new[]
            {
                Path.Combine(installDir, "config.yaml"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "birdnet-go", "config.yaml")
            };
            foreach (var c in candidates)
                if (File.Exists(c)) return c;
            return null;
        }

        private static string UpdateYamlPathInText(string yaml, string dottedPath, string rawValue)
        {
            var parts = dottedPath.Split('.');
            var lines = yaml.Replace("\r\n", "\n").Split('\n').ToList();

            int currentIdx = -1;
            int currentIndent = -1;

            for (int p = 0; p < parts.Length; p++)
            {
                int searchStart = currentIdx < 0 ? 0 : currentIdx + 1;
                int found = -1;
                int foundIndent = -1;

                for (int i = searchStart; i < lines.Count; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var trimmed = line.TrimStart();
                    if (trimmed.StartsWith("#")) continue;
                    int indent = line.Length - trimmed.Length;

                    if (currentIndent >= 0 && indent <= currentIndent) break;
                    if (trimmed.StartsWith(parts[p] + ":"))
                    {
                        found = i;
                        foundIndent = indent;
                        break;
                    }
                }

                if (found < 0)
                {
                    int insertAt = currentIdx >= 0 ? currentIdx + 1 : lines.Count;
                    int baseIndent = currentIndent < 0 ? 0 : currentIndent + 2;
                    for (int pp = p; pp < parts.Length; pp++)
                    {
                        string indentStr = new string(' ', baseIndent + (pp - p) * 2);
                        string suffix = pp == parts.Length - 1 ? ": " + rawValue : ":";
                        lines.Insert(insertAt++, indentStr + parts[pp] + suffix);
                    }
                    return string.Join("\n", lines);
                }

                currentIdx = found;
                currentIndent = foundIndent;

                if (p == parts.Length - 1)
                {
                    var originalLine = lines[found];
