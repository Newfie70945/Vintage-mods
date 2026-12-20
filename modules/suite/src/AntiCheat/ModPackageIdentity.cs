using System.IO.Compression;
using System.Text.Json;
using Vintagestory.API.Common;

namespace BlockLogger.AntiCheat;

internal static class ModPackageIdentity
{
    internal static (string Id, string Version, string Name) Read(ZipArchiveEntry entry)
    {
        if (entry.Length is < 2 or > 1024 * 1024)
            throw new InvalidDataException("Invalid modinfo.json size.");
        using var stream = entry.Open();
        using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowTrailingCommas = true });
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Expected a modinfo.json object.");
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in doc.RootElement.EnumerateObject())
        {
            if (field.Name.ToLowerInvariant() is not ("modid" or "name" or "version")) continue;
            if (field.Value.ValueKind != JsonValueKind.String ||
                !values.TryAdd(field.Name, field.Value.GetString()!.Trim()))
                throw new InvalidDataException("Ambiguous or invalid modinfo.json identity.");
        }
        var name = values.GetValueOrDefault("name", "");
        // Vintage Story generates an ID only when the author omitted it.
        if (!values.TryGetValue("modid", out var id))
            id = name.Length == 0 ? "" : ModInfo.ToModID(name);
        return (id, values.GetValueOrDefault("version", ""), name);
    }
}
