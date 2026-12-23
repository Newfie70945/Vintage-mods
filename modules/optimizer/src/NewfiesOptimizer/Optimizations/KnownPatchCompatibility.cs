using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using HarmonyLib;

namespace NewfiesOptimizer.Optimizations;

// Exceptions identify an audited target, patch kind, owner, handler AND binary.
// They do not grant a mod owner permission to patch other dependencies. Hashing
// happens once per loaded assembly; recurring compatibility checks do no file I/O.
public static class KnownPatchCompatibility
{
    public const string ArlOwner = "ARL (Ignore this, look at stacktrace instead! in 99.9% cases the crash is not related to ARL)";
    private sealed record Identity(string Hash);
    private static readonly ConditionalWeakTable<Assembly, Identity> identities = new();
    private const string Walkable = "1daaa4b1a69c270c7ccefd5aa4730820313f119d4584c67a2e312db4e8b425c6";
    private const string GeneLib = "29773f973b482186b55464d6819b9b8a136c7e2f57a8fb02c2d2db6dfe6ef6a2";
    private const string Suite = "7da05293c81202193b588e42c284ca26b0afa2003540fe7fdb57dd6153d161ca";
    private const string Suite154 = "2917fb3b2955e528904a886bb4d2926fb6c3e3632ef25d5caccf6fc22fe961b3";
    private const string Suite155 = "50ab5f35dca8e120334016061a188a5431284cabbe9e38c39ba2e789c7d7d3f8";
    private const string Suite156 = "7543c94595f4a1826e1e8a6db00dacb77a327ceee16e5373af2d71c1719f350c";
    private const string Suite156Admin = "4f222ce8b64262296d12c2773a6c4adf78f5631a27a50e022ceea90d5816ba23";
    private const string Suite156PerformancePreview = "ef42e3de287ebf89f5aee3d7beb9a520aace165f0defb9f8559db6a126832cd7";
    private const string Suite157 = "e5b474fbfbb421d03d74c101d856820da15884975dc0abba8d360b4d86c4b829";
    private const string Suite158 = "9af498361eea6033fc6c2bbb4a5eb0f39282eb7f0b0c312269dbd0f3a50a1db5";
    private const string Suite158Console = "83e37461861c4c53b69431e4644d90141ec42834ab02a46c05da4c125daafe2e";
    private const string Suite159 = "0080167c47f35b798b661cb17cad1a76e0cc2ab9c07839183b7f7fa29a7a7574";
    private const string Suite160 = "d8cf978e4d9e6a88591f654f17bc2e471e05df66a69911ddc33bd1a509eaede7";
    private const string Suite156Recovery = "59221fa86860df79a07e4515c68c0d98a94d15334d270d6db5b46f71bc39d94b";
    private const string Suite156PanelKits = "5ad5fa61b0e3086fffb44c148091b320acde06d7d70d324a02468695c7599fe4";
    private static readonly string[] Arl = [
        "8fa22db982ab466446e241a62d66f04be694d351ee2ee693f0dab494ed70a010", // 3.2.0
        "817ee5f024bbde2b8be218a65e368a3f3ce9acbe7494bf9678fbf762d79ee2b5", // 3.1.5
        "df96de712ce8bc543b077fb302ca13b1e07d7ced9a4503fd81b0c7393de25b00"  // 3.1.4
    ];

    public static bool Allows(string module, MethodBase target, Patch patch, string kind)
    {
        try
        {
            string? handlerType = null, handler = null, expectedHash = null;
            if (module == "assetCompressionCache" && kind == "postfix" && patch.owner == "sekelsta.genelib" &&
                target.DeclaringType?.FullName == "Vintagestory.Server.ServerMain" && target.Name == "SendServerAssets")
                (handlerType, handler, expectedHash) = ("Genelib.GenelibSystem", "SendServerAssets_Postfix", GeneLib);
            else if (module == "collisionTraversalReuse" && kind == "postfix" && patch.owner == "walkableentities.runtime" &&
                target.DeclaringType?.FullName == "Vintagestory.API.MathTools.CollisionTester" && target.Name == "ApplyTerrainCollision")
                (handlerType, handler, expectedHash) = ("WalkableEntities.MovingFrame", "Terrain", Walkable);
            else if (module == "repulseDelegateReuse" && kind == "prefix" && patch.owner == "walkableentities.runtime" &&
                target.DeclaringType?.FullName == "Vintagestory.GameContent.EntityBehaviorRepulseAgents" && target.Name == "WalkEntity")
                (handlerType, handler, expectedHash) = ("WalkableEntities.MovingFrame", "Repulse", Walkable);
            else if (module == "blockUpdateListReuse" && kind == "prefix" && patch.owner == "newfies.serveressentials.anticheat.oreshield" &&
                target.DeclaringType?.FullName == "Vintagestory.Server.ServerMain" && target.Name == "SendSetBlocksPacket")
                (handlerType, handler, expectedHash) = ("BlockLogger.AntiCheat.OreShieldService", "BeforeSetBlocksPacket", Suite);
            else if (module == "idleFirepitFastPath" && kind == "transpiler" &&
                (patch.owner == ArlOwner || patch.owner == "attributerenderinglibrary") &&
                target.DeclaringType?.FullName == "Vintagestory.GameContent.BlockEntityFirepit" &&
                target.Name is "canHeatInput" or "canHeatOutput" or "canSmeltInput" or "canSmelt" or "getCombustibleOpts")
                (handlerType, handler) = ("AttributeRenderingLibrary.HarmonyPatches.AttributeRedirectionPatch", "Transpiler");
            if (handlerType == null) return false;
            var method = patch.PatchMethod;
            if (method.DeclaringType?.FullName != handlerType || method.Name != handler) return false;
            string hash = identities.GetValue(method.Module.Assembly, Identify).Hash;
            return expectedHash != null ? (hash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase) ||
                (expectedHash == Suite && (hash.Equals(Suite154, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite155, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite156, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite156Admin, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite156PerformancePreview, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite157, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite160, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite159, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite158Console, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite158, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite156Recovery, StringComparison.OrdinalIgnoreCase) || hash.Equals(Suite156PanelKits, StringComparison.OrdinalIgnoreCase)))) :
                Arl.Contains(hash, StringComparer.OrdinalIgnoreCase);
        }
        catch { return false; } // Unverifiable/unknown handlers retain the normal conflict gate.
    }

    private static Identity Identify(Assembly assembly)
    {
        try { using var file = File.OpenRead(assembly.Location); return new(Convert.ToHexString(SHA256.HashData(file))); }
        catch { return new(""); }
    }
}
