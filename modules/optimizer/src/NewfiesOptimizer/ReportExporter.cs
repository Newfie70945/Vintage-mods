using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NewfiesOptimizer;

public static class ReportExporter
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };
    public static string ToJson(ProfileReport report) => JsonSerializer.Serialize(report, JsonOptions);
    public static string ToCsv(ProfileReport report)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        WriteCsv(writer, report);
        return writer.ToString();
    }

    private static void WriteCsv(TextWriter writer, ProfileReport report)
    {
        writer.Write("timestampUtc,elapsedSeconds,tickCount,effectiveTps,averageTickMs,p95TickMs,processCpuPercent,mainThreadCpuPercent,managedHeapBytes,gcCommittedBytes,gcFragmentedBytes,workingSetBytes,privateMemoryBytes,allocatedBytesDelta,gc0Delta,gc1Delta,gc2Delta,gcPauseMsDelta,players,loadedEntities,loadedChunks,generatingChunkColumns,networkSentBytesDelta,networkReceivedBytesDelta,profilerOwnWorkMs\n");
        foreach (var s in report.Samples)
        {
            object?[] row = [s.TimestampUtc.ToString("O"), s.ElapsedSeconds, s.TickCount, s.EffectiveTps, s.AverageTickMs, s.P95TickMs,
                s.ProcessCpuPercent, s.MainThreadCpuPercent, s.ManagedHeapBytes, s.GcCommittedBytes, s.GcFragmentedBytes,
                s.WorkingSetBytes, s.PrivateMemoryBytes, s.AllocatedBytesDelta, s.Gc0Delta, s.Gc1Delta, s.Gc2Delta,
                s.GcPauseMsDelta, s.Players, s.LoadedEntities, s.LoadedChunks, s.GeneratingChunkColumns,
                s.NetworkSentBytesDelta, s.NetworkReceivedBytesDelta, s.ProfilerOwnWorkMs];
            for (int i = 0; i < row.Length; i++)
            {
                if (i > 0) writer.Write(',');
                writer.Write(Convert.ToString(row[i], CultureInfo.InvariantCulture));
            }
            writer.Write('\n');
        }
    }
    public static void Write(string directory, string stem, ProfileReport report, int keep)
    {
        Directory.CreateDirectory(directory);
        string jsonPath = Path.Combine(directory, stem + ".json");
        string csvPath = Path.Combine(directory, stem + ".csv");
        AtomicWrite(jsonPath, temporary =>
        {
            using var stream = File.Create(temporary);
            JsonSerializer.Serialize(stream, report, JsonOptions);
        });
        AtomicWrite(csvPath, temporary =>
        {
            using var writer = new StreamWriter(temporary, false, new UTF8Encoding(false));
            WriteCsv(writer, report);
        });
        AtomicWrite(Path.Combine(directory, "latest.json"), temporary => File.Copy(jsonPath, temporary, true));
        AtomicWrite(Path.Combine(directory, "latest.csv"), temporary => File.Copy(csvPath, temporary, true));
        // Only this application's numbered capture files are retention candidates.
        foreach (var old in new DirectoryInfo(directory).GetFiles("profile-*.json").OrderByDescending(x => x.LastWriteTimeUtc).Skip(keep))
        {
            old.Delete();
            string csv = Path.ChangeExtension(old.FullName, ".csv");
            if (File.Exists(csv)) File.Delete(csv);
        }
    }
    private static void AtomicWrite(string path, Action<string> write)
    {
        string temporary = path + ".tmp";
        try { write(temporary); File.Move(temporary, path, true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
