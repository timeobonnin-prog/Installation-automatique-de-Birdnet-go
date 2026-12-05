using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BirdNETGoControl
{
    // Convertisseur personnalisé qui remplace NaN/Infinity par 0.0 lors de l'écriture
    public class SafeDoubleConverter : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => reader.GetDouble();

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                writer.WriteNumberValue(0.0);
            else
                writer.WriteNumberValue(value);
        }
    }

    public class AppSettings
    {
        public string Language { get; set; } = "auto";
        public bool LaunchAtStartup { get; set; } = false;
        public bool AutoStartServer { get; set; } = true;
        public bool MinimizeToTrayOnLaunch { get; set; } = false;
        public bool AutoRestartOnCrash { get; set; } = true;
        public int MaxRestartAttempts { get; set; } = 3;
        public int RestartDelaySeconds { get; set; } = 2;
        public bool StopServerOnExit { get; set; } = true;
        public int UpdateCheckIntervalHours { get; set; } = 24;
        public bool AllowNightlyUpdates { get; set; } = false;
        public int ServerPort { get; set; } = 8080;
        public bool ShowBalloonNotifications { get; set; } = true;
        public int PurgeLogsOlderThanDays { get; set; } = 30;
        public bool VerifyUpdateHash { get; set; } = true;
        public bool RememberWindowPos { get; set; } = true;
        public double? WinLeft { get; set; } = null;
        public double? WinTop { get; set; } = null;
        public bool HotkeyEnabled { get; set; } = true;
        public int HotkeyModifiers { get; set; } = 3;
        public int HotkeyVk { get; set; } = 0x42;
        public string EngineApiBase { get; set; } = "";

        // Micro + Localisation avec convertisseur sécurisé
        public int SelectedMicDevice { get; set; } = -1;
        public string SelectedMicName { get; set; } = "";
        public string LastLocationQuery { get; set; } = "";

        [JsonConverter(typeof(SafeDoubleConverter))]
        public double? LastLatitude { get; set; } = null;

        [JsonConverter(typeof(SafeDoubleConverter))]
        public double? LastLongitude { get; set; } = null;

        private static AppSettings _current;
        public static AppSettings Current => _current ??= Load();
        public static AppSettings Reload() { _current = Load(); return _current; }

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "BirdNETGoControl", "settings.json");

        private static readonly JsonSerializerOptions SafeOptions = new()
        {
            WriteIndented = true,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals |
                             JsonNumberHandling.ReadAsString
        };

        public static AppSettings Load()
        {
            AppSettings inst;
            try
            {
                if (!File.Exists(SettingsPath))
                    return CreateDefault();

                var json = File.ReadAllText(SettingsPath);
                inst = JsonSerializer.Deserialize<AppSettings>(json, SafeOptions) ?? CreateDefault();

                // Nettoyer les valeurs NaN/Infinity après lecture
                if (inst.LastLatitude.HasValue && !IsValidCoordinate(inst.LastLatitude.Value))
                    inst.LastLatitude = null;
                if (inst.LastLongitude.HasValue && !IsValidCoordinate(inst.LastLongitude.Value))
                    inst.LastLongitude = null;
            }
            catch (Exception ex)
            {
                App.Log($"Erreur chargement réglages : {ex.Message}. Fichier corrompu recréé.");
                inst = CreateDefault();
            }

            inst.ApplyInstallPortOverride();
            return inst;
        }

        private static AppSettings CreateDefault()
        {
            var s = new AppSettings();
            s.Save(); // Écrire immédiatement un fichier propre
            return s;
        }

        private static bool IsValidCoordinate(double val)
            => !double.IsNaN(val) && !double.IsInfinity(val) && Math.Abs(val) < 1e6;

        private void ApplyInstallPortOverride()
        {
            try
            {
                var f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PORT_OVERRIDE.txt");
                if (!File.Exists(f)) return;
                if (int.TryParse(File.ReadAllText(f).Trim(), out int p) && p >= 1 && p <= 65535)
                {
                    ServerPort = p;
                    PortHelper.TrySetEnginePort(p);
                }
                File.Delete(f);
                Save();
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                // Validation finale avant écriture
                if (LastLatitude.HasValue && !IsValidCoordinate(LastLatitude.Value))
                    LastLatitude = null;
                if (LastLongitude.HasValue && !IsValidCoordinate(LastLongitude.Value))
                    LastLongitude = null;

                var dir = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                // Écriture atomique : écrire dans un tmp puis renommer
                var tmpPath = SettingsPath + ".tmp";
                File.WriteAllText(tmpPath, JsonSerializer.Serialize(this, SafeOptions));
                File.Move(tmpPath, SettingsPath, overwrite: true);
            }
            catch (Exception ex)
            {
                App.Log($"Erreur sauvegarde réglages : {ex.Message}");
            }
            ApplyStartupRegistration();
        }

        private void ApplyStartupRegistration()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (key == null) return;
                if (LaunchAtStartup)
                {
                    string exe = Environment.ProcessPath ?? "";
                    if (!string.IsNullOrEmpty(exe)) key.SetValue("BirdNETGoControl", $"\"{exe}\"");
                }
                else
                {
                    key.DeleteValue("BirdNETGoControl", false);
                }
            }
            catch (Exception ex) { App.Log($"Erreur registre démarrage : {ex.Message}"); }
        }
    }
}
