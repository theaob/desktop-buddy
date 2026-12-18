using DesktopBuddy.Core;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace DesktopBuddy;

/// <summary>The notification-area icon: show or hide the cat, pause it, settings, and exit.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private Drawing.Icon _icon;
    private IntPtr _iconHandle;

    public TrayIcon(App app)
    {
        var show = new Forms.ToolStripMenuItem("Hide buddy", null, (_, _) => app.ToggleBuddyHidden());
        var pause = new Forms.ToolStripMenuItem("Pause walking", null, (_, _) => app.TogglePaused());
        var focus = new Forms.ToolStripMenuItem("Start focus timer", null, (_, _) => app.ToggleFocus());
        var hat = new Forms.ToolStripMenuItem("Christmas hat", null, (_, _) => app.ToggleChristmasHat());
        var startup = new Forms.ToolStripMenuItem("Start with Windows", null, (_, _) => StartupRegistration.Set(!StartupRegistration.IsEnabled()));

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(focus);
        menu.Items.Add(show);
        menu.Items.Add(pause);
        menu.Items.Add(hat);
        menu.Items.Add(startup);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Reminders...", null, (_, _) => app.ShowReminders()));
        menu.Items.Add(new Forms.ToolStripMenuItem("Statistics...", null, (_, _) => app.ShowStats()));
        menu.Items.Add(new Forms.ToolStripMenuItem("Settings...", null, (_, _) => app.ShowSettings()));
        menu.Items.Add(new Forms.ToolStripMenuItem("Diagnostics...", null, (_, _) => app.Buddy?.ShowDiagnostics()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Exit", null, (_, _) => app.Quit()));
        menu.Opening += (_, _) =>
        {
            show.Text = app.Buddy?.UserHidden == true ? "Show buddy" : "Hide buddy";
            pause.Checked = app.Settings.Paused;
            hat.Checked = app.Settings.ChristmasHat;
            focus.Text = app.Buddy?.FocusMenuText ?? "Start focus timer";
            startup.Checked = StartupRegistration.IsEnabled();
        };

        (_icon, _iconHandle) = CreateIcon(app.Settings.Look);
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = TooltipFor(app.Settings.DisplayName),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _notifyIcon.DoubleClick += (_, _) => app.ShowSettings();
    }

    /// <summary>A Windows notification from the tray icon, for when the buddy is out of sight.</summary>
    public void Notify(string title, string text) => _notifyIcon.ShowBalloonTip(10_000, title, text, Forms.ToolTipIcon.Info);

    /// <summary>Redraws the icon after the cat, fur colour or pattern changes.</summary>
    public void SetLook(CatLook look)
    {
        var (oldIcon, oldHandle) = (_icon, _iconHandle);
        (_icon, _iconHandle) = CreateIcon(look);
        _notifyIcon.Icon = _icon;
        oldIcon.Dispose();
        Native.DestroyIcon(oldHandle);
    }

    /// <summary>The tray tooltip names the buddy.</summary>
    public void SetName(string name) => _notifyIcon.Text = TooltipFor(name);

    private static string TooltipFor(string name) => $"{name} - Desktop Buddy";

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
        Native.DestroyIcon(_iconHandle);
    }

    /// <summary>Draws the cat's head into a 16x16 icon.</summary>
    private static (Drawing.Icon Icon, IntPtr Handle) CreateIcon(CatLook look)
    {
        const int size = CatPixels.IconSize;
        var pixels = CatPixels.IconArgb(look);
        using var bmp = new Drawing.Bitmap(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                bmp.SetPixel(x, y, Drawing.Color.FromArgb(unchecked((int)pixels[y * size + x])));

        IntPtr handle = bmp.GetHicon();
        return (Drawing.Icon.FromHandle(handle), handle);
    }
}
