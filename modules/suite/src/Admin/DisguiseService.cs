using System;
using System.Collections.Generic;
using System.Linq;
using BlockLogger.Services;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace BlockLogger.Admin;

/// <summary>
/// Pure rules for <c>/disguise</c>, kept free of the game API so they can be tested.
/// </summary>
public static class DisguiseRules
{
    public const string Marker = "nsDisguise";
    public const string OwnerKey = "nsDisguiseOwner";
    /// <summary>Disguise entities alive at once. Each is a real world entity, so this bounds the cost of misuse.</summary>
    public const int MaximumConcurrent = 4;
    /// <summary>Minimum time between disguise changes by one admin.</summary>
    public const int CooldownMs = 2000;

    /// <summary>"cow" becomes "game:cow"; a code that already has a domain is kept. Returns "" for unusable input.</summary>
    public static string NormalizeCode(string? input)
    {
        string text = (input ?? "").Trim().ToLowerInvariant();
        if (text.Length == 0 || text.Length > 100 || text.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return "";
        if (text.Count(c => c == ':') > 1 || text.StartsWith(':') || text.EndsWith(':')) return "";
        return text.Contains(':') ? text : "game:" + text;
    }

    /// <summary>Animation to play for a horizontal speed in blocks per second.</summary>
    public static string PickAnimation(double blocksPerSecond) =>
        blocksPerSecond < 0.4 ? "idle" : blocksPerSecond < 3.5 ? "walk" : "run";

    /// <summary>Real players are never a valid disguise.</summary>
    public static bool IsForbidden(string code) =>
        code.EndsWith(":player", StringComparison.Ordinal) || code.Contains("player-", StringComparison.Ordinal);

    /// <summary>Case-insensitive search over entity codes, best matches (shortest) first.</summary>
    public static List<string> Search(IEnumerable<string> codes, string filter, int limit)
    {
        string f = (filter ?? "").Trim().ToLowerInvariant();
        return codes.Where(c => !IsForbidden(c) && (f.Length == 0 || c.ToLowerInvariant().Contains(f)))
            .OrderBy(c => c.Length).ThenBy(c => c, StringComparer.Ordinal).Take(Math.Max(1, limit)).ToList();
    }

    /// <summary>
    /// Resolves what an admin typed against the registered codes: an exact code wins, otherwise a single unique
    /// partial match is accepted. Anything ambiguous is reported instead of guessed.
    /// </summary>
    public static string Resolve(IReadOnlyCollection<string> registered, string input, out List<string> candidates)
    {
        candidates = new List<string>();
        string normalized = NormalizeCode(input);
        if (normalized.Length > 0 && registered.Contains(normalized, StringComparer.OrdinalIgnoreCase) && !IsForbidden(normalized))
            return normalized;
        candidates = Search(registered, (input ?? "").Trim(), 12);
        return candidates.Count == 1 ? candidates[0] : "";
    }
}

/// <summary>
/// Admin-only disguise. Vintage Story cannot re-skin another player's model from the server, so the disguise is a real
/// entity that follows the admin's position and facing every few ticks while the admin is hidden (suite ghost mode).
/// Consequences, by design: the admin is in spectator mode while disguised, and the entity is a normal world entity
/// (it is removed on disguise-off, disconnect, shutdown, or when its saved chunk loads after a crash).
/// </summary>
public sealed class DisguiseService : IDisposable
{
    private const int FollowIntervalMs = 50;
    private const int MaximumNameLength = 100;

    private readonly ICoreServerAPI api;
    private readonly AdminService admin;
    private readonly object gate = new();
    private readonly Dictionary<string, State> states = new(StringComparer.OrdinalIgnoreCase);
    private long tickListener = -1;
    private readonly long straySweep;
    private bool disposed;
    private readonly Dictionary<string, long> lastChangeAt = new(StringComparer.OrdinalIgnoreCase);

    private sealed class State
    {
        public string EntityCode = "";
        public long EntityId;
        public AdminService.AdminGhostState? OwnedGhost;
        public int Respawns;
        public double LastX, LastZ;
        public long LastAtMs;
        public bool HasLast;
        public string Animation = "";
    }

