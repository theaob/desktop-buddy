using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DesktopBuddy.Core;

namespace DesktopBuddy;

/// <summary>Lists the user's reminders and adds or removes them. Every change saves immediately.</summary>
internal sealed class RemindersWindow : Window
{
    private readonly App _app;
    private readonly ListBox _list;
    private readonly TextBlock _empty;
    private readonly Button _remove;

    public RemindersWindow(App app)
    {
        _app = app;
        Title = "Desktop Buddy reminders";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var gap = new Thickness(0, 0, 0, 12);
        var small = new Thickness(0, 0, 0, 4);
        var grey = new SolidColorBrush(Color.FromRgb(0x6B, 0x66, 0x70));

        // ---- The list ----
        _list = new ListBox { Height = 180, Margin = small };
        _empty = new TextBlock
        {
            Text = "No reminders yet. Add one below and your buddy will show it when it's due, until you click it.",
            Foreground = grey,
            TextWrapping = TextWrapping.Wrap,
            Margin = small,
        };
        _remove = new Button { Content = "Remove", Padding = new Thickness(12, 3, 12, 3), HorizontalAlignment = HorizontalAlignment.Right, Margin = gap, IsEnabled = false };
        _list.SelectionChanged += (_, _) => _remove.IsEnabled = _list.SelectedItem != null;
        _remove.Click += (_, _) => RemoveSelected();

        // ---- A new reminder ----
        var text = new TextBox { MaxLength = Reminder.MaxTextLength, Margin = gap };

        var date = new DatePicker { SelectedDate = DateTime.Today, Width = 140, Margin = new Thickness(0, 0, 8, 0) };
        var time = new TextBox { Width = 70, VerticalContentAlignment = VerticalAlignment.Center };
        void SetWhen(DateTime when)
        {
            date.SelectedDate = when.Date;
            time.Text = when.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
        SetWhen(RoundUp(DateTime.Now.AddMinutes(30)));

        var whenRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = small };
        whenRow.Children.Add(date);
        whenRow.Children.Add(time);

        var quick = new StackPanel { Orientation = Orientation.Horizontal, Margin = gap };
        quick.Children.Add(new TextBlock { Text = "Or in:", Foreground = grey, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        foreach (var (label, minutes) in new[] { ("10 min", 10), ("30 min", 30), ("1 hour", 60), ("2 hours", 120) })
        {
            var button = new Button { Content = label, Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(0, 0, 4, 0) };
            button.Click += (_, _) => SetWhen(DateTime.Now.AddMinutes(minutes));
            quick.Children.Add(button);
        }

        var repeat = new ComboBox
        {
            ItemsSource = RepeatNames,
            DisplayMemberPath = "Value",
            SelectedValuePath = "Key",
            SelectedValue = ReminderRepeat.Once,
            Margin = gap,
        };

        var error = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = small, Visibility = Visibility.Collapsed };
        void ShowError(string? message)
        {
            error.Text = message ?? "";
            error.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        }

        var add = new Button { Content = "Add reminder", IsDefault = true, Padding = new Thickness(12, 3, 12, 3), HorizontalAlignment = HorizontalAlignment.Left };
        add.Click += (_, _) =>
        {
            string what = text.Text.Trim();
            if (what.Length == 0)
            {
                ShowError("Write what the reminder should say.");
                text.Focus();
                return;
            }
            if (date.SelectedDate is not { } day || ParseTime(time.Text) is not { } clock)
            {
                ShowError("Pick a date and type a time like 14:30.");
                time.Focus();
                return;
            }
            var how = repeat.SelectedValue is ReminderRepeat r ? r : ReminderRepeat.Once;
            var due = Reminders.FirstAt(day.Date + clock, how);
            var now = DateTime.Now;
            if (due <= now)
            {
                if (how == ReminderRepeat.Once)
                {
                    ShowError("That time has already passed.");
                    time.Focus();
                    return;
                }
                due = Reminders.NextAfter(due, how, now);
            }

            ShowError(null);
            _app.Settings.Reminders.Add(new Reminder { Text = what, DueAt = due, Repeat = how });
            text.Clear();
            Changed();
            text.Focus();
        };

        var close = new Button { Content = "Close", IsCancel = true, Padding = new Thickness(16, 4, 16, 4), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Your reminders", FontWeight = FontWeights.SemiBold, Margin = small });
        panel.Children.Add(_empty);
        panel.Children.Add(_list);
        panel.Children.Add(_remove);
        panel.Children.Add(new Separator { Margin = gap });
        panel.Children.Add(new TextBlock { Text = "New reminder", FontWeight = FontWeights.SemiBold, Margin = small });
        panel.Children.Add(new TextBlock { Text = "Remind me to", Margin = small });
        panel.Children.Add(text);
        panel.Children.Add(new TextBlock { Text = "When", Margin = small });
        panel.Children.Add(whenRow);
        panel.Children.Add(quick);
        panel.Children.Add(new TextBlock { Text = "Repeat", Margin = small });
        panel.Children.Add(repeat);
        panel.Children.Add(error);
        panel.Children.Add(add);
        panel.Children.Add(new Separator { Margin = new Thickness(0, 12, 0, 12) });
        panel.Children.Add(close);
        Content = panel;

        Refresh();
        Loaded += (_, _) => text.Focus();
    }

    /// <summary>Redraws the list, soonest first; called again when the buddy moves a repeating reminder on.</summary>
    public void Refresh()
    {
        var selected = (_list.SelectedItem as ListBoxItem)?.Tag as Guid?;
        _list.Items.Clear();
        var now = DateTime.Now;
        foreach (var r in _app.Settings.Reminders.OrderBy(r => r.DueAt))
        {
            var lines = new StackPanel { Margin = new Thickness(2) };
            lines.Children.Add(new TextBlock { Text = r.Text, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxWidth = 340 });
            lines.Children.Add(new TextBlock
            {
                Text = Reminders.Describe(r) + (r.DueAt <= now ? "  (showing now)" : ""),
                Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x66, 0x70)),
                FontSize = 11,
            });
            var item = new ListBoxItem { Content = lines, Tag = r.Id };
            _list.Items.Add(item);
            if (r.Id == selected)
                item.IsSelected = true;
        }
        bool any = _list.Items.Count > 0;
        _list.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        _remove.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        _empty.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        _remove.IsEnabled = _list.SelectedItem != null;
    }

