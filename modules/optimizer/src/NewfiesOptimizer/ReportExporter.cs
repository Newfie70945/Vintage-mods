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
        Span<char> buffer = stackalloc char[64];
        foreach (var sample in report.Samples)
        {
            WriteValue(writer, buffer, sample.TimestampUtc, "O");
            WriteField<double>(writer, buffer, sample.ElapsedSeconds);
            WriteField<long>(writer, buffer, sample.TickCount);
            WriteField(writer, buffer, sample.EffectiveTps);
            WriteField(writer, buffer, sample.AverageTickMs);
            WriteField(writer, buffer, sample.P95TickMs);
            WriteField(writer, buffer, sample.ProcessCpuPercent);
            WriteField(writer, buffer, sample.MainThreadCpuPercent);
            WriteField(writer, buffer, sample.ManagedHeapBytes);
            WriteField(writer, buffer, sample.GcCommittedBytes);
            WriteField(writer, buffer, sample.GcFragmentedBytes);
            WriteField(writer, buffer, sample.WorkingSetBytes);
            WriteField(writer, buffer, sample.PrivateMemoryBytes);
            WriteField(writer, buffer, sample.AllocatedBytesDelta);
            WriteField(writer, buffer, sample.Gc0Delta);
            WriteField(writer, buffer, sample.Gc1Delta);
            WriteField(writer, buffer, sample.Gc2Delta);
            WriteField(writer, buffer, sample.GcPauseMsDelta);
            WriteField(writer, buffer, sample.Players);
            WriteField(writer, buffer, sample.LoadedEntities);
            WriteField(writer, buffer, sample.LoadedChunks);
            WriteField(writer, buffer, sample.GeneratingChunkColumns);
            WriteField(writer, buffer, sample.NetworkSentBytesDelta);
            WriteField(writer, buffer, sample.NetworkReceivedBytesDelta);
            WriteField<double>(writer, buffer, sample.ProfilerOwnWorkMs);
            writer.Write('\n');
        }
    }

    private static void WriteField<T>(TextWriter writer, Span<char> buffer, T? value)
        where T : struct, ISpanFormattable
    {
        writer.Write(',');
        if (value.HasValue) WriteValue(writer, buffer, value.GetValueOrDefault());
    }

    private static void WriteValue<T>(TextWriter writer, Span<char> buffer, T value, string? format = null)
        where T : struct, ISpanFormattable
    {
        if (value.TryFormat(buffer, out int written, format, CultureInfo.InvariantCulture))
            writer.Write(buffer[..written]);
        else
            writer.Write(value.ToString(format, CultureInfo.InvariantCulture));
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