    public DisguiseService(ICoreServerAPI api, AdminService admin)
    {
        this.api = api;
        this.admin = admin;
        api.Event.OnEntityLoaded += OnEntityLoaded;
        api.Event.OnPlayerInteractEntity += OnPlayerInteractEntity;
        // Entities saved with the world after a crash are removed once the world is running.
        straySweep = api.Event.RegisterCallback(_ => RemoveStrayDisguises(), 20_000);
    }

    public List<string> RegisteredCodes() => api.World.EntityTypes
        .Select(type => type.Code?.ToString())
        .OfType<string>()
        .Where(code => code.Length > 0 && code.Length <= MaximumNameLength)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public string Enable(IServerPlayer player, string input, bool hidePlayer, out bool success)
    {
        success = false;
        if (disposed || player?.Entity == null || string.IsNullOrWhiteSpace(player.PlayerUID))
            return "Disguise is unavailable for this player.";

        long now = Environment.TickCount64;
        lock (gate)
        {
            if (lastChangeAt.TryGetValue(player.PlayerUID, out long previousChange) && now - previousChange < DisguiseRules.CooldownMs)
                return "Wait a moment before changing your disguise again.";
            if (!states.ContainsKey(player.PlayerUID) && states.Count >= DisguiseRules.MaximumConcurrent)
                return $"{DisguiseRules.MaximumConcurrent} disguises are already active. Ask another admin to use /disguise off first.";
        }

        var registered = RegisteredCodes();
        string code;
        if (registered.Count > 0)
        {
            code = DisguiseRules.Resolve(registered, input, out List<string> candidates);
            if (code.Length == 0)
                return candidates.Count == 0
                    ? $"No entity type matches '{input}'. Try /disguise list <part of a name>."
                    : "Several entity types match, be more specific: " + string.Join(", ", candidates.Take(12));
        }
        else
        {
            // The type list could not be read; fall back to asking the game for the exact code.
            code = DisguiseRules.NormalizeCode(input);
            if (code.Length == 0 || DisguiseRules.IsForbidden(code)) return "That is not a valid entity code. Example: /disguise game:chicken-hen";
        }

        if (!EntityPositionResolver.TryGetPose(player.Entity, out double x, out double y, out double z, out int dimension, out float yaw, out _))
            return "Your position could not be read, so the disguise was not created.";

        Entity? entity = Spawn(code, x, y, z, dimension, yaw, player.PlayerUID, out string error);
        if (entity == null) return error;

        State? previous;
        lock (gate) states.TryGetValue(player.PlayerUID, out previous);
        var originalGhost = admin.GetGhostState(player.PlayerUID);
        var ownedGhost = ReferenceEquals(previous?.OwnedGhost, originalGhost) ? originalGhost : null;
        try
        {
            EnsureTickListener();
            if (hidePlayer && originalGhost == null)
            {
                string message = admin.ToggleGhost(player, "disguise");
                ownedGhost = admin.GetGhostState(player.PlayerUID);
                if (ownedGhost == null)
                {
                    RemoveEntity(entity.EntityId);
                    StopTickListenerIfIdle();
                    return message + " Use /disguise <entity> visible to show both models.";
                }
            }
            else if (!hidePlayer && ownedGhost != null)
            {
                if (!RestoreOwnedGhost(player, ownedGhost))
                {
                    RemoveEntity(entity.EntityId);
                    return "Ghost mode could not be restored. The existing disguise is still active.";
                }
                ownedGhost = null;
            }
        }
        catch (Exception ex)
        {
            RemoveEntity(entity.EntityId);
            if (originalGhost == null) RestoreOwnedGhost(player, admin.GetGhostState(player.PlayerUID));
            StopTickListenerIfIdle();
            api.Logger.Warning("[ServerEssentials/Disguise] could not update ghost mode: {0}", ex.Message);
            return "The disguise could not be enabled. See the server log.";
        }

        lock (gate)
        {
            states[player.PlayerUID] = new State { EntityCode = code, EntityId = entity.EntityId, OwnedGhost = ownedGhost };
            lastChangeAt[player.PlayerUID] = now;
        }
        if (previous != null) RemoveEntity(previous.EntityId);
        success = true;
        admin.Audit(player.PlayerName, "disguise-on", player.PlayerUID, player.PlayerName, "Disguised as " + code, "ingame");
        bool ghosted = admin.GetGhostState(player.PlayerUID) != null;
        string note = ghosted ? DescribeHideSupport(player) : "";
        return $"You are disguised as {code}." + (ghosted ? " Ghost mode is active, so you cannot interact." : "") +
               note + " The entity follows your position. Use /disguise off to remove it.";
    }

