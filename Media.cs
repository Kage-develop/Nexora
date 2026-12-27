using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Nexora;

// Video ve ses işleri FFmpeg ile yapılır
static class Media
{
    public static readonly string[] Extensions = [".mp4", ".mkv", ".mov", ".avi", ".webm", ".mp3", ".wav", ".flac", ".m4a", ".ogg", ".aac"];

    public static void Run(string input, string command)
    {
        // Aynı anda yalnızca bir FFmpeg çalışsın
        using var mutex = new Mutex(false, "Local\\NexoraMedia");
        Progress.Current.Status = "Waiting";
        try
        {
            while (!mutex.WaitOne(200)) Progress.Cancel.Token.ThrowIfCancellationRequested();
        }
        catch (AbandonedMutexException) { }
        Progress.Current.Status = "Working";
        try { Convert(input, command); }
        finally { mutex.ReleaseMutex(); }
    }

    static void Convert(string input, string command)
    {
        var source = Path.GetExtension(input).TrimStart('.').ToLowerInvariant();
        const string Even = "scale=trunc(iw/2)*2:trunc(ih/2)*2";
        string[] h264 = ["-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac"];
        (string Extension, string[] Settings) job = command switch
        {
            "mp4" => ("mp4", [.. h264, "-crf", "20", "-vf", Even]),
            "compress" => ("mp4", [.. h264, "-crf", "28", "-b:a", "128k", "-vf", Even]),
            "vrot" => ("mp4", [.. h264, "-crf", "20", "-vf", "transpose=1," + Even]),
            "fast" => ("mp4", [.. h264, "-vf", "setpts=0.5*PTS," + Even, "-af", "atempo=2.0"]),
            "mkv" => ("mkv", ["-c", "copy"]),
            "webm" => ("webm", ["-c:v", "libvpx-vp9", "-crf", "32", "-b:v", "0", "-c:a", "libopus"]),
            "avi" => ("avi", ["-c:v", "mpeg4", "-q:v", "5", "-c:a", "libmp3lame"]),
            "gif" => ("gif", ["-an", "-vf", "fps=12,scale='min(480,iw)':-2:flags=lanczos"]),
            "mute" => (source, ["-an", "-c:v", "copy"]),
            "frame" => ("png", ["-frames:v", "1", "-update", "1"]),
            "mp3" => ("mp3", ["-vn", "-c:a", "libmp3lame", "-q:a", "2"]),
            "mp3128" => ("mp3", ["-vn", "-c:a", "libmp3lame", "-b:a", "128k"]),
            "mp3320" => ("mp3", ["-vn", "-c:a", "libmp3lame", "-b:a", "320k"]),
            "wav" or "flac" => (command, ["-vn"]),
            "m4a" or "aac" => (command, ["-vn", "-c:a", "aac", "-b:a", "192k"]),
            "ogg" => ("ogg", ["-vn", "-c:a", "libvorbis", "-q:a", "5"]),
            "normalize" => (source, ["-vn", "-af", "loudnorm", "-ar", "48000"]),
            _ => throw new NotSupportedException("Unknown command.")
        };

        var suffix = command is "compress" ? "small" : command is "mute" or "vrot" or "fast" or "normalize" ? "edited" : "converted";
        var (path, stream) = Converter.CreateOutput(input, suffix, job.Extension);
        stream.Dispose(); // isim bize ayrıldı
        try
        {
            var total = Duration(input);
            if (command == "fast") total /= 2;
            Start("ffmpeg", ["-y", "-v", "error", "-nostats", "-progress", "pipe:1", "-i", input, .. job.Settings, path], line =>
            {
                if (total > 0 && line.StartsWith("out_time_us=") && long.TryParse(line[12..], out var us))
                    Progress.Current.Percent = Math.Clamp(us / 10000.0 / total, 0, 100);
            });
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    static double Duration(string input)
    {
        var text = Start("ffprobe", ["-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", input]);
        return double.TryParse(text.Trim(), CultureInfo.InvariantCulture, out var seconds) ? seconds : 0;
    }

    public static string Info(string input) =>
        Start("ffprobe", ["-v", "error", "-show_entries",
            "format=duration,bit_rate:stream=codec_name,width,height,r_frame_rate,sample_rate,channels",
            "-of", "default=noprint_wrappers=1", input]);

    // PATH'te görünmese de winget klasörlerinde arar
    static string Find(string program)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet");
        var link = Path.Combine(root, "Links", program + ".exe");
        if (File.Exists(link)) return link;
        var packages = Path.Combine(root, "Packages");
        if (!Directory.Exists(packages)) return program;
        return Directory.GetDirectories(packages, "Gyan.FFmpeg*")
            .SelectMany(d => Directory.GetFiles(d, program + ".exe", SearchOption.AllDirectories))
            .FirstOrDefault() ?? program;
    }

    static string Start(string program, string[] arguments, Action<string>? onLine = null)
    {
        var info = new ProcessStartInfo(Find(program))
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        Process process;
        try { process = Process.Start(info)!; }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException("FFmpeg not found. Install it: winget install Gyan.FFmpeg");
        }
        using (process)
        {
            var errors = process.StandardError.ReadToEndAsync();
            using var stop = Progress.Cancel.Token.Register(() =>
            {
                try { process.Kill(); } catch (InvalidOperationException) { }
            });
            var output = new System.Text.StringBuilder();
            while (process.StandardOutput.ReadLine() is { } line)
            {
                output.AppendLine(line);
                onLine?.Invoke(line);
            }
            process.WaitForExit();
            Progress.Cancel.Token.ThrowIfCancellationRequested();
            if (process.ExitCode != 0) throw new InvalidOperationException(errors.Result.Trim());
            return output.ToString();
        }
    }
}
