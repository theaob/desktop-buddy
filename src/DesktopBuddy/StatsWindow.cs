using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopBuddy.Core;

namespace DesktopBuddy;

/// <summary>How long the buddy has been around and what it got up to, today and all time. Updates live.</summary>
internal sealed class StatsWindow : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<(TextBlock Today, TextBlock Total, Func<StatCounts, string> Value)> _rows = new();
    private readonly TextBlock _summary;

    public StatsWindow(App app)
    {
        _app = app;
        Title = "Desktop Buddy statistics";
        Width = 400;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var grey = new SolidColorBrush(Color.FromRgb(0x6B, 0x66, 0x70));
        var line = new SolidColorBrush(Color.FromRgb(0xE2, 0xDE, 0xE6));

        var grid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });

        void Cell(UIElement element, int row, int column)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            grid.Children.Add(element);
        }

        TextBlock Number() => new() { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 3, 0, 3) };

        grid.RowDefinitions.Add(new RowDefinition());
        Cell(new TextBlock { Text = "Today", FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 4) }, 0, 1);
        Cell(new TextBlock { Text = "All time", FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 4) }, 0, 2);

        void Row(string label, Func<StatCounts, string> value, bool divider = false)
        {
            int row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition());
            if (divider)
            {
                var border = new Border { BorderBrush = line, BorderThickness = new Thickness(0, 1, 0, 0) };
                Grid.SetColumnSpan(border, 3);
                Cell(border, row, 0);
            }
            Cell(new TextBlock { Text = label, Margin = new Thickness(0, 3, 8, 3) }, row, 0);
            var today = Number();
            var total = Number();
            Cell(today, row, 1);
            Cell(total, row, 2);
            _rows.Add((today, total, value));
        }

        static string Count(long n) => n.ToString("N0");

        Row("On screen", c => BuddyStats.Duration(c.ShownSeconds), divider: true);
        Row("  ...while you were there", c => BuddyStats.Duration(c.WithYouSeconds));
        Row("Desktop Buddy running", c => BuddyStats.Duration(c.RunningSeconds));
        Row("Clicks", c => Count(c.Clicks), divider: true);
        Row("Picked up and carried", c => Count(c.Drags));
        Row("Belly rubs", c => Count(c.BellyRubs));
        Row("Games played", c => Count(c.Games));
        Row("Pounces on the mouse", c => Count(c.Pounces));
        Row("Naps", c => Count(c.Naps));
        Row("Messes cleaned up", c => Count(c.PilesCleaned));
        Row("Focus sessions finished", c => Count(c.FocusSessions), divider: true);
        Row("Break reminders", c => Count(c.BreakReminders));
        Row("Your reminders done", c => Count(c.RemindersDone));

        _summary = new TextBlock { Foreground = grey, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };

        var reset = new Button { Content = "Reset statistics", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 8, 0) };
        reset.Click += (_, _) =>
        {
            var answer = MessageBox.Show(this, "Clear all statistics and start counting again from now?",
                "Reset statistics", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
                return;
            _app.ResetStats();
            Refresh();
        };
        var close = new Button { Content = "Close", Padding = new Thickness(14, 3, 14, 3), IsCancel = true };
        close.Click += (_, _) => Close();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(reset);
        buttons.Children.Add(close);

        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(grid);
        root.Children.Add(_summary);
        root.Children.Add(buttons);
        Content = root;

        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
        Refresh();
    }

    private void Refresh()
    {
        var stats = _app.Stats;
        stats.RollOver(DateTime.Now);  // shows a fresh Today just after midnight, even while hidden
        foreach (var (today, total, value) in _rows)
        {
            Set(today, value(stats.Today));
            Set(total, value(stats.Total));
        }

        string days = stats.DaysUsed == 1 ? "1 day" : $"{stats.DaysUsed:N0} days";
        Set(_summary,
            $"Counting since {stats.Since:d MMMM yyyy}, on {days}. " +
            $"On screen {BuddyStats.Duration(stats.AverageDaySeconds)} a day on average; " +
            $"the most in one day was {BuddyStats.Duration(stats.BestDaySeconds)}. " +
            "These stay on this PC.");
    }

    private static void Set(TextBlock block, string text)
    {
        if (block.Text != text)
            block.Text = text;
    }
}
