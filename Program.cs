using System.IO;
using System.Windows;

namespace Nexora;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        string[] commands = ["jpg", "png", "webp", "avif", "tiff", "bmp", "ico", "topdf", "half", "p75", "p25",
            "rotl", "rotr", "mirror", "gray", "noexif", "nogps", "custom", "compress", "mp4", "mkv", "webm", "avi", "gif",
            "mute", "vrot", "frame", "fast", "mp3", "mp3128", "mp3320", "wav", "flac", "m4a", "aac", "ogg", "normalize", "pdf"];
        if (args.Length < 2 || !commands.Contains(args[0]))
        {
            MessageBox.Show("Usage: nexora <command> <file>", "NEXORA");
            return 1;
        }

        var app = new Application { ThemeMode = ThemeMode.System, ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var command = args[0];
        var files = args.Skip(1).ToList();
        // Aynı komutla seçilen dosyalar tek işlemde toplanır
        files = Selection.Collect(files, command);
        if (files.Count == 0) return 0;

        Options? options = command switch
        {
            "half" => new Options(Scale: 50),
            "p75" => new Options(Scale: 75),
            "p25" => new Options(Scale: 25),
            "nogps" => new Options(RemoveGps: true),
            "rotl" or "rotr" or "mirror" or "gray" or "noexif" => new Options(Action: command),
            "custom" => null,
            _ => new Options(Format: command)
        };

        if (command == "custom")
        {
                        try
            {
                var panel = new SettingsPanel(files);
                panel.ShowDialog();
                options = panel.Result;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "NEXORA");
                return 1;
            }
            if (options is null) return 0;
        }

        var errors = new List<string>();
        var done = new List<string>();
        Progress.Jobs = files.Select(f => new Job(f)).ToList();
        var work = Task.Run(() =>
        {
        foreach (var job in Progress.Jobs)
        {
            var file = job.File;
            if (Progress.Cancel.IsCancellationRequested) break;
            if (command == "topdf")
            {
                try { Converter.ToPdf(files); done.Add("PDF"); job.Status = "Done"; job.Percent = 100; }
                catch (Exception ex) { job.Status = "Failed"; errors.Add(ex.Message); }
                break;
            }
            Progress.Current = job;
            job.Status = "Working";
            try
            {
                var media = Media.Extensions.Contains(Path.GetExtension(file).ToLowerInvariant());
                if (command == "info")
                {
                    var details = $"Size: {new FileInfo(file).Length / 1048576.0:0.00} MB\n";
                    if (media) details += Media.Info(file);
                    else
                    {
                        var image = new ImageMagick.MagickImageInfo(file);
                        details += $"Resolution: {image.Width} x {image.Height}\nFormat: {image.Format}";
                    }
                    MessageBox.Show(details, Path.GetFileName(file));
                }
                else if (Documents.Extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                {
                    Documents.Run(file, command);
                    done.Add(Path.GetFileName(file));
                    job.Status = "Done";
                    job.Percent = 100;
                }
                else if (media)
                {
                    Media.Run(file, command);
                    done.Add(Path.GetFileName(file));
                }
                else Converter.Run(file, options!);
                job.Status = "Done";
                job.Percent = 100;
            }
            catch (OperationCanceledException) { job.Status = "Cancelled"; break; }
            catch (Exception ex)
            {
                job.Status = "Failed";
                errors.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }

        });

        // Kısa işlerde pencere hiç açılmaz
        if (command != "info" && !work.Wait(700))
            new ProgressWindow(work).ShowDialog();
        work.Wait();

        if (done.Count > 0 && !Progress.Cancel.IsCancellationRequested)
            MessageBox.Show("Done:\n" + string.Join("\n", done), "NEXORA");
        if (errors.Count == 0) return 0;
        MessageBox.Show(string.Join("\n", errors), "NEXORA", MessageBoxButton.OK, MessageBoxImage.Error);
        return 1;
    }
}