    private void RemoveSelected()
    {
        if ((_list.SelectedItem as ListBoxItem)?.Tag is not Guid id)
            return;
        _app.Settings.Reminders.RemoveAll(r => r.Id == id);
        Changed();
    }

    private void Changed()
    {
        _app.SaveSettings();
        _app.RemindersChanged();  // also refreshes this window
    }

    /// <summary>Accepts 14:30, 1430, 9:05 or 2:30 PM.</summary>
    private static TimeSpan? ParseTime(string input)
    {
        string s = input.Trim();
        string[] formats = { "H:mm", "HH:mm", "Hmm", "HHmm", "H", "h:mm tt", "h:mmtt", "h tt", "htt" };
        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var t)
            || DateTime.TryParseExact(s, formats, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out t))
            return t.TimeOfDay;
        return null;
    }

    /// <summary>The next quarter hour, so the suggested time is a tidy one.</summary>
    private static DateTime RoundUp(DateTime t)
    {
        var quarter = TimeSpan.FromMinutes(15);
        return new DateTime((t.Ticks + quarter.Ticks - 1) / quarter.Ticks * quarter.Ticks, t.Kind);
    }

    private static readonly Dictionary<ReminderRepeat, string> RepeatNames = new()
    {
        [ReminderRepeat.Once] = "Just once",
        [ReminderRepeat.Daily] = "Every day",
        [ReminderRepeat.Weekdays] = "Every weekday (Mon to Fri)",
        [ReminderRepeat.Weekly] = "Every week on that day",
    };
}