    private bool RestoreOwnedGhost(IServerPlayer player, AdminService.AdminGhostState? ownedGhost)
    {
        if (ownedGhost == null || !ReferenceEquals(admin.GetGhostState(player.PlayerUID), ownedGhost)) return false;
        try
        {
            admin.ToggleGhost(player, "disguise");
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[ServerEssentials/Disguise] restoring ghost mode: {0}", ex.Message);
        }
        return !ReferenceEquals(admin.GetGhostState(player.PlayerUID), ownedGhost);
    }

    /// <summary>
    /// Ghost hiding needs a client that advertises support. Say how many online players may still see the real model,
    /// so the admin knows whether the disguise will hold up in front of them.
    /// </summary>
    private string DescribeHideSupport(IServerPlayer self)
    {
        try
        {
            int unsupported = api.World.AllOnlinePlayers.OfType<IServerPlayer>()
                .Count(p => !string.Equals(p.PlayerUID, self.PlayerUID, StringComparison.OrdinalIgnoreCase) &&
                            !BlockLogger.AntiCheat.GhostVisibilityCompatibilityRegistry.IsSafe(p.PlayerUID));
            return unsupported == 0 ? "" : $" {unsupported} online player(s) use a client without ghost-hide support and may still see your real model next to the disguise.";
        }
        catch { return ""; }
    }

    public string Disable(IServerPlayer player, string source = "ingame")
    {
        if (player == null) return "Disguise is unavailable.";
        State? state = RemoveEntityFor(player.PlayerUID);
        if (state == null) return "You are not disguised.";
        bool restoreGhost = RestoreOwnedGhost(player, state.OwnedGhost);
        admin.Audit(player.PlayerName, "disguise-off", player.PlayerUID, player.PlayerName, "Disguise removed", source);
        return "Disguise removed." + (restoreGhost ? " Your previous game mode was restored." : "");
    }

    public void OnPlayerDisconnect(IServerPlayer player)
    {
        if (player == null) return;
        // AdminService restores ghost state itself on disconnect; here only the entity needs to go.
        RemoveEntityFor(player.PlayerUID);
        lock (gate) lastChangeAt.Remove(player.PlayerUID);
    }

    private Entity? Spawn(string code, double x, double y, double z, int dimension, float yaw, string ownerUid, out string error)
    {
        error = "";
        Entity? entity = null;
        try
        {
            EntityProperties? props = api.World.GetEntityType(new AssetLocation(code));
            if (props == null) { error = "That entity type is not registered: " + code; return null; }
            entity = api.World.ClassRegistry.CreateEntity(props);
            if (entity is not EntityAgent || entity is EntityPlayer)
            {
                error = "Choose a creature entity for your disguise.";
                return null;
            }
            SetSpawnPose(entity, x, y, z, dimension, yaw);
            entity.WatchedAttributes.SetBool(DisguiseRules.Marker, true);
            entity.WatchedAttributes.SetString(DisguiseRules.OwnerKey, ownerUid);
            api.World.SpawnEntity(entity);
            StopWandering(entity);
            return entity;
        }
        catch (Exception ex)
        {
            if (entity != null) RemoveEntity(entity.EntityId);
            api.Logger.Warning("[ServerEssentials/Disguise] could not spawn {0}: {1}: {2}", code, ex.GetType().Name, ex.Message);
            error = "The disguise could not be created (" + ex.GetType().Name + "). See the server log.";
            return null;
        }
    }

    private static void SetSpawnPose(Entity entity, double x, double y, double z, int dimension, float yaw)
    {
        entity.Pos.Dimension = dimension;
        SetPose(entity, x, y, z, yaw);
    }

    private static void SetPose(Entity entity, double x, double y, double z, float yaw)
    {
        var pos = entity.Pos;
        pos.SetPos(x, y, z);
        pos.Yaw = yaw;
        pos.Pitch = 0;
        pos.Motion.Set(0, 0, 0);
    }

