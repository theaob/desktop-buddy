using System.IO;
using System.Windows;
using DesktopBuddy.Core;

namespace DesktopBuddy;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private bool _ownsSingleInstance;
    private TrayIcon? _tray;
    private SettingsWindow? _settingsWindow;
    private RemindersWindow? _remindersWindow;
    private StatsWindow? _statsWindow;

    internal static string SettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopBuddy", "settings.json");

    internal static string StatsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopBuddy", "stats.json");

    internal BuddySettings Settings { get; private set; } = new();

    /// <summary>Usage statistics: time on screen, clicks and the like. Saved now and then, and on exit.</summary>
    internal BuddyStats Stats { get; private set; } = new();

    internal MainWindow? Buddy { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // One cat is plenty: a second launch (say, from the Run key and by hand) just exits.
        _singleInstance = new Mutex(initiallyOwned: true, @"Local\DesktopBuddy.SingleInstance", out _ownsSingleInstance);
        if (!_ownsSingleInstance)
        {
            Shutdown();
            return;
        }

        Settings = SettingsStore.Load(SettingsPath);
        Stats = StatsStore.Load(StatsPath);
        SessionEnding += (_, _) => SaveStats();  // signing out or shutting down
        Buddy = new MainWindow(Settings);
        MainWindow = Buddy;
        _tray = new TrayIcon(this);
        Buddy.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SaveStats();
        _tray?.Dispose();
        if (_ownsSingleInstance)
            _singleInstance?.ReleaseMutex();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    internal void SaveSettings()
    {
        try
        {
            SettingsStore.Save(SettingsPath, Settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BuddyLog.Write($"Could not save settings: {ex.Message}");
        }
    }

    internal void SaveStats()
    {
        try
        {
            StatsStore.Save(StatsPath, Stats);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BuddyLog.Write($"Could not save stats: {ex.Message}");
        }
    }

    /// <summary>Wipes the statistics and starts counting again from now.</summary>
    internal void ResetStats()
    {
        Stats = new BuddyStats();
        SaveStats();
        BuddyLog.Write("Statistics reset.");
    }

    /// <summary>Saves a new fur colour or pattern and redraws the tray icon; the cat picks it up on its next frame.</summary>
    internal void ApplyLook()
    {
        SaveSettings();
        _tray?.SetLook(Settings.Look);
        ShowName();  // a new buddy may go by a different name
    }

    /// <summary>Saves a new name and shows it on the tray icon and the buddy's tooltip.</summary>
    internal void ApplyName()
    {
        SaveSettings();
        ShowName();
    }

    private void ShowName()
    {
        _tray?.SetName(Settings.DisplayName);
        Buddy?.ShowName();
    }

    /// <summary>Puts the Christmas hat on or takes it off, from either menu.</summary>
    internal void ToggleChristmasHat()
    {
        Settings.ChristmasHat = !Settings.ChristmasHat;
        ApplyLook();
    }

    internal void ToggleFocus() => Buddy?.ToggleFocus();

    internal void TogglePaused()
    {
        Settings.Paused = !Settings.Paused;
        SaveSettings();
    }

    internal void ToggleBuddyHidden()
    {
        if (Buddy != null)
            Buddy.UserHidden = !Buddy.UserHidden;
    }

    internal void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(this);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    internal void ShowReminders()
    {
        if (_remindersWindow is null)
        {
            _remindersWindow = new RemindersWindow(this);
            _remindersWindow.Closed += (_, _) => _remindersWindow = null;
        }
        _remindersWindow.Show();
        _remindersWindow.Activate();
    }

    internal void ShowStats()
    {
        if (_statsWindow is null)
        {
            _statsWindow = new StatsWindow(this);
            _statsWindow.Closed += (_, _) => _statsWindow = null;
        }
        _statsWindow.Show();
        _statsWindow.Activate();
    }

    /// <summary>The reminder list changed: save it, refresh the reminders window and let the buddy look again.</summary>
    internal void RemindersChanged()
    {
        _remindersWindow?.Refresh();
        Buddy?.RecheckReminders();
    }

    internal void Notify(string title, string text) => _tray?.Notify(title, text);

    internal void Quit()
    {
        BuddyLog.Write("Exited.");
        Buddy?.Close();
    }
}
