using System.Reflection;
using System.Runtime.Loader;
string game=Environment.GetEnvironmentVariable("VINTAGE_STORY")!;
string dll=Path.GetFullPath(Environment.GetEnvironmentVariable("NSS_ASSEMBLY")!);
AssemblyLoadContext.Default.Resolving+=(ctx,name)=>{
 foreach(var root in new[]{Path.GetDirectoryName(dll)!,game,Path.Combine(game,"Lib"),Path.Combine(game,"Mods")}){
  var p=Path.Combine(root,name.Name+".dll");if(File.Exists(p))return ctx.LoadFromAssemblyPath(p);
 }return null;
};
var asm=AssemblyLoadContext.Default.LoadFromAssemblyPath(dll);
var rules=asm.GetType("BlockLogger.Admin.DisguiseRules",true)!;
void Check(bool c,string d){if(!c)throw new Exception(d);}
string Normalize(string? s)=>(string)rules.GetMethod("NormalizeCode")!.Invoke(null,[s])!;
bool Forbidden(string s)=>(bool)rules.GetMethod("IsForbidden")!.Invoke(null,[s])!;

Check(Normalize("cow")=="game:cow"&&Normalize(" Chicken-Hen ")=="game:chicken-hen","bare names get the game domain, case and spaces tidied");
Check(Normalize("mymod:dragon")=="mymod:dragon","an explicit domain is kept");
Check(Normalize("")==""&&Normalize(null)==""&&Normalize("a b")==""&&Normalize("a:b:c")==""&&Normalize(":x")==""&&Normalize("x:")=="","unusable input becomes empty");
Check(Normalize(new string('a',101))=="","over-long input is rejected");
Check(Forbidden("game:player")&&Forbidden("game:player-x")&&!Forbidden("game:chicken-hen"),"players are never a disguise");

var codes=new List<string>{"game:chicken-hen","game:chicken-rooster","game:chicken-baby","game:cow","game:player","game:drifter-normal"};
var found=(List<string>)rules.GetMethod("Search")!.Invoke(null,[codes,"chick",10])!;
Check(found.Count==3&&found[0]=="game:chicken-hen"&&!found.Contains("game:player"),"search is case-insensitive, shortest first, never lists players: "+string.Join(",",found));
Check(((List<string>)rules.GetMethod("Search")!.Invoke(null,[codes,"",2])!).Count==2,"limit is honoured");

string Resolve(string input,out List<string> candidates){var args=new object?[]{codes,input,null};var r=(string)rules.GetMethod("Resolve")!.Invoke(null,args)!;candidates=(List<string>)args[2]!;return r;}
Check(Resolve("cow",out _)=="game:cow","an exact code wins");
Check(Resolve("drifter",out _)=="game:drifter-normal","a single partial match is accepted");
Check(Resolve("chicken",out var many)==""&&many.Count==3,"an ambiguous name is reported, not guessed");
Check(Resolve("player",out var none)==""&&none.Count==0,"player is not offered");
Check(Resolve("zzz",out _)=="","unknown names resolve to nothing");
string Anim(double v)=>(string)rules.GetMethod("PickAnimation")!.Invoke(null,[v])!;
Check(Anim(0)=="idle"&&Anim(0.39)=="idle"&&Anim(0.4)=="walk"&&Anim(3.4)=="walk"&&Anim(3.5)=="run"&&Anim(12)=="run","animation follows movement speed");
Console.WriteLine("PASS: disguise code normalisation, forbidden types, search, resolution and animation choice");

// Run the actual delayed-load callback with native Entity/EntityPos objects.
const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
var gameApi = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(game, "VintagestoryAPI.dll"));
var coreType = gameApi.GetType("Vintagestory.API.Server.ICoreServerAPI", true)!;
var entityType = gameApi.GetType("Vintagestory.API.Common.Entities.Entity", true)!;
var serviceType = asm.GetType("BlockLogger.Admin.DisguiseService", true)!;
var stateType = serviceType.GetNestedType("State", BindingFlags.NonPublic)!;
var callbacks = new List<Delegate>();
Delegate? onLoad = null;
int loadedLookups = 0;
object Proxy(Type type, Func<MethodInfo, object?[], object?> handler)
{
    object proxy = DispatchProxy.Create(type, typeof(DisguiseApiProxy));
    ((DisguiseApiProxy)proxy).Handler = handler;
    return proxy;
}

object? events = null;
object? world = null;
var core = Proxy(coreType, (method, _) => method.Name switch
{
    "get_Event" => events ??= Proxy(method.ReturnType, (eventMethod, args) =>
    {
        switch (eventMethod.Name)
        {
            case "RegisterCallback":
                callbacks.Add((Delegate)args[0]!);
                return (long)callbacks.Count;
            case "add_OnEntityLoaded":
                onLoad = (Delegate)args[0]!;
                return null;
            case "remove_OnEntityLoaded":
                onLoad = null;
                return null;
            case "UnregisterCallback":
            case "add_OnPlayerInteractEntity":
            case "remove_OnPlayerInteractEntity":
                return null;
            default:
                throw new InvalidOperationException(eventMethod.Name);
        }
    }),
    "get_World" => world ??= Proxy(method.ReturnType, (worldMethod, _) =>
    {
        Check(worldMethod.Name == "get_LoadedEntities", worldMethod.Name);
        loadedLookups++;
        return Activator.CreateInstance(worldMethod.ReturnType);
    }),
    _ => throw new InvalidOperationException(method.Name)
});
var service = (IDisposable)Activator.CreateInstance(serviceType, core, null)!;
var entity = Activator.CreateInstance(gameApi.GetType("Vintagestory.API.Common.EntityAgent", true)!)!;
entityType.GetField("EntityId")!.SetValue(entity, 42L);
var attributes = entityType.GetField("WatchedAttributes")!.GetValue(entity)!;
attributes.GetType().GetMethod("SetBool")!.Invoke(attributes, ["nsDisguise", true]);
attributes.GetType().GetMethod("SetString")!.Invoke(attributes, ["nsDisguiseOwner", "admin"]);
serviceType.GetMethod("SetSpawnPose", BindingFlags.Static | BindingFlags.NonPublic)!
    .Invoke(null, [entity, 10d, 20d, 30d, 3, 1f]);
var position = entityType.GetProperty("Pos")!.GetValue(entity)!;
var dimension = position.GetType().GetField("Dimension")?.GetValue(position)
    ?? position.GetType().GetProperty("Dimension")?.GetValue(position);
Check((int)dimension! == 3, "spawn pose carries the native dimension");

onLoad!.DynamicInvoke(entity);
var cleanup = callbacks.Last();
var states = (System.Collections.IDictionary)serviceType.GetField("states", privateInstance)!.GetValue(service)!;
var state = Activator.CreateInstance(stateType)!;
stateType.GetField("EntityId")!.SetValue(state, 42L);
states.Add("admin", state);
cleanup.DynamicInvoke(0f);
Check(loadedLookups == 0, "cleanup queued before ownership keeps the now-owned entity");

states.Clear();
cleanup.DynamicInvoke(0f);
Check(loadedLookups == 1, "an unowned marked entity loaded from disk is checked for removal");
service.Dispose();
cleanup.DynamicInvoke(0f);
Check(onLoad == null && loadedLookups == 1, "callbacks do no work after disposal");
Console.WriteLine("PASS: native disguise dimension, delayed ownership recheck, and callback disposal");

public class DisguiseApiProxy : DispatchProxy
{
    public Func<MethodInfo, object?[], object?> Handler = null!;
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args ?? []);
}