    private static void StopWandering(Entity entity)
    {
        foreach (var behavior in entity.SidedProperties.Behaviors.ToArray())
        {
            string name = behavior.PropertyName();
            if (name.Contains("taskai", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("pathfind", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("aggro", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("emotionstate", StringComparison.OrdinalIgnoreCase))
                entity.RemoveBehavior(behavior);
        }
    }

    private State? RemoveEntityFor(string uid)
    {
        State? state;
        lock (gate) states.Remove(uid, out state);
        if (state != null) RemoveEntity(state.EntityId);
        StopTickListenerIfIdle();
        return state;
    }

    private void RemoveEntity(long entityId)
    {
        if (entityId == 0) return;
        try
        {
            if (api.World.LoadedEntities.TryGetValue(entityId, out Entity? entity) && entity != null &&
                entity.WatchedAttributes.GetBool(DisguiseRules.Marker, false))
                entity.Die(EnumDespawnReason.Removed);
        }
        catch (Exception ex) { api.Logger.Debug("[ServerEssentials/Disguise] removing entity {0}: {1}", entityId, ex.Message); }
    }

    private void EnsureTickListener()
    {
        lock (gate)
            if (tickListener < 0 && !disposed)
                tickListener = api.Event.RegisterGameTickListener(_ => Follow(), FollowIntervalMs);
    }

    private void StopTickListenerIfIdle()
    {
        lock (gate)
        {
            if (states.Count > 0 || tickListener < 0) return;
            try { api.Event.UnregisterGameTickListener(tickListener); } catch { }
            tickListener = -1;
        }
    }

    private void Follow()
    {
        if (disposed) return;
        List<KeyValuePair<string, State>> snapshot;
        lock (gate) snapshot = states.ToList();
        foreach (var pair in snapshot)
        {
            try
            {
                // Skip entries replaced or removed since the snapshot (for example by a disguise change in this same tick).
                bool current;
                lock (gate) current = states.TryGetValue(pair.Key, out State? live) && ReferenceEquals(live, pair.Value);
                if (!current) continue;
                IServerPlayer? owner = api.World.AllOnlinePlayers.OfType<IServerPlayer>()
                    .FirstOrDefault(p => string.Equals(p.PlayerUID, pair.Key, StringComparison.OrdinalIgnoreCase));
                if (owner?.Entity == null) { RemoveEntityFor(pair.Key); continue; }
                if (!EntityPositionResolver.TryGetPose(owner.Entity, out double x, out double y, out double z, out int dimension, out float yaw, out _)) continue;

                Entity? disguise = null;
                if (api.World.LoadedEntities.TryGetValue(pair.Value.EntityId, out Entity? found) && found != null && found.Alive) disguise = found;
                if (disguise != null && disguise.Pos.Dimension != dimension)
                {
                    // Recreate in the destination dimension so the server registers it in the correct chunk.
                    Entity? replacement = Spawn(pair.Value.EntityCode, x, y, z, dimension, yaw, owner.PlayerUID, out _);
                    if (replacement == null)
                    {
                        Disable(owner, "auto");
                        continue;
                    }
                    pair.Value.EntityId = replacement.EntityId;
                    RemoveEntity(disguise.EntityId);
                    disguise = replacement;
                    pair.Value.HasLast = false;
                    pair.Value.Animation = "";
                }
                if (disguise == null)
                {
                    // Killed or unloaded. Bring it back, but stop after a few failures instead of looping forever.
                    if (pair.Value.Respawns >= 5)
                    {
                        admin.Audit(owner.PlayerName, "disguise-off", owner.PlayerUID, owner.PlayerName, "Disguise entity kept disappearing; removed", "ingame");
                        Disable(owner, "auto");
                        continue;
                    }
                    pair.Value.Respawns++;
                    disguise = Spawn(pair.Value.EntityCode, x, y, z, dimension, yaw, owner.PlayerUID, out _);
                    if (disguise == null) continue;
                    pair.Value.EntityId = disguise.EntityId;
                    pair.Value.Animation = ""; // a new entity has no animation running yet
                }
                SetPose(disguise, x, y, z, yaw);
                MatchAnimation(disguise, pair.Value, x, z);
            }
            catch (Exception ex) { api.Logger.Debug("[ServerEssentials/Disguise] follow tick: {0}", ex.Message); }
        }
    }

    /// <summary>
    /// Plays idle, walk or run on the disguise from how fast the admin is moving. Animation codes differ per entity, so
    /// an unknown code simply does nothing; the call is made by name so a changed animation API cannot break the Suite.
    /// </summary>
    private void MatchAnimation(Entity entity, State state, double x, double z)
    {
        long now = Environment.TickCount64;
        double speed = 0;
        if (state.HasLast && now > state.LastAtMs)
        {
            double dx = x - state.LastX, dz = z - state.LastZ;
            speed = Math.Sqrt(dx * dx + dz * dz) / ((now - state.LastAtMs) / 1000.0);
        }
        state.LastX = x; state.LastZ = z; state.LastAtMs = now; state.HasLast = true;

        string wanted = DisguiseRules.PickAnimation(speed);
        if (wanted == state.Animation) return;
        try
        {
            object? animations = entity.GetType().GetProperty("AnimManager")?.GetValue(entity);
            if (animations == null) return;
            var stringArgument = new[] { typeof(string) };
            if (state.Animation.Length > 0)
                animations.GetType().GetMethod("StopAnimation", stringArgument)?.Invoke(animations, new object[] { state.Animation });
            animations.GetType().GetMethod("StartAnimation", stringArgument)?.Invoke(animations, new object[] { wanted });
            state.Animation = wanted;
        }
        catch (Exception ex) { api.Logger.Debug("[ServerEssentials/Disguise] animation {0}: {1}", wanted, ex.Message); state.Animation = wanted; }
    }

    /// <summary>Nobody else can hit, mount or otherwise use a disguise entity.</summary>
    private void OnPlayerInteractEntity(Entity entity, IPlayer byPlayer, ItemSlot slot, Vec3d hitPosition, int mode, ref EnumHandling handling)
    {
        try
        {
            if (entity != null && entity.WatchedAttributes.GetBool(DisguiseRules.Marker, false)) handling = EnumHandling.PreventDefault;
        }
        catch { }
    }

    private void OnEntityLoaded(Entity entity)
    {
        if (disposed || !entity.WatchedAttributes.GetBool(DisguiseRules.Marker, false)) return;
        api.Event.RegisterCallback(_ => RemoveIfStray(entity), 500);
    }

    private void RemoveIfStray(Entity entity)
    {
        if (disposed || !entity.WatchedAttributes.GetBool(DisguiseRules.Marker, false)) return;
        string owner = entity.WatchedAttributes.GetString(DisguiseRules.OwnerKey, "");
        lock (gate)
            if (states.TryGetValue(owner, out State? state) && state.EntityId == entity.EntityId) return;

        if (api.World.LoadedEntities.TryGetValue(entity.EntityId, out Entity? loaded) && ReferenceEquals(entity, loaded))
            RemoveEntity(entity.EntityId);
    }

    private void RemoveStrayDisguises()
    {
        if (disposed) return;
        try
        {
            foreach (Entity entity in api.World.LoadedEntities.Values.ToArray())
                RemoveIfStray(entity);
        }
        catch (Exception ex) { api.Logger.Debug("[ServerEssentials/Disguise] stray sweep: {0}", ex.Message); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { api.Event.OnEntityLoaded -= OnEntityLoaded; } catch { }
        try { api.Event.OnPlayerInteractEntity -= OnPlayerInteractEntity; } catch { }
        try { api.Event.UnregisterCallback(straySweep); } catch { }
        KeyValuePair<string, State>[] active;
        lock (gate)
        {
            active = states.ToArray();
            states.Clear();
            if (tickListener >= 0) { try { api.Event.UnregisterGameTickListener(tickListener); } catch { } tickListener = -1; }
        }
        foreach (var entry in active)
        {
            RemoveEntity(entry.Value.EntityId);
            if (api.World.PlayerByUid(entry.Key) is IServerPlayer player)
                RestoreOwnedGhost(player, entry.Value.OwnedGhost);
        }
    }
}
