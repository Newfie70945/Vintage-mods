using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using BlockLogger.Services;

namespace BlockLogger.AntiCheat;

// Preserve the source document separately from the validated runtime model.
// Write only changed settings, never a lossy reconstruction of an imported file.
internal sealed class AntiCheatSettingsStore
{
    private readonly string path;
    private byte[] original;
    private JsonObject baseline;
    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private AntiCheatSettingsStore(string path, byte[] original, AntiCheatConfig config)
    {
        this.path = path;
        this.original = original;
        baseline = Snapshot(config);
    }

    private static JsonObject Snapshot(AntiCheatConfig config) =>
        JsonSerializer.SerializeToNode(config)!.AsObject();

    private static JsonObject Parse(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes));
        var root = JsonNode.Parse(reader.ReadToEnd(), new JsonNodeOptions { PropertyNameCaseInsensitive = true },
            new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip,
                AllowDuplicateProperties = false })!.AsObject();
        _ = root.Count; // Resolve case-insensitive key collisions before making changes.
        return root;
    }

    internal static AntiCheatConfig Load(ConfigMigrationService.MigrationProbe probe)
    {
        var bytes = File.ReadAllBytes(probe.SourcePath);
        if (probe.NeedsMigration && !File.ReadAllBytes(probe.BackupPath).AsSpan().SequenceEqual(bytes))
            throw new InvalidDataException("Anti-cheat configuration changed after backup. Restart to retry.");

        var root = Parse(bytes);
        var config = Newtonsoft.Json.JsonConvert.DeserializeObject<AntiCheatConfig>(
            root.ToJsonString(), new Newtonsoft.Json.JsonSerializerSettings
            {
                TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None,
                MetadataPropertyHandling = Newtonsoft.Json.MetadataPropertyHandling.Ignore,
                // Do not append stock entries to an administrator's explicit lists.
                ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace
            });
        if (config == null || root["SchemaVersion"] == null || config.SchemaVersion != probe.SourceVersion)
            throw new InvalidDataException("Anti-cheat configuration version changed during load.");
        config.Clamp();
        config.SettingsStore = new AntiCheatSettingsStore(probe.SourcePath, bytes, config);
        return config;
    }

    private void CheckSource()
    {
        if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(original))
            throw new IOException("Anti-cheat configuration changed on disk. Restart before editing.");
    }

    internal void Save(AntiCheatConfig config)
    {
        CheckSource();
        var root = Parse(original);
        var next = Snapshot(config);
        bool changed = false;
        foreach (var (key, value) in next)
        {
            // The initial snapshot already contains the new schema. Compare the
            // on-disk version separately so the migration is committed exactly once.
            if (key == nameof(AntiCheatConfig.SchemaVersion))
            {
                if (JsonNode.DeepEquals(root[key], value)) continue;
            }
            else if (JsonNode.DeepEquals(baseline[key], value)) continue;

            // Never silently strip fields from a nested rule, profile or fingerprint.
            if (root[key] is JsonArray or JsonObject)
                root[key]!.Deserialize(typeof(AntiCheatConfig).GetProperty(key)!.PropertyType, Strict);
            root[key] = value?.DeepClone();
            changed = true;
        }
        if (!changed) return;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(root, new JsonSerializerOptions { WriteIndented = true });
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
