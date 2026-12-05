using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NAudio.Wave;

namespace BirdNETGoControl
{
    public partial class SettingsWindow : Window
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
            catch (Exception ex)
            {
                App.Log($"Erreur enum micros (settings) : {ex.Message}");
            }
        }

        private void OnReloadMics(object sender, RoutedEventArgs e) => LoadMicrophones();

        private void OnMicChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            if (CmbMicrophones.SelectedItem is not ComboItem item) return;
            if (item.Value < 0)
            {
                StopVuMeter();
                return;
            }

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
                double lat = double.Parse(first.GetProperty("lat").GetString() ?? "0", CultureInfo.InvariantCulture);
                double lon = double.Parse(first.GetProperty("lon").GetString() ?? "0", CultureInfo.InvariantCulture);
                string displayName = first.TryGetProperty("display_name", out var dn) ? (dn.GetString() ?? query) : query;

                string? cfgPath = FindConfigYaml();
                if (cfgPath == null)
                {
                    TxtLocStatus.Text = Loc.T("LocNoConfig");
                    return;
                }

                string yaml = File.ReadAllText(cfgPath);
                yaml = UpdateYamlPathInText(yaml, "birdnet.latitude", lat.ToString("0.######", CultureInfo.InvariantCulture));
                yaml = UpdateYamlPathInText(yaml, "birdnet.longitude", lon.ToString("0.######", CultureInfo.InvariantCulture));
                File.WriteAllText(cfgPath, yaml);

                // Mémoriser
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

        /// <summary>
        /// Met à jour une valeur dans un fichier YAML texte en respectant l'indentation
        /// et en échappant correctement les caractères spéciaux pour éviter de corrompre le fichier.
        /// </summary>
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
                        string safeVal = pp == parts.Length - 1 ? EscapeYamlValue(rawValue) : "";
                        string suffix = pp == parts.Length - 1 ? ": " + safeVal : ":";
                        lines.Insert(insertAt++, indentStr + parts[pp] + suffix);
                    }

                    return string.Join("\n", lines);
                }

                currentIdx = found;
                currentIndent = foundIndent;

                if (p == parts.Length - 1)
                {
                    var originalLine = lines[found];
                    string comment = "";
                    var colonIdx = originalLine.IndexOf(':');
                    if (colonIdx >= 0)
                    {
                        var afterColon = originalLine.Substring(colonIdx + 1);
                        var hashIdx = afterColon.IndexOf('#');
                        if (hashIdx >= 0) comment = " " + afterColon.Substring(hashIdx);
                    }

                    // CORRECTION : Échappement sécurisé de la valeur avant écriture
                    lines[found] = new string(' ', foundIndent) + parts[p] + ": " + EscapeYamlValue(rawValue) + comment;
                }
            }

            return string.Join("\n", lines);
        }

        /// <summary>
        /// Échappe une valeur brute pour qu'elle soit valide en YAML.
        /// Entoure de guillemets doubles si la valeur contient des caractères sensibles (: # ' " {} [] etc.).
        /// </summary>
        private static string EscapeYamlValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return "\"\"";

            bool needsQuotes = value.Contains(":") || value.Contains("#") ||
                               value.Contains("'") || value.Contains("\"") ||
                               value.Contains("{") || value.Contains("}") ||
                               value.Contains("[") || value.Contains("]") ||
                               value.StartsWith("- ") || value.StartsWith("? ") ||
                               value.StartsWith("&") || value.StartsWith("*") ||
                               value.StartsWith("!") || value.StartsWith("|") ||
                               value.StartsWith(">") || value.StartsWith("%") ||
                               value.StartsWith("@") || value.StartsWith("`");

            if (needsQuotes)
            {
                // On échappe les backslashes puis les guillemets doubles existants
                return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            }

            return value;
        }

        // ==================== RESTE (inchangé) ====================
        private void FillLanguageCombo(string selected)
        {
            var tpl = (DataTemplate)FindResource("LangFull");
            CmbLanguage.Items.Clear();
            CmbLanguage.Items.Add(new ComboBoxItem { Content = AutoItem(), Tag = "auto", ContentTemplate = tpl });

            foreach (var code in Loc.Codes)
                CmbLanguage.Items.Add(new ComboBoxItem { Content = Loc.Item(code), Tag = code, ContentTemplate = tpl });

            foreach (ComboBoxItem it in CmbLanguage.Items)
                if ((it.Tag?.ToString() ?? "") == selected)
                {
                    CmbLanguage.SelectedItem = it;
                    break;
                }

            if (CmbLanguage.SelectedItem == null) CmbLanguage.SelectedIndex = 0;
        }

        private static LangItem AutoItem() => new LangItem
        {
            Code = "auto",
            Native = Loc.T("LangAuto"),
            English = "Auto",
            Flag = Flags.Get(Loc.Current)
        };

        private void FillNumericCombos(AppSettings s)
        {
            CmbUpdateFreq.Items.Clear();
            AddItem(CmbUpdateFreq, Loc.T("Never"), 0);
            AddItem(CmbUpdateFreq, "6 h", 6);
            AddItem(CmbUpdateFreq, "24 h", 24);
            AddItem(CmbUpdateFreq, "7 " + Loc.T("DaysShort"), 168);
            SelectByTag(CmbUpdateFreq, s.UpdateCheckIntervalHours);

            CmbPurge.Items.Clear();
            AddItem(CmbPurge, Loc.T("Never"), 0);
            AddItem(CmbPurge, "7 " + Loc.T("DaysShort"), 7);
            AddItem(CmbPurge, "30 " + Loc.T("DaysShort"), 30);
            AddItem(CmbPurge, "90 " + Loc.T("DaysShort"), 90);
            SelectByTag(CmbPurge, s.PurgeLogsOlderThanDays);

            SelectByTag(CmbAttempts, s.MaxRestartAttempts);
            SelectByTag(CmbDelay, s.RestartDelaySeconds);
        }

        private static void AddItem(ComboBox cmb, string text, int value)
            => cmb.Items.Add(new ComboBoxItem { Content = text, Tag = value.ToString() });

        private void ApplyLanguage()
        {
            Title = Loc.T("SettingsWindowTitle");
            TxtSettingsTitle.Text = Loc.T("SettingsTitle");
            TxtIntro.Text = Loc.T("SettingsIntro");
            TxtGrpLanguage.Text = Loc.T("GrpLanguage");
            TxtLblLanguage.Text = Loc.T("LblLanguage");
            TxtLangCount.Text = Loc.Codes.Length + " · BirdNET-Go";
            TxtGrpMic.Text = Loc.T("MicTitle");
            TxtLblMic.Text = Loc.T("MicLabel");
            TxtGrpLoc.Text = Loc.T("LocTitle");
            TxtLblLoc.Text = Loc.T("LocLabel");
            TxtGrpStartup.Text = Loc.T("GrpStartup");
            ChkStartup.Content = Loc.T("ChkStartup");
            ChkAutoStart.Content = Loc.T("ChkAutoStart");
            ChkMinimize.Content = Loc.T("ChkMinimize");
            TxtGrpServer.Text = Loc.T("GrpServer");
            ChkAutoRestart.Content = Loc.T("ChkAutoRestart");
            TxtLblAttempts.Text = Loc.T("LblAttempts");
            TxtLblDelay.Text = Loc.T("LblDelay");
            ChkStopOnExit.Content = Loc.T("ChkStopOnExit");
            TxtGrpUpdates.Text = Loc.T("GrpUpdates");
            TxtLblFreq.Text = Loc.T("LblFreq");
            ChkNightly.Content = Loc.T("ChkNightly");
            TxtGrpUi.Text = Loc.T("GrpUi");
            TxtLblPort.Text = Loc.T("LblPort");
            TxtLblPurge.Text = Loc.T("LblPurge");
            ChkBalloon.Content = Loc.T("ChkBalloon");
            TxtGrpDetection.Text = Loc.T("GrpDetection");
            TxtDetectionHint.Text = Loc.T("DetectionHint");
            BtnOpenEngineWeb.Content = Loc.T("BtnOpenEngineWeb");
            BtnCancel.Content = Loc.T("BtnCancel");
            BtnSave.Content = Loc.T("BtnSave");

            if (TxtVuStatus.Text == "") TxtVuStatus.Text = Loc.T("VuIdle");
        }

        private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || _suppressLang) return;
            _suppressLang = true;
            try
            {
                string code = (CmbLanguage.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "auto";
                Loc.Init(code);
                ApplyLanguage();
                FillNumericCombos(AppSettings.Current);
                FillLanguageCombo(code);
            }
            finally { _suppressLang = false; }
        }

        private static void SelectByTag(ComboBox cmb, int value)
        {
            foreach (ComboBoxItem item in cmb.Items)
                if (item.Tag?.ToString() == value.ToString())
                {
                    cmb.SelectedItem = item;
                    return;
                }

            cmb.SelectedIndex = 0;
        }

        private static int ReadTag(ComboBox cmb, int fallback)
            => cmb.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int v) ? v : fallback;

        private void OnDrag(object sender, MouseButtonEventArgs e) => DragMove();

        private void OnOpenWeb(object sender, RoutedEventArgs e)
        {
            int port = int.TryParse(TxtPort.Text, out int p) ? p : 8080;
            Process.Start(new ProcessStartInfo($"http://localhost:{port}") { UseShellExecute = true });
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            Loc.Init(AppSettings.Current.Language);
            DialogResult = false;
            Close();
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtPort.Text, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show(Loc.T("PortInvalid"), Loc.T("SettingsWindowTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var s = AppSettings.Current;
            s.Language = (CmbLanguage.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "auto";
            s.LaunchAtStartup = ChkStartup.IsChecked == true;
            s.AutoStartServer = ChkAutoStart.IsChecked == true;
            s.MinimizeToTrayOnLaunch = ChkMinimize.IsChecked == true;
            s.AutoRestartOnCrash = ChkAutoRestart.IsChecked == true;
            s.MaxRestartAttempts = ReadTag(CmbAttempts, 3);
            s.RestartDelaySeconds = ReadTag(CmbDelay, 2);
            s.StopServerOnExit = ChkStopOnExit.IsChecked == true;
            s.UpdateCheckIntervalHours = ReadTag(CmbUpdateFreq, 24);
            s.AllowNightlyUpdates = ChkNightly.IsChecked == true;
            s.ServerPort = port;
            s.ShowBalloonNotifications = ChkBalloon.IsChecked == true;
            s.PurgeLogsOlderThanDays = ReadTag(CmbPurge, 30);

            // Mémoriser le micro
            if (CmbMicrophones.SelectedItem is ComboItem mic)
            {
                s.SelectedMicDevice = mic.Value;
                s.SelectedMicName = mic.Value >= 0 ? mic.Display : "";
            }

            PortHelper.TrySetEnginePort(port);
            s.Save();
            StopVuMeter();
            Loc.Init(s.Language);
            DialogResult = true;
            Close();
        }
    }
}
