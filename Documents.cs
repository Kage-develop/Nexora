using System.Diagnostics;
using System.IO;

namespace Nexora;

// Office ve PDF dönüştürme LibreOffice ile yapılır
static class Documents
{
    public static readonly string[] Extensions = [".doc", ".docx", ".odt", ".xls", ".xlsx", ".ods", ".ppt", ".pptx", ".odp", ".pdf"];

    public static void Run(string input, string target)
    {
        // LibreOffice aynı anda tek iş yapsın
        using var mutex = new Mutex(false, "Local\\NexoraDocuments");
        Progress.Current.Status = "Waiting";
        try
        {
            while (!mutex.WaitOne(200)) Progress.Cancel.Token.ThrowIfCancellationRequested();
        }
        catch (AbandonedMutexException) { }
        Progress.Current.Status = "Working";
        try { Convert(input, target); }
        finally { mutex.ReleaseMutex(); }
    }

    static void Convert(string input, string target)
    {
        var program = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
            .Select(f => Path.Combine(Environment.GetFolderPath(f), "LibreOffice", "program", "soffice.exe"))
            .FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("LibreOffice not found. Install it: winget install TheDocumentFoundation.LibreOffice");

        var temp = Directory.CreateTempSubdirectory("nexora-").FullName;
        try
        {
            var info = new ProcessStartInfo(program) { UseShellExecute = false, CreateNoWindow = true };
            var profile = new Uri(Path.Combine(Path.GetTempPath(), "nexora-office")).AbsoluteUri;
            info.ArgumentList.Add($"-env:UserInstallation={profile}");
            info.ArgumentList.Add("--headless");
            if (Path.GetExtension(input).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                info.ArgumentList.Add("--infilter=writer_pdf_import");
            foreach (var argument in new[] { "--convert-to", target, "--outdir", temp, Path.GetFullPath(input) })
                info.ArgumentList.Add(argument);

            using var process = Process.Start(info)!;
            using var stop = Progress.Cancel.Token.Register(() =>
            {
                try { process.Kill(true); } catch (InvalidOperationException) { }
            });
            process.WaitForExit();
            Progress.Cancel.Token.ThrowIfCancellationRequested();

            var result = Directory.GetFiles(temp, "*." + target).FirstOrDefault()
                ?? throw new InvalidOperationException("Conversion failed.");

            var (path, stream) = Converter.CreateOutput(input, "converted", target);
            using (stream)
            using (var source = File.OpenRead(result))
                source.CopyTo(stream);
        }
        finally { Directory.Delete(temp, true); }
    }
}
