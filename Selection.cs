using System.IO;

namespace Nexora;

// Explorer her dosya için programı ayrı açar; dosyaları tek panelde toplar
static class Selection
{
    public static List<string> Collect(List<string> files, string command)
    {
        var queue = Path.Combine(Path.GetTempPath(), "nexora-queue", command);
        Directory.CreateDirectory(queue);
        var id = Guid.NewGuid().ToString("N");
        var temp = Path.Combine(queue, id + ".tmp");
        File.WriteAllLines(temp, files);
        File.Move(temp, Path.Combine(queue, id + ".txt"));

        using var mutex = new Mutex(true, "Local\\NexoraSelection-" + command, out var first);
        if (!first) return [];

        var count = 0;
        while (true)
        {
            Thread.Sleep(700);
            var now = Directory.GetFiles(queue, "*.txt").Length;
            if (now == count) break;
            count = now;
        }

        var result = new List<string>();
        foreach (var entry in Directory.GetFiles(queue, "*.txt"))
        {
            result.AddRange(File.ReadAllLines(entry));
            File.Delete(entry);
        }
        mutex.ReleaseMutex();
        return result.Distinct().ToList();
    }
}
