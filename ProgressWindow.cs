using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Nexora;

// İş ile pencere arasında paylaşılan durum
class Job(string file)
{
    public string File { get; } = file;
    public volatile string Status = "Queued";
    public double Percent = -1; // -1: yüzde bilinmiyor
}

static class Progress
{
    public static List<Job> Jobs = [];
    public static Job Current = new("");
    public static readonly CancellationTokenSource Cancel = new();
}

class ProgressWindow : Window
{
    public ProgressWindow(Task work)
    {
        Title = "NEXORA";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var list = new StackPanel();
        var rows = new List<(Job Job, ProgressBar Bar, TextBlock Status)>();
        foreach (var job in Progress.Jobs)
        {
            var name = new TextBlock { Text = System.IO.Path.GetFileName(job.File), TextTrimming = TextTrimming.CharacterEllipsis };
            var bar = new ProgressBar { Height = 6, Maximum = 100, Margin = new(0, 6, 0, 4) };
            var status = new TextBlock { Margin = new(0, 0, 0, 14) };
            list.Children.Add(name);
            list.Children.Add(bar);
            list.Children.Add(status);
            rows.Add((job, bar, status));
        }

        var time = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right };
        cancel.Click += (_, _) => Close();
        var footer = new Grid();
        footer.Children.Add(time);
        footer.Children.Add(cancel);

        var panel = new StackPanel { Margin = new(20) };
        panel.Children.Add(new ScrollViewer { Content = list, MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        panel.Children.Add(footer);
        Content = panel;

        var watch = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        void Update()
        {
            foreach (var (job, bar, status) in rows)
            {
                var running = job.Status == "Working";
                bar.IsIndeterminate = running && job.Percent < 0;
                bar.Value = Math.Max(0, job.Percent);
                status.Text = running && job.Percent >= 0 ? $"Working  %{job.Percent:0}" : job.Status;
            }
            time.Text = $"Elapsed: {watch.Elapsed:mm\\:ss}";
            if (work.IsCompleted) Close();
        }
        timer.Tick += (_, _) => Update();
        Loaded += (_, _) => { Update(); timer.Start(); };
        Closed += (_, _) =>
        {
            timer.Stop();
            if (!work.IsCompleted) Progress.Cancel.Cancel();
        };
    }
}
