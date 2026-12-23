using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BlockLogger.AntiCheat;

// Schema 63 is newer than our full model. Only patch explicitly supported policy
// sections. Never pass the clamped schema 62 object to the normal config writer.
internal sealed class Schema63PolicyStore
{
    private readonly string path;
    private byte[] original;
    private JsonObject baseline;
    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal Schema63PolicyStore(string path, byte[] original, AntiCheatConfig config)
    {
        this.path = path;
        this.original = original;
        baseline = Snapshot(config);
    }

    private static JsonObject Snapshot(AntiCheatConfig c) => JsonSerializer.SerializeToNode(new
    {
        c.ForbiddenModIds, c.ForbiddenFingerprints, c.BlacklistProfiles,
        c.ActiveBlacklistProfileId, c.FingerprintReleaseDepth, c.ConsequenceRules
    })!.AsObject();

    private void CheckSource()
    {
        if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(original))
            throw new IOException("Anti-cheat configuration changed on disk. Restart before editing.");
    }

    internal void Save(AntiCheatConfig config)
    {
        CheckSource();
        using var stream = new MemoryStream(original);
        using var reader = new StreamReader(stream);
        var root = JsonNode.Parse(reader.ReadToEnd(), new JsonNodeOptions { PropertyNameCaseInsensitive = true },
            new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip })!.AsObject();
        if (root["SchemaVersion"]?.GetValue<int>() != 63) throw new InvalidDataException("Expected schema 63.");
        var next = Snapshot(config);
        bool changed = false;
        foreach (var (key, value) in next)
        {
            if (JsonNode.DeepEquals(baseline[key], value)) continue;
            // Refuse to replace nested data that cannot be represented by this build.
            if (root[key] is JsonNode prior)
                prior.Deserialize(typeof(AntiCheatConfig).GetProperty(key)!.PropertyType, Strict);
            root[key] = value?.DeepClone();
            changed = true;
        }
        if (!changed) return;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(root, new JsonSerializerOptions { WriteIndented = true });
        var folder = Path.Combine(Path.GetDirectoryName(path)!, "backups");
        Directory.CreateDirectory(folder);
        string backup = Path.Combine(folder, "NewfiesAntiCheat.before-blacklist-v63.json");
        if (!File.Exists(backup)) File.Copy(path, backup, false);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                output.Write(bytes);
                output.Flush(true);
            }
            CheckSource();
            File.Replace(temp, path, null);
            original = bytes;
            baseline = next;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
