using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Razer Viper V3 Pro Battery Tray")]
[assembly: AssemblyDescription("Color-coded Razer Viper V3 Pro battery status for the Windows tray")]
[assembly: AssemblyCompany("Razer Viper Battery Tray contributors")]
[assembly: AssemblyProduct("Razer Viper V3 Pro Battery Tray")]
[assembly: AssemblyCopyright("Copyright © 2026 Razer Viper Battery Tray contributors")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace RazerViperBatteryTray
{
    internal static class Program
    {
        private const string MutexName = @"Local\RazerViperBatteryTray";

        [STAThread]
        private static void Main(string[] args)
        {
            string outputPath;
            if (TryGetCommandPath(args, "--self-test", out outputPath))
            {
                bool passed = BatteryReader.RunSelfTest() && TrayIconFactory.RunColorSelfTest();
                FileOutput.Write(
                    outputPath,
                    "{\"passed\":" + (passed ? "true" : "false") +
                    ",\"refreshIntervalMinutes\":" + AppConfiguration.RefreshIntervalMinutes.ToString(CultureInfo.InvariantCulture) + "}");
                Environment.ExitCode = passed ? 0 : 1;
                return;
            }

            if (TryGetCommandPath(args, "--once", out outputPath))
            {
                BatteryReading reading = BatteryReader.ReadLatest();
                FileOutput.Write(outputPath, reading.ToJson());
                Environment.ExitCode = reading.Found ? 0 : 2;
                return;
            }

            if (TryGetCommandPath(args, "--icon-preview", out outputPath))
            {
                BatteryReading reading = BatteryReader.ReadLatest();
                FileOutput.WriteIconPreview(outputPath, reading);
                Environment.ExitCode = reading.Found ? 0 : 2;
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApplicationContext());
            }
        }

        private static bool TryGetCommandPath(string[] args, string command, out string outputPath)
        {
            outputPath = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], command, StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                    {
                        Environment.ExitCode = 64;
                        return false;
                    }

                    outputPath = args[i + 1];
                    return true;
                }
            }

            return false;
        }
    }

    internal static class AppConfiguration
    {
        internal const int RefreshIntervalMinutes = 10;
        internal const int RefreshIntervalMilliseconds = RefreshIntervalMinutes * 60 * 1000;
        internal const int SynapseStartupRetryMilliseconds = 30 * 1000;
    }

    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "RazerViperBatteryTray";
        private readonly NotifyIcon notifyIcon;
        private readonly System.Windows.Forms.Timer timer;
        private readonly System.Windows.Forms.Timer synapseStartupRetryTimer;
        private readonly ToolStripMenuItem readingItem;
        private readonly ToolStripMenuItem updatedItem;
        private readonly ToolStripMenuItem startupItem;
        private readonly ToolStripMenuItem refreshItem;
        private readonly ToolStripMenuItem exitItem;
        private readonly ToolStripMenuItem languageItem;
        private readonly ToolStripMenuItem japaneseItem;
        private readonly ToolStripMenuItem englishItem;
        private Icon currentIcon;
        private int? previousLevel;
        private string languageCode;

        internal TrayApplicationContext()
        {
            languageCode = LanguageSettings.Load();
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Yu Gothic UI", 11f, FontStyle.Regular, GraphicsUnit.Point);
            ToolStripMenuItem deviceItem = new ToolStripMenuItem("Razer Viper V3 Pro");
            deviceItem.Enabled = false;
            deviceItem.Font = new Font(deviceItem.Font, FontStyle.Bold);

            readingItem = new ToolStripMenuItem();
            readingItem.Enabled = false;
            updatedItem = new ToolStripMenuItem();
            updatedItem.Enabled = false;

            refreshItem = new ToolStripMenuItem();
            refreshItem.Image = MenuImages.Create(MenuGlyph.Refresh, Color.FromArgb(0, 180, 120));
            refreshItem.Click += delegate { RefreshReading(true, true); };

            startupItem = new ToolStripMenuItem();
            startupItem.Image = MenuImages.Create(MenuGlyph.Power, Color.FromArgb(30, 150, 230));
            startupItem.CheckOnClick = true;
            startupItem.Checked = IsStartupEnabled();
            startupItem.Click += delegate { SetStartupEnabled(startupItem.Checked); };

            languageItem = new ToolStripMenuItem();
            japaneseItem = new ToolStripMenuItem("日本語");
            englishItem = new ToolStripMenuItem("English");
            japaneseItem.Click += delegate { SetLanguage("ja"); };
            englishItem.Click += delegate { SetLanguage("en"); };
            languageItem.DropDownItems.Add(japaneseItem);
            languageItem.DropDownItems.Add(englishItem);

            exitItem = new ToolStripMenuItem();
            exitItem.Image = MenuImages.Create(MenuGlyph.Exit, Color.FromArgb(225, 75, 75));
            exitItem.Click += delegate { ExitApplication(); };

            menu.Items.Add(deviceItem);
            menu.Items.Add(readingItem);
            menu.Items.Add(updatedItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(refreshItem);
            menu.Items.Add(startupItem);
            menu.Items.Add(languageItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            notifyIcon = new NotifyIcon();
            notifyIcon.ContextMenuStrip = menu;
            ApplyLanguage();
            currentIcon = TrayIconFactory.Create(null, false, true);
            notifyIcon.Icon = currentIcon;
            notifyIcon.Visible = true;
            notifyIcon.DoubleClick += delegate { RefreshReading(true, true); };

            timer = new System.Windows.Forms.Timer();
            timer.Interval = AppConfiguration.RefreshIntervalMilliseconds;
            timer.Tick += delegate { RefreshReading(false, true); };
            timer.Start();

            synapseStartupRetryTimer = new System.Windows.Forms.Timer();
            synapseStartupRetryTimer.Interval = AppConfiguration.SynapseStartupRetryMilliseconds;
            synapseStartupRetryTimer.Tick += delegate
            {
                synapseStartupRetryTimer.Stop();
                RefreshReading(false, false);
            };

            RefreshReading(false, true);
        }

        private void RefreshReading(bool showBalloon, bool allowSynapseStartupRetry)
        {
            try
            {
                BatteryReading reading = BatteryReader.ReadLatest();
                bool stale = reading.Found && reading.Timestamp.HasValue &&
                    DateTime.Now.Subtract(reading.Timestamp.Value).TotalMinutes >= 15;
                bool disconnected = reading.DevicePresent.HasValue && !reading.DevicePresent.Value;
                bool needsSynapse = reading.DevicePresent == true && (!reading.Found || stale);
                bool synapseRunning = SynapseLauncher.IsRunning();
                bool synapseStarting = false;
                if (needsSynapse && !synapseRunning)
                {
                    synapseStarting = SynapseLauncher.TryStart();
                    synapseRunning = synapseStarting;
                }
                if (allowSynapseStartupRetry && needsSynapse && synapseRunning)
                {
                    synapseStartupRetryTimer.Stop();
                    synapseStartupRetryTimer.Start();
                }

                Icon nextIcon = TrayIconFactory.Create(reading.Found ? (int?)reading.Level : null, reading.IsCharging, !reading.Found);
                notifyIcon.Icon = nextIcon;
                Icon oldIcon = currentIcon;
                currentIcon = nextIcon;
                if (oldIcon != null)
                {
                    oldIcon.Dispose();
                }

                if (!reading.Found)
                {
                    readingItem.Text = L("バッテリー: 未取得", "Battery: unavailable");
                    updatedItem.Text = synapseStarting ? L("Razer Synapseを起動中", "Starting Razer Synapse") :
                        needsSynapse && !synapseRunning ? L("Razer Synapseが停止中", "Razer Synapse is not running") :
                        L("Razer Synapseの認識待ち", "Waiting for Razer Synapse");
                    notifyIcon.Text = L("Viper V3 Pro: 未取得", "Viper V3 Pro: unavailable");
                }
                else
                {
                    string state = disconnected ? L("未接続", "Disconnected") : reading.IsCharging ? L("充電中", "Charging") :
                        synapseStarting ? L("Synapse起動中", "Starting Synapse") :
                        stale && !synapseRunning ? L("Synapse停止", "Synapse stopped") :
                        reading.DevicePresent == true ? L("接続中", "Connected") : L("使用中", "In use");
                    readingItem.Text = string.Format(CultureInfo.InvariantCulture, L("バッテリー: {0}%（{1}）", "Battery: {0}% ({1})"), reading.Level, state);
                    string timeText = reading.Timestamp.HasValue ? reading.Timestamp.Value.ToString("MM/dd HH:mm:ss", GetDisplayCulture()) : L("不明", "Unknown");
                    updatedItem.Text = L("最終取得: ", "Last reading: ") + timeText;
                    notifyIcon.Text = Truncate(string.Format(CultureInfo.InvariantCulture, "Viper V3 Pro: {0}% {1}", reading.Level, state), 63);

                    if (showBalloon)
                    {
                        notifyIcon.BalloonTipTitle = "Razer Viper V3 Pro";
                        notifyIcon.BalloonTipText = string.Format(
                            CultureInfo.InvariantCulture,
                            L("バッテリー {0}% / {1}\n最終取得 {2}", "Battery {0}% / {1}\nLast reading {2}"),
                            reading.Level,
                            state,
                            timeText);
                        notifyIcon.BalloonTipIcon = reading.Level < 20 ? ToolTipIcon.Warning : ToolTipIcon.Info;
                        notifyIcon.ShowBalloonTip(3500);
                    }

                    if (previousLevel.HasValue && previousLevel.Value >= 20 && reading.Level < 20)
                    {
                        notifyIcon.BalloonTipTitle = L("Viper V3 Pro バッテリー低下", "Viper V3 Pro low battery");
                        notifyIcon.BalloonTipText = string.Format(CultureInfo.InvariantCulture, L("残量が {0}% になりました。", "Battery level is now {0}%."), reading.Level);
                        notifyIcon.BalloonTipIcon = ToolTipIcon.Warning;
                        notifyIcon.ShowBalloonTip(5000);
                    }
                    previousLevel = reading.Level;
                }

                FileOutput.WriteLastReading(reading.ToJson());
            }
            catch (Exception ex)
            {
                readingItem.Text = L("バッテリー: 読み取りエラー", "Battery: read error");
                notifyIcon.Text = L("Viper V3 Pro: 読み取りエラー", "Viper V3 Pro: read error");
                FileOutput.LogError(ex);
            }
        }

        private void ApplyLanguage()
        {
            readingItem.Text = L("バッテリー: 取得中...", "Battery: loading...");
            updatedItem.Text = L("最終取得: --", "Last reading: --");
            refreshItem.Text = L("今すぐ更新", "Refresh now");
            startupItem.Text = L("Windows起動時に開始", "Start with Windows");
            languageItem.Text = L("言語", "Language");
            exitItem.Text = L("終了", "Exit");
            japaneseItem.Checked = languageCode == "ja";
            englishItem.Checked = languageCode == "en";
            notifyIcon.Text = L("Viper V3 Pro: 取得中", "Viper V3 Pro: loading");
        }

        private void SetLanguage(string value)
        {
            languageCode = value == "ja" ? "ja" : "en";
            LanguageSettings.Save(languageCode);
            ApplyLanguage();
            RefreshReading(false, true);
        }

        private string L(string japanese, string english)
        {
            return languageCode == "ja" ? japanese : english;
        }

        private CultureInfo GetDisplayCulture()
        {
            return CultureInfo.GetCultureInfo(languageCode == "ja" ? "ja-JP" : "en-US");
        }

        private static string Truncate(string value, int maxLength)
        {
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }

        private static bool IsStartupEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
            {
                string value = key == null ? null : key.GetValue(RunValueName) as string;
                string expected = "\"" + Application.ExecutablePath + "\"";
                return string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static void SetStartupEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled)
                {
                    key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"", RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(RunValueName, false);
                }
            }
        }

        private void ExitApplication()
        {
            timer.Stop();
            synapseStartupRetryTimer.Stop();
            notifyIcon.Visible = false;
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            timer.Dispose();
            synapseStartupRetryTimer.Dispose();
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            if (currentIcon != null)
            {
                currentIcon.Dispose();
                currentIcon = null;
            }
            base.ExitThreadCore();
        }
    }

    internal static class SynapseLauncher
    {
        private const string Arguments = "--url-params=apps=synapse --launch-force-hidden=synapse --autoStart=1";

        internal static bool IsRunning()
        {
            Process[] processes = null;
            try
            {
                processes = Process.GetProcessesByName("RazerAppEngine");
                return processes.Length > 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (processes != null)
                {
                    foreach (Process process in processes)
                    {
                        process.Dispose();
                    }
                }
            }
        }

        internal static bool TryStart()
        {
            string executable = FindExecutable();
            if (string.IsNullOrEmpty(executable))
            {
                return false;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = Arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process process = Process.Start(startInfo))
                {
                }
                return true;
            }
            catch (Exception ex)
            {
                FileOutput.LogError(ex);
                return false;
            }
        }

        private static string FindExecutable()
        {
            string[] programFileRoots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetEnvironmentVariable("ProgramW6432"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
            foreach (string root in programFileRoots.Where(delegate(string path) { return !string.IsNullOrWhiteSpace(path); }).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string candidate = Path.Combine(root, "Razer", "RazerAppEngine", "RazerAppEngine.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            return null;
        }
    }

    internal static class LanguageSettings
    {
        private const string SettingsKey = @"Software\RazerViperBatteryTray";
        private const string LanguageValue = "Language";

        internal static string Load()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SettingsKey, false))
                {
                    string saved = key == null ? null : key.GetValue(LanguageValue) as string;
                    if (saved == "ja" || saved == "en")
                    {
                        return saved;
                    }
                }
            }
            catch
            {
            }

            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "ja" : "en";
        }

        internal static void Save(string value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKey))
            {
                key.SetValue(LanguageValue, value == "ja" ? "ja" : "en", RegistryValueKind.String);
            }
        }
    }

    internal sealed class BatteryReading
    {
        internal bool Found;
        internal int Level;
        internal string Status;
        internal DateTime? Timestamp;
        internal string SourceFile;
        internal bool? DevicePresent;

        internal bool IsCharging
        {
            get
            {
                if (string.IsNullOrEmpty(Status) || Status.IndexOf("NoCharge", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }
                return Status.IndexOf("charg", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        internal string ToJson()
        {
            string levelJson = Found ? Level.ToString(CultureInfo.InvariantCulture) : "null";
            string timestampJson = Timestamp.HasValue ? "\"" + Timestamp.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffK", CultureInfo.InvariantCulture) + "\"" : "null";
            string connectedJson = DevicePresent.HasValue ? (DevicePresent.Value ? "true" : "false") : "null";
            return "{" +
                "\"device\":\"Razer Viper V3 Pro\"," +
                "\"found\":" + (Found ? "true" : "false") + "," +
                "\"connected\":" + connectedJson + "," +
                "\"level\":" + levelJson + "," +
                "\"status\":\"" + JsonEscape(Status ?? string.Empty) + "\"," +
                "\"charging\":" + (IsCharging ? "true" : "false") + "," +
                "\"timestamp\":" + timestampJson + "," +
                "\"source\":\"" + JsonEscape(SourceFile ?? string.Empty) + "\"" +
                "}";
        }

        private static string JsonEscape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }
    }

    internal static class BatteryReader
    {
        private const int TailBytes = 4 * 1024 * 1024;
        private static readonly Regex TimestampRegex = new Regex(
            @"^\[(?<timestamp>\d{4}/\d{2}/\d{2} \d{2}:\d{2}:\d{2}\.\d{3})\]",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex StateRegex = new Regex(
            @"GET_BATTERY_STATE\s+\{[^}\r\n]*\""chargingStatus\"":\""(?<status>[^\""\r\n]+)\""[^}\r\n]*\""level\"":(?<level>\d{1,3})",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex EventRegex = new Regex(
            @"battery updating.*?mode\s*:\s*(?<status>[^,\r\n]+),\s*level\s*:\s*(?<level>\d{1,3})",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        internal static BatteryReading ReadLatest()
        {
            string logRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Razer", "RazerAppEngine", "User Data", "Logs");

            BatteryReading latest = new BatteryReading();
            latest.DevicePresent = DevicePresenceReader.IsPresent();
            if (!Directory.Exists(logRoot))
            {
                return latest;
            }

            FileInfo[] files;
            try
            {
                files = new DirectoryInfo(logRoot)
                    .GetFiles("products_192_mw*.log", SearchOption.TopDirectoryOnly)
                    .OrderByDescending(delegate(FileInfo file) { return file.LastWriteTimeUtc; })
                    .Take(8)
                    .ToArray();
            }
            catch
            {
                return latest;
            }

            foreach (FileInfo file in files)
            {
                try
                {
                    foreach (string line in ReadTailLines(file.FullName, TailBytes))
                    {
                        BatteryReading candidate;
                        if (!TryParseLine(line, file.Name, file.LastWriteTime, out candidate))
                        {
                            continue;
                        }

                        if (!latest.Found || CompareTimestamp(candidate, latest) > 0)
                        {
                            candidate.DevicePresent = latest.DevicePresent;
                            latest = candidate;
                        }
                    }
                }
                catch (IOException)
                {
                    // Synapse may rotate a log between enumeration and reading.
                }
                catch (UnauthorizedAccessException)
                {
                    // Keep looking at other product log files.
                }
            }

            return latest;
        }

        internal static bool TryParseLine(string line, string sourceFile, DateTime fallbackTimestamp, out BatteryReading reading)
        {
            reading = null;
            Match state = StateRegex.Match(line);
            if (!state.Success)
            {
                state = EventRegex.Match(line);
            }
            if (!state.Success)
            {
                return false;
            }

            int level;
            if (!int.TryParse(state.Groups["level"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out level) || level < 0 || level > 100)
            {
                return false;
            }

            DateTime timestamp = fallbackTimestamp;
            Match timestampMatch = TimestampRegex.Match(line);
            DateTime parsedTimestamp;
            if (timestampMatch.Success && DateTime.TryParseExact(
                timestampMatch.Groups["timestamp"].Value,
                "yyyy/MM/dd HH:mm:ss.fff",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out parsedTimestamp))
            {
                timestamp = parsedTimestamp;
            }

            reading = new BatteryReading
            {
                Found = true,
                Level = level,
                Status = state.Groups["status"].Value.Trim(),
                Timestamp = timestamp,
                SourceFile = sourceFile
            };
            return true;
        }

        internal static bool RunSelfTest()
        {
            DateTime fallback = new DateTime(2026, 1, 1);
            BatteryReading first;
            BatteryReading second;
            BatteryReading invalid;
            bool firstOk = TryParseLine(
                "[2026/07/17 23:35:50.348] info: [updateUI] GET_BATTERY_STATE {\"chargingStatus\":\"NoCharge_BatteryFull\",\"level\":92}",
                "fixture.log", fallback, out first);
            bool secondOk = TryParseLine(
                "[2026/07/17 23:35:50.349] info: battery updating BATTERY_CHANGE_EVENT mode : Charging, level: 18",
                "fixture.log", fallback, out second);
            bool invalidOk = TryParseLine(
                "[2026/07/17 23:35:50.349] info: GET_BATTERY_STATE {\"chargingStatus\":\"off\",\"level\":999}",
                "fixture.log", fallback, out invalid);

            return firstOk && first.Level == 92 && !first.IsCharging &&
                secondOk && second.Level == 18 && second.IsCharging &&
                !invalidOk && invalid == null;
        }

        private static int CompareTimestamp(BatteryReading left, BatteryReading right)
        {
            DateTime leftValue = left.Timestamp.HasValue ? left.Timestamp.Value : DateTime.MinValue;
            DateTime rightValue = right.Timestamp.HasValue ? right.Timestamp.Value : DateTime.MinValue;
            return DateTime.Compare(leftValue, rightValue);
        }

        private static IEnumerable<string> ReadTailLines(string path, int maximumBytes)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long start = Math.Max(0, stream.Length - maximumBytes);
                stream.Seek(start, SeekOrigin.Begin);

                if (start > 0)
                {
                    int current;
                    while ((current = stream.ReadByte()) >= 0 && current != '\n')
                    {
                    }
                }

                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true, 65536))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        yield return line;
                    }
                }
            }
        }
    }

    internal static class DevicePresenceReader
    {
        private const string Query =
            @"SELECT DeviceID FROM Win32_PnPEntity " +
            @"WHERE DeviceID LIKE 'USB\\VID_1532&PID_00C0%' " +
            @"OR DeviceID LIKE 'USB\\VID_1532&PID_00C1%'";

        internal static bool? IsPresent()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("root\\CIMV2", Query))
                using (ManagementObjectCollection devices = searcher.Get())
                {
                    foreach (ManagementBaseObject device in devices)
                    {
                        return true;
                    }
                    return false;
                }
            }
            catch (ManagementException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    internal static class FileOutput
    {
        private static readonly string StateDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RazerViperBatteryTray");

        internal static void Write(string path, string content)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }
            string fullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
            File.WriteAllText(fullPath, content, new UTF8Encoding(false));
        }

        internal static void WriteLastReading(string content)
        {
            try
            {
                Directory.CreateDirectory(StateDirectory);
                File.WriteAllText(Path.Combine(StateDirectory, "last-reading.json"), content, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        internal static void WriteIconPreview(string path, BatteryReading reading)
        {
            using (Icon icon = TrayIconFactory.Create(reading.Found ? (int?)reading.Level : null, reading.IsCharging, !reading.Found))
            using (Bitmap bitmap = icon.ToBitmap())
            {
                string fullPath = Path.GetFullPath(path);
                string directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                bitmap.Save(fullPath, ImageFormat.Png);
            }
        }

        internal static void LogError(Exception exception)
        {
            try
            {
                Directory.CreateDirectory(StateDirectory);
                string path = Path.Combine(StateDirectory, "errors.log");
                if (File.Exists(path) && new FileInfo(path).Length > 1024 * 1024)
                {
                    File.Delete(path);
                }
                File.AppendAllText(path, DateTime.Now.ToString("O", CultureInfo.InvariantCulture) + " " + exception + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    internal static class TrayIconFactory
    {
        private static readonly string[] DigitPatterns =
        {
            "111101101101111", // 0
            "010110010010111", // 1
            "111001111100111", // 2
            "111001111001111", // 3
            "101101111001001", // 4
            "111100111001111", // 5
            "111100111101111", // 6
            "111001001001001", // 7
            "111101111101111", // 8
            "111101111001111"  // 9
        };

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        internal static Icon Create(int? level, bool charging, bool unavailable)
        {
            using (Bitmap bitmap = new Bitmap(64, 64))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                graphics.Clear(Color.Transparent);

                Color accent = GetAccent(level, charging, unavailable);
                string text = level.HasValue ? level.Value.ToString(CultureInfo.InvariantCulture) : "?";
                DrawDotNumber(graphics, text, accent);

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon temporary = Icon.FromHandle(handle))
                    {
                        return (Icon)temporary.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }

        private static Color GetAccent(int? level, bool charging, bool unavailable)
        {
            if (!level.HasValue)
            {
                return Color.FromArgb(145, 150, 160);
            }
            if (charging)
            {
                return Color.FromArgb(0, 190, 235);
            }
            if (level.Value < 20)
            {
                return Color.FromArgb(235, 65, 70);
            }
            if (level.Value < 50)
            {
                return Color.FromArgb(245, 160, 25);
            }
            return Color.FromArgb(0, 190, 115);
        }

        internal static bool RunColorSelfTest()
        {
            bool colorsAreCorrect = GetAccent(90, false, true) == Color.FromArgb(0, 190, 115) &&
                GetAccent(40, false, false) == Color.FromArgb(245, 160, 25) &&
                GetAccent(10, false, false) == Color.FromArgb(235, 65, 70) &&
                GetAccent(90, true, false) == Color.FromArgb(0, 190, 235) &&
                GetAccent(null, false, false) == Color.FromArgb(145, 150, 160);
            if (!colorsAreCorrect)
            {
                return false;
            }

            using (Icon icon = Create(88, false, false))
            using (Bitmap bitmap = icon.ToBitmap())
            {
                int transparentPixels = 0;
                int opaqueDarkPixels = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        Color pixel = bitmap.GetPixel(x, y);
                        if (pixel.A == 0)
                        {
                            transparentPixels++;
                        }
                        if (pixel.A >= 200 && pixel.R < 80 && pixel.G < 80 && pixel.B < 80)
                        {
                            opaqueDarkPixels++;
                        }
                    }
                }
                return transparentPixels > (bitmap.Width * bitmap.Height / 2) && opaqueDarkPixels == 0;
            }
        }

        private static void DrawDotNumber(Graphics graphics, string text, Color accent)
        {
            float dotDiameter;
            float pitchX;
            float pitchY;
            float digitGap;

            if (text.Length >= 3)
            {
                dotDiameter = 4.4f;
                pitchX = 5.4f;
                pitchY = 10f;
                digitGap = 3f;
            }
            else if (text.Length == 2)
            {
                dotDiameter = 6.6f;
                pitchX = 8f;
                pitchY = 10f;
                digitGap = 5f;
            }
            else
            {
                dotDiameter = 8f;
                pitchX = 10f;
                pitchY = 11f;
                digitGap = 0f;
            }

            float digitWidth = (2f * pitchX) + dotDiameter;
            float totalWidth = (text.Length * digitWidth) + (Math.Max(0, text.Length - 1) * digitGap);
            float totalHeight = (4f * pitchY) + dotDiameter;
            float startX = (64f - totalWidth) / 2f;
            float startY = (64f - totalHeight) / 2f;

            using (SolidBrush activeDot = new SolidBrush(accent))
            {
                for (int digitIndex = 0; digitIndex < text.Length; digitIndex++)
                {
                    string pattern = GetDigitPattern(text[digitIndex]);
                    float digitX = startX + digitIndex * (digitWidth + digitGap);
                    for (int row = 0; row < 5; row++)
                    {
                        for (int column = 0; column < 3; column++)
                        {
                            if (pattern[(row * 3) + column] != '1')
                            {
                                continue;
                            }
                            graphics.FillEllipse(
                                activeDot,
                                digitX + (column * pitchX),
                                startY + (row * pitchY),
                                dotDiameter,
                                dotDiameter);
                        }
                    }
                }
            }
        }

        private static string GetDigitPattern(char value)
        {
            if (value >= '0' && value <= '9')
            {
                return DigitPatterns[value - '0'];
            }
            return "111001011000010";
        }

    }

    internal enum MenuGlyph
    {
        Refresh,
        Power,
        Exit
    }

    internal static class MenuImages
    {
        internal static Image Create(MenuGlyph glyph, Color color)
        {
            Bitmap bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (Pen pen = new Pen(color, 2f))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                if (glyph == MenuGlyph.Refresh)
                {
                    graphics.DrawArc(pen, 2.5f, 2.5f, 11f, 11f, 35, 285);
                    PointF[] arrow = { new PointF(12.5f, 1.7f), new PointF(13.4f, 6.1f), new PointF(9.2f, 4.8f) };
                    using (SolidBrush brush = new SolidBrush(color))
                    {
                        graphics.FillPolygon(brush, arrow);
                    }
                }
                else if (glyph == MenuGlyph.Power)
                {
                    graphics.DrawArc(pen, 3f, 3.5f, 10f, 10f, -42, 264);
                    graphics.DrawLine(pen, 8f, 1.5f, 8f, 7.5f);
                }
                else
                {
                    graphics.DrawLine(pen, 3.2f, 3.2f, 12.8f, 12.8f);
                    graphics.DrawLine(pen, 12.8f, 3.2f, 3.2f, 12.8f);
                }
            }
            return bitmap;
        }
    }
}
