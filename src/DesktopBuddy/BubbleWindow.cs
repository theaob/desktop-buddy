using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DesktopBuddy;

/// <summary>
/// A speech bubble that floats above the cat. Click it to dismiss. A reminder pins the bubble:
/// it stays, and nothing else can talk over it, until the user clicks it.
/// </summary>
internal sealed class BubbleWindow : Window
{
    private readonly TextBlock _text;
    private readonly TextBlock _title;
    private readonly TextBlock _hint;
    private readonly Border _box;
    private readonly Polygon _tail;
    private readonly Brush _ink;
    private readonly Brush _accent = new SolidColorBrush(Color.FromRgb(0xD9, 0x7A, 0x1E));
    private readonly Brush _hintInk = new SolidColorBrush(Color.FromRgb(0x7A, 0x71, 0x80));
    private IntPtr _hwnd;
    private DateTime _hideAt = DateTime.MaxValue;

    public BubbleWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        Cursor = System.Windows.Input.Cursors.Hand;
        Left = Top = -10000;  // off-screen until the first Follow places it

        var ink = _ink = new SolidColorBrush(Color.FromRgb(0x2A, 0x24, 0x33));
        var paper = new SolidColorBrush(Color.FromRgb(0xFF, 0xFD, 0xF7));

        _text = new TextBlock
        {
            Foreground = ink,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 220,
            TextAlignment = TextAlignment.Center,
        };
        _title = new TextBlock
        {
            Text = "Reminder",
            Foreground = _accent,
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Visibility = Visibility.Collapsed,
        };
        _hint = new TextBlock
        {
            Text = "Click when done",
            Foreground = _hintInk,
            FontSize = 10,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 3, 0, 0),
            Visibility = Visibility.Collapsed,
        };
        var lines = new StackPanel();
        lines.Children.Add(_title);
        lines.Children.Add(_text);
        lines.Children.Add(_hint);
        var box = _box = new Border
        {
            Background = paper,
            BorderBrush = ink,
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 6, 10, 6),
            Child = lines,
        };
        var tail = _tail = new Polygon
        {
            Points = new PointCollection { new Point(0, 0), new Point(12, 0), new Point(6, 7) },
            Fill = paper,
            Stroke = ink,
            StrokeThickness = 1.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, -1.5, 0, 0),
        };
        var panel = new StackPanel { Margin = new Thickness(2) };
        panel.Children.Add(box);
        panel.Children.Add(tail);
        Content = panel;

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeToolWindow(_hwnd);
        };
        MouseLeftButtonUp += (_, _) => Dismiss();
    }

    /// <summary>The message currently shown, or null when hidden.</summary>
    public string? Message { get; private set; }

    /// <summary>The reminder being shown, or null when the bubble is free for ordinary chatter.</summary>
    public Guid? ReminderId { get; private set; }

    /// <summary>Raised when the user clicks an ordinary message away.</summary>
    public event Action? Dismissed;

    /// <summary>Raised when the user clicks a reminder away.</summary>
    public event Action<Guid>? ReminderAcknowledged;

    /// <summary>
    /// Shows a message, for a while or until replaced when <paramref name="seconds"/> is null.
    /// Does nothing while a reminder is showing.
    /// </summary>
    public void Say(string message, double? seconds)
    {
        if (ReminderId != null)
            return;
        Message = message;
        _text.Text = message;
        _hideAt = seconds is { } s ? DateTime.UtcNow.AddSeconds(s) : DateTime.MaxValue;
        if (!IsVisible)
            Show();
    }

    /// <summary>Shows a reminder until it's clicked, over whatever was being said.</summary>
    /// <param name="more">How many other reminders are waiting behind this one.</param>
    public void ShowReminder(Guid id, string text, int more) =>
        ShowPinned(id, "Reminder", text, more > 0 ? $"Click when done ({more} more waiting)" : "Click when done");

    /// <summary>
    /// Pins the bubble like a reminder, with its own title and hint. Clicking it raises
    /// <see cref="ReminderAcknowledged"/> with <paramref name="id"/>.
    /// </summary>
    public void ShowPinned(Guid id, string title, string text, string hint)
    {
        ReminderId = id;
        Message = text;
        _text.Text = text;
        _title.Text = title;
        _hint.Text = hint;
        _title.Visibility = _hint.Visibility = Visibility.Visible;
        _box.BorderBrush = _tail.Stroke = _accent;
        _box.BorderThickness = new Thickness(2);
        _hideAt = DateTime.MaxValue;
        if (!IsVisible)
            Show();
    }

    /// <summary>Takes a reminder down without acknowledging it (it was deleted while showing).</summary>
    public void ClearReminder()
    {
        if (ReminderId is null)
            return;
        Unpin();
        Clear();
    }

    /// <summary>Hides an ordinary message. A reminder stays until it's clicked.</summary>
    public void Clear()
    {
        if (ReminderId != null)
            return;
        Message = null;
        _hideAt = DateTime.MaxValue;
        Hide();
    }

    /// <summary>Keeps the bubble centred above the cat; call every frame. Positions are physical pixels.</summary>
    public void Follow(int catCenterX, int catTop, bool catVisible)
    {
        if (Message is null)
            return;
        if (DateTime.UtcNow >= _hideAt)
        {
            Clear();
            return;
        }
        if (!catVisible)
        {
            if (IsVisible) Hide();
            return;
        }
        if (!IsVisible)
            Show();
        if (_hwnd == IntPtr.Zero || !Native.GetWindowRect(_hwnd, out var me))
            return;

        int x = catCenterX - me.Width / 2, y = catTop - me.Height;
        if (x != me.Left || y != me.Top)
            Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    private void Unpin()
    {
        ReminderId = null;
        _title.Visibility = _hint.Visibility = Visibility.Collapsed;
        _box.BorderBrush = _tail.Stroke = _ink;
        _box.BorderThickness = new Thickness(1.5);
    }

    private void Dismiss()
    {
        if (ReminderId is { } id)
        {
            Unpin();
            Clear();
            ReminderAcknowledged?.Invoke(id);
            return;
        }
        Clear();
        Dismissed?.Invoke();
    }
}
