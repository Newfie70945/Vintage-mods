using System.Text.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace NewfiesOptimizer;

public sealed partial class OptimizerMod
{
    private OptimizerConfig? currentConfig;
    private bool bridgeActive;
    public const string ControlEvent = "newfiesse:optimizer-control-v1";
    private static readonly JsonSerializerOptions WebJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private object ControlSnapshot() => new {
        available = true, protocol = 1, version = typeof(OptimizerMod).Assembly.GetName().Version?.ToString(3) ?? "unknown", success = true,
        profiling = profiler?.IsRunning ?? false,
        captureAvailable = profiler?.Session != null,
        capabilities = new[] { "dropped-item-clumping", "emotion-search-reuse", "temperature-animation-checks", "crafting-candidate-dedup", "barrel-recipe-memo", "block-update-diagnostics", "scoped-traversal", "entity-query-scratch", "shapeless-recipe-helpers", "capture-clear", "module-reapply", "bounded-barrel-attribute-snapshots", "adaptive-block-budget", "entity-search-reuse", "physics-packet-list-reuse", "despawn-packet-projection", "entity-distance-policies", "waypoint-node-pooling", "attribute-noop-skip" },
        settings = currentConfig == null ? null : new {
            droppedItemClumping=currentConfig.EngineOptimizations.DroppedItemClumping,
            idleFirepitFastPath = currentConfig.EngineOptimizations.IdleFirepitFastPath,
            craftingCandidateDedup=currentConfig.EngineOptimizations.CraftingCandidateDedup,
            blockSimulationAdaptiveBudget=currentConfig.EngineOptimizations.BlockSimulationAdaptiveBudget,
            blockSimulationAdaptiveMaximumMs=currentConfig.EngineOptimizations.BlockSimulationAdaptiveMaximumMs,
            blockSimulationBudget=currentConfig.EngineOptimizations.BlockSimulationBudget,blockSimulationBudgetMs=currentConfig.EngineOptimizations.BlockSimulationBudgetMs,
            barrelMatchCountGuard = currentConfig.EngineOptimizations.BarrelMatchCountGuard,
            barrelRecipeMemo = currentConfig.EngineOptimizations.BarrelRecipeMemo,
            barrelRecipeRescanEvery = currentConfig.EngineOptimizations.BarrelRecipeRescanEvery,
            blockUpdateDiagnostics = currentConfig.EngineOptimizations.BlockUpdateDiagnostics,
            blockUpdateDiagnosticsMs = currentConfig.EngineOptimizations.BlockUpdateDiagnosticsMs,
            barrelIngredientPairing = currentConfig.EngineOptimizations.BarrelIngredientPairing,
            wildBushCallbackFlatten = currentConfig.EngineOptimizations.WildBushCallbackFlatten,
            chunkUnloadStagingReuse = currentConfig.EngineOptimizations.ChunkUnloadStagingReuse,
            nativeBuildLogGuard = currentConfig.EngineOptimizations.NativeBuildLogGuard,
            enabled = currentConfig.Enabled, safeMode = currentConfig.Compatibility.SafeMode,
            collisionGenerationReuse=currentConfig.EngineOptimizations.CollisionGenerationReuse,cachedCollisionGenerationReuse=currentConfig.EngineOptimizations.CachedCollisionGenerationReuse,animationCollisionFlagScan=currentConfig.EngineOptimizations.AnimationCollisionFlagScan,
            collisionTraversalReuse=currentConfig.EngineOptimizations.CollisionTraversalReuse, containerTransitionScan=currentConfig.EngineOptimizations.ContainerTransitionScan, containerTickTraversal=currentConfig.EngineOptimizations.ContainerTickTraversal,
            nearbyEntityListReuse=currentConfig.EngineOptimizations.NearbyEntityListReuse, cuboidEntityListReuse=currentConfig.EngineOptimizations.CuboidEntityListReuse,
            shapelessStackMerge=currentConfig.EngineOptimizations.ShapelessStackMerge, shapelessWildcardMatch=currentConfig.EngineOptimizations.ShapelessWildcardMatch,
            delayedCallbackSnapshotReuse=currentConfig.EngineOptimizations.DelayedCallbackSnapshotReuse, spawnOpportunityListReuse=currentConfig.EngineOptimizations.SpawnOpportunityListReuse, spawnColumnArrayReuse=currentConfig.EngineOptimizations.SpawnColumnArrayReuse,
            blockUpdateListReuse=currentConfig.EngineOptimizations.BlockUpdateListReuse, chunkLoadRequestListReuse=currentConfig.EngineOptimizations.ChunkLoadRequestListReuse, chunkUnloadListReuse=currentConfig.EngineOptimizations.ChunkUnloadListReuse,
            broadcastFilterReuse=currentConfig.EngineOptimizations.BroadcastFilterReuse, entityLifecycleListReuse=currentConfig.EngineOptimizations.EntityLifecycleListReuse,
            aiDistanceThrottle = currentConfig.EngineOptimizations.AiDistanceThrottle,
            distantWanderThrottle = currentConfig.EngineOptimizations.DistantWanderThrottle,
            repulsionDistanceThrottle = currentConfig.EngineOptimizations.RepulsionDistanceThrottle,
            attributeNoOpSkip = currentConfig.EngineOptimizations.AttributeNoOpSkip,
            waypointNodePooling = currentConfig.EngineOptimizations.WaypointNodePooling,
            entityProtectionRadius = currentConfig.EngineOptimizations.EntityProtectionRadius,
            aiDistanceIntervalMs = currentConfig.EngineOptimizations.AiDistanceIntervalMs,
            distantWanderIntervalMs = currentConfig.EngineOptimizations.DistantWanderIntervalMs,
            repulsionDistanceIntervalMs = currentConfig.EngineOptimizations.RepulsionDistanceIntervalMs,
            entityPolicyInclude = currentConfig.EngineOptimizations.EntityPolicyInclude,
            entityPolicyExclude = currentConfig.EngineOptimizations.EntityPolicyExclude,
            onlinePlayerSnapshots = currentConfig.EngineOptimizations.OnlinePlayerSnapshots,
            worldgenRequestReuse = currentConfig.EngineOptimizations.WorldgenRequestReuse,
            saveSnapshotRelease = currentConfig.EngineOptimizations.SaveSnapshotRelease,
            pathQueueLimitFix = currentConfig.EngineOptimizations.PathQueueLimitFix,
            pathMainThreadBudget = currentConfig.EngineOptimizations.PathMainThreadBudget,
            pathMainThreadBudgetMs = currentConfig.EngineOptimizations.PathMainThreadBudgetMs,
            pathMainThreadMaxSearches = currentConfig.EngineOptimizations.PathMainThreadMaxSearches,
            pathMainThreadGraceMs = currentConfig.EngineOptimizations.PathMainThreadGraceMs,
            nearestEntitySearch = currentConfig.EngineOptimizations.NearestEntitySearch,
            interactableEntitySearch = currentConfig.EngineOptimizations.InteractableEntitySearch,
            aiTaskStartDispatch = currentConfig.EngineOptimizations.AiTaskStartDispatch,
            aiFilterDispatch = currentConfig.EngineOptimizations.AiFilterDispatch,
            despawnPacketProjection = currentConfig.EngineOptimizations.DespawnPacketProjection,
            physicsPacketListReuse = currentConfig.EngineOptimizations.PhysicsPacketListReuse,
            temperatureAnimationChecks = currentConfig.EngineOptimizations.TemperatureAnimationChecks,
            despawnCleanupTimings = currentConfig.EngineOptimizations.DespawnCleanupTimings,
            listenerRegistrationIndex = currentConfig.EngineOptimizations.ListenerRegistrationIndex,
            entityLoadedDispatchReuse = currentConfig.EngineOptimizations.EntityLoadedDispatchReuse,
            entityDespawnDispatchReuse = currentConfig.EngineOptimizations.EntityDespawnDispatchReuse,
            emotionSearchReuse = currentConfig.EngineOptimizations.EmotionSearchReuse,
            repulseDelegateReuse = currentConfig.EngineOptimizations.RepulseDelegateReuse,
            nearbyPlayerQueries = currentConfig.EngineOptimizations.NearbyPlayerQueries,
            minimumNearbyClients = currentConfig.EngineOptimizations.MinimumNearbyClients,
            bulkStreamReads = currentConfig.EngineOptimizations.BulkStreamReads,
            assetCompressionCache = currentConfig.EngineOptimizations.AssetCompressionCache,
            assetCacheMaxMiB = currentConfig.EngineOptimizations.AssetCacheMaxMiB },
        modules = CurrentModules(), counters = CurrentCounters(),
        status = Status()
    };
    private void OnSuiteControl(string name, ref EnumHandling handling, IAttribute data)
    {
        if(!bridgeActive || data is not ITreeAttribute tree) return;
        bool success=true; string message="Optimizer status refreshed.";
        try
        {
            switch(tree.GetString("operation","get"))
            {
                case "get": break;
                case "set": message = ApplySettings(tree.GetString("settings","{}")); break;
                case "reapply":
                    ReapplyModules(RequireEditableConfig());
                    message = "Current settings reapplied. Check actual module states below.";
                    break;
                case "profile-start": message=profiler?.Start() ?? "Profiler unavailable."; success=profiler?.IsRunning==true; break;
                case "profile-stop": message=profiler?.Stop() ?? "Profiler unavailable."; break;
                case "export": message=profiler?.QueueExport() ?? "Profiler unavailable."; break;
                case "capture-clear":
                    var cleared = profiler?.ClearCapture() ?? (Success: false, Message: "Profiler unavailable.");
                    success = cleared.Success; message = cleared.Message; break;
                default: throw new ArgumentException("Unsupported optimizer operation.");
            }
        }
        catch(Exception error) { success=false; message=error is ArgumentException or InvalidOperationException ? error.Message : "Optimizer operation failed ("+error.GetType().Name+"). Existing saved settings and module diagnostics should be checked."; }
        tree.SetString("snapshot",JsonSerializer.Serialize(ControlSnapshot(),WebJson));
        tree.SetBool("success",success); tree.SetString("message",message);
    }
    private static string[] Patterns(JsonElement value)
    {
        if(value.ValueKind!=JsonValueKind.Array||value.GetArrayLength()>64)throw new ArgumentException("Entity code patterns must be an array of at most 64 strings.");
        var list=new List<string>();
        foreach(var pattern in value.EnumerateArray())
        {
            if(pattern.ValueKind!=JsonValueKind.String)throw new ArgumentException("Entity patterns must be strings.");
            string text=pattern.GetString()!.Trim();
            if(text.Length==0||text.Length>160||text.Any(c=>char.IsControl(c)||char.IsWhiteSpace(c))||!text.Contains(':'))throw new ArgumentException("Use qualified entity code patterns such as game:hare-*.");
            list.Add(text);
        }
        return list.ToArray();
    }
    // Called synchronously on the game thread by the authenticated Suite bridge.
    private string ApplySettings(string json)
    {
        var config = RequireEditableConfig();
        string previous = JsonSerializer.Serialize(config);
        var candidate = JsonSerializer.Deserialize<OptimizerConfig>(previous)!;
        using var doc=JsonDocument.Parse(json);
        if(doc.RootElement.ValueKind != JsonValueKind.Object) throw new ArgumentException("Settings must be an object.");
        foreach(var item in doc.RootElement.EnumerateObject())
        {
            bool B() => item.Value.ValueKind is JsonValueKind.True or JsonValueKind.False ? item.Value.GetBoolean() : throw new ArgumentException(item.Name+" must be boolean.");
            int N(int min,int max) => item.Value.TryGetInt32(out int value) && value>=min && value<=max ? value : throw new ArgumentException(item.Name+" is out of range.");
            switch(item.Name)
            {
                case "droppedItemClumping": candidate.EngineOptimizations.DroppedItemClumping=B(); break;
                case "enabled": candidate.Enabled=B(); break;
                case "aiDistanceThrottle": candidate.EngineOptimizations.AiDistanceThrottle=B(); break;
                case "distantWanderThrottle": candidate.EngineOptimizations.DistantWanderThrottle=B(); break;
                case "repulsionDistanceThrottle": candidate.EngineOptimizations.RepulsionDistanceThrottle=B(); break;
                case "attributeNoOpSkip": candidate.EngineOptimizations.AttributeNoOpSkip=B(); break;
                case "waypointNodePooling": candidate.EngineOptimizations.WaypointNodePooling=B(); break;
                case "entityProtectionRadius": candidate.EngineOptimizations.EntityProtectionRadius=N(48,256); break;
                case "aiDistanceIntervalMs": candidate.EngineOptimizations.AiDistanceIntervalMs=N(100,1000); break;
                case "distantWanderIntervalMs": candidate.EngineOptimizations.DistantWanderIntervalMs=N(250,10000); break;
                case "repulsionDistanceIntervalMs": candidate.EngineOptimizations.RepulsionDistanceIntervalMs=N(50,500); break;
                case "entityPolicyInclude": candidate.EngineOptimizations.EntityPolicyInclude=Patterns(item.Value); break;
                case "entityPolicyExclude": candidate.EngineOptimizations.EntityPolicyExclude=Patterns(item.Value); break;
                case "idleFirepitFastPath": candidate.EngineOptimizations.IdleFirepitFastPath=B(); break;
                case "craftingCandidateDedup": candidate.EngineOptimizations.CraftingCandidateDedup=B(); break;
                case "blockSimulationAdaptiveBudget": candidate.EngineOptimizations.BlockSimulationAdaptiveBudget=B(); break;
                case "blockSimulationAdaptiveMaximumMs": candidate.EngineOptimizations.BlockSimulationAdaptiveMaximumMs=N(1,20); break;
                case "blockSimulationBudget": candidate.EngineOptimizations.BlockSimulationBudget=B(); break;
                case "blockSimulationBudgetMs": candidate.EngineOptimizations.BlockSimulationBudgetMs=N(1,20); break;
                case "barrelMatchCountGuard": candidate.EngineOptimizations.BarrelMatchCountGuard=B(); break;
                case "barrelRecipeMemo": candidate.EngineOptimizations.BarrelRecipeMemo=B(); break;
                case "barrelRecipeRescanEvery": candidate.EngineOptimizations.BarrelRecipeRescanEvery=N(2,100); break;
                case "blockUpdateDiagnostics": candidate.EngineOptimizations.BlockUpdateDiagnostics=B(); break;
                case "blockUpdateDiagnosticsMs": candidate.EngineOptimizations.BlockUpdateDiagnosticsMs=N(10,1000); break;
                case "barrelIngredientPairing": candidate.EngineOptimizations.BarrelIngredientPairing=B(); break;
                case "wildBushCallbackFlatten": candidate.EngineOptimizations.WildBushCallbackFlatten=B(); break;
                case "chunkUnloadStagingReuse": candidate.EngineOptimizations.ChunkUnloadStagingReuse=B(); break;
                case "nativeBuildLogGuard": candidate.EngineOptimizations.NativeBuildLogGuard=B(); break;
                case "collisionGenerationReuse": candidate.EngineOptimizations.CollisionGenerationReuse=B(); break;
                case "cachedCollisionGenerationReuse": candidate.EngineOptimizations.CachedCollisionGenerationReuse=B(); break;
                case "animationCollisionFlagScan": candidate.EngineOptimizations.AnimationCollisionFlagScan=B(); break;
                case "collisionTraversalReuse": candidate.EngineOptimizations.CollisionTraversalReuse=B(); break;
                case "containerTransitionScan": candidate.EngineOptimizations.ContainerTransitionScan=B(); break;
                case "containerTickTraversal": candidate.EngineOptimizations.ContainerTickTraversal=B(); break;
                case "nearbyEntityListReuse": candidate.EngineOptimizations.NearbyEntityListReuse=B(); break;
                case "cuboidEntityListReuse": candidate.EngineOptimizations.CuboidEntityListReuse=B(); break;
                case "shapelessStackMerge": candidate.EngineOptimizations.ShapelessStackMerge=B(); break;
                case "shapelessWildcardMatch": candidate.EngineOptimizations.ShapelessWildcardMatch=B(); break;
                case "delayedCallbackSnapshotReuse": candidate.EngineOptimizations.DelayedCallbackSnapshotReuse=B(); break;
                case "spawnOpportunityListReuse": candidate.EngineOptimizations.SpawnOpportunityListReuse=B(); break;
                case "spawnColumnArrayReuse": candidate.EngineOptimizations.SpawnColumnArrayReuse=B(); break;
                case "blockUpdateListReuse": candidate.EngineOptimizations.BlockUpdateListReuse=B(); break;
                case "chunkLoadRequestListReuse": candidate.EngineOptimizations.ChunkLoadRequestListReuse=B(); break;
                case "chunkUnloadListReuse": candidate.EngineOptimizations.ChunkUnloadListReuse=B(); break;
                case "broadcastFilterReuse": candidate.EngineOptimizations.BroadcastFilterReuse=B(); break;
                case "entityLifecycleListReuse": candidate.EngineOptimizations.EntityLifecycleListReuse=B(); break;
                case "safeMode": candidate.Compatibility.SafeMode=B(); break;
                case "worldgenRequestReuse": candidate.EngineOptimizations.WorldgenRequestReuse=B(); break;
                case "saveSnapshotRelease": candidate.EngineOptimizations.SaveSnapshotRelease=B(); break;
                case "pathQueueLimitFix": candidate.EngineOptimizations.PathQueueLimitFix=B(); break;
                case "pathMainThreadBudget": candidate.EngineOptimizations.PathMainThreadBudget=B(); break;
                case "pathMainThreadBudgetMs": candidate.EngineOptimizations.PathMainThreadBudgetMs=N(1,10); break;
                case "pathMainThreadMaxSearches": candidate.EngineOptimizations.PathMainThreadMaxSearches=N(1,8); break;
                case "pathMainThreadGraceMs": candidate.EngineOptimizations.PathMainThreadGraceMs=N(0,5000); break;
                case "nearestEntitySearch": candidate.EngineOptimizations.NearestEntitySearch=B(); break;
                case "interactableEntitySearch": candidate.EngineOptimizations.InteractableEntitySearch=B(); break;
                case "aiTaskStartDispatch": candidate.EngineOptimizations.AiTaskStartDispatch=B(); break;
                case "aiFilterDispatch": candidate.EngineOptimizations.AiFilterDispatch=B(); break;
                case "despawnPacketProjection": candidate.EngineOptimizations.DespawnPacketProjection=B(); break;
                case "physicsPacketListReuse": candidate.EngineOptimizations.PhysicsPacketListReuse=B(); break;
                case "temperatureAnimationChecks": candidate.EngineOptimizations.TemperatureAnimationChecks=B(); break;
                case "despawnCleanupTimings": candidate.EngineOptimizations.DespawnCleanupTimings=B(); break;
                case "listenerRegistrationIndex": candidate.EngineOptimizations.ListenerRegistrationIndex=B(); break;
                case "entityLoadedDispatchReuse": candidate.EngineOptimizations.EntityLoadedDispatchReuse=B(); break;
                case "entityDespawnDispatchReuse": candidate.EngineOptimizations.EntityDespawnDispatchReuse=B(); break;
                case "emotionSearchReuse": candidate.EngineOptimizations.EmotionSearchReuse=B(); break;
                case "repulseDelegateReuse": candidate.EngineOptimizations.RepulseDelegateReuse=B(); break;
                case "onlinePlayerSnapshots": candidate.EngineOptimizations.OnlinePlayerSnapshots=B(); break;
                case "nearbyPlayerQueries": candidate.EngineOptimizations.NearbyPlayerQueries=B(); break;
                case "minimumNearbyClients": candidate.EngineOptimizations.MinimumNearbyClients=N(0,4096); break;
                case "bulkStreamReads": candidate.EngineOptimizations.BulkStreamReads=B(); break;
                case "assetCompressionCache": candidate.EngineOptimizations.AssetCompressionCache=B(); break;
                case "assetCacheMaxMiB": candidate.EngineOptimizations.AssetCacheMaxMiB=N(1,32); break;
                default: throw new ArgumentException("Unknown optimizer setting: "+item.Name);
            }
        }
        candidate.Normalize();
        if (string.Equals(previous, JsonSerializer.Serialize(candidate), StringComparison.Ordinal))
            return "Settings already match the saved configuration.";

        // Persist before touching active patches. A storage failure leaves the runtime unchanged.
        api!.StoreModConfig(candidate, "optimizer.json");
        ReapplyModules(config, candidate);
        return "Settings saved and engine modules reapplied. Check actual module states below.";
    }

    private OptimizerConfig RequireEditableConfig()
    {
        if (api is null || currentConfig is null)
            throw new InvalidOperationException("Optimizer configuration is unavailable; inspect the server log.");
        if (profiler?.IsRunning == true)
            throw new InvalidOperationException("Stop the optimizer capture before changing modules.");
        return currentConfig;
    }

    private void ReapplyModules(OptimizerConfig config, OptimizerConfig? saved = null)
    {
        droppedItems?.Dispose();
        droppedItems = null;
        optimizations?.Dispose();
        optimizations = null;
        if (saved is not null)
        {
            config.Enabled = saved.Enabled;
            config.EngineOptimizations = saved.EngineOptimizations;
            config.Compatibility.SafeMode = saved.Compatibility.SafeMode;
        }
        try
        {
            optimizations = new(api!, config);
            StartDroppedItems();
        }
        finally
        {
            if (profiler != null)
            {
                profiler.ExternalModules = CurrentModules;
                profiler.ExternalCounters = CurrentCounters;
            }
        }
    }
}
