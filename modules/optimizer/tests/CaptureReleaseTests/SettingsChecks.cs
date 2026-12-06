using System.Reflection;
using System.Runtime.CompilerServices;
using NewfiesOptimizer;

static class SettingsChecks
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Run()
    {
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var modType = typeof(RuntimeProfiler).Assembly.GetType("NewfiesOptimizer.OptimizerMod", true)!;
        var mod = Activator.CreateInstance(modType)!;
        var apiField = modType.GetField("api", privateInstance)!;
        var api = DispatchProxy.Create(apiField.FieldType, typeof(SettingsApi));
        var recorder = (SettingsApi)api;
        var config = new OptimizerConfig();
        config.Normalize();
        apiField.SetValue(mod, api);
        modType.GetField("currentConfig", privateInstance)!.SetValue(mod, config);
        var apply = modType.GetMethod("ApplySettings", privateInstance)!;

        string Apply(string json) => (string)apply.Invoke(mod, [json])!;
        if (!Apply("{}").Contains("already match") ||
            !Apply("""{"enabled":true,"entityPolicyInclude":[" game:* "]}""").Contains("already match") ||
            recorder.Writes != 0)
            throw new Exception("Equivalent settings rewrote configuration or touched the runtime.");

        try
        {
            Apply("""{"enabled":false,"assetCacheMaxMiB":31}""");
            throw new Exception("Expected storage failure.");
        }
        catch (TargetInvocationException error) when (error.InnerException is IOException) { }
        if (recorder.Writes != 1 || !config.Enabled || config.EngineOptimizations.AssetCacheMaxMiB == 31)
            throw new Exception("A failed write changed the active configuration.");
        Console.WriteLine("PASS normalized no-op saves skip disk/runtime work and write failure preserves active settings.");
    }
}

public class SettingsApi : DispatchProxy
{
    public int Writes { get; private set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod?.Name != "StoreModConfig")
            throw new InvalidOperationException("Unexpected runtime API call: " + targetMethod?.Name);
        Writes++;
        throw new IOException("Synthetic disk failure.");
    }
}
