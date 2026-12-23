using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;

string game = Environment.GetEnvironmentVariable("VINTAGE_STORY") ?? throw new Exception("Set VINTAGE_STORY");
string assembly = Environment.GetEnvironmentVariable("NSS_ASSEMBLY") ?? throw new Exception("Set NSS_ASSEMBLY");
var roots = new[] { game, Path.Combine(game, "Lib"), Path.Combine(game, "Mods"), Path.GetDirectoryName(assembly)! };
AssemblyLoadContext.Default.Resolving += (context, name) => {
    foreach (var root in roots) { var path = Path.Combine(root, name.Name + ".dll"); if (File.Exists(path)) return context.LoadFromAssemblyPath(path); }
    return null;
};
var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(assembly);
void Check(bool value,string label) { if(!value)throw new Exception(label); }
var api=Assembly.Load("VintagestoryAPI");
dynamic Tree()=>Activator.CreateInstance(api.GetType("Vintagestory.API.Datastructures.TreeAttribute",true)!)!;
dynamic attrs=Tree();
dynamic state=attrs.GetOrAddTreeAttribute("transitionstate");
state.SetDouble("lastUpdatedTotalHours",20d);
state.SetDouble("createdTotalHours",17d);
state.SetString("custom","unchanged");
dynamic copy=attrs.Clone();
mod.GetType("BlockLogger.PlayerCommands.StarterKitFreshness",true)!.GetMethod("Rebase",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,[(object)copy,2000d]);
dynamic updated=copy.GetTreeAttribute("transitionstate");
Check(updated.GetDouble("lastUpdatedTotalHours",0d)==2000d && updated.GetDouble("createdTotalHours",0d)==1997d,"kit clock");
Check(updated.GetString("custom","")=="unchanged" && state.GetDouble("lastUpdatedTotalHours",0d)==20d,"template and metadata");

dynamic cfg=Activator.CreateInstance(mod.GetType("BlockLogger.AntiCheat.AntiCheatConfig",true)!)!;
var evalType=mod.GetType("BlockLogger.AntiCheat.AntiCheatEvaluator",true)!;
var eval=Activator.CreateInstance(evalType,[(object)cfg]);
var dto=mod.GetType("NewfiesAntiCheat.Shared.Models.ClientModDto",true)!;
foreach(string id in new[]{"gimap","gimapcore","SubtleParticlesPlus","smithingmacrodebug","gimapcoreextra"}){
    dynamic client=Activator.CreateInstance(dto)!;
    client.ModId=id;
    var mods=Array.CreateInstance(dto,1);
    mods.SetValue(client,0);
    var result=(ITuple)evalType.GetMethod("Evaluate")!.Invoke(eval,[mods,null,null,null,null,null,null])!;
    dynamic scanSession=Activator.CreateInstance(mod.GetType("BlockLogger.AntiCheat.AntiCheatSession",true)!)!;
    dynamic rule=Activator.CreateInstance(mod.GetType("BlockLogger.AntiCheat.AntiCheatConsequenceRule",true)!)!;
    scanSession.Findings=(dynamic)result[2]!;
    rule.Subject="gimap";
    rule.TriggerType="FindingCode";
    rule.TriggerValue="FORBIDDEN_MOD";
    rule.Action="Kick";
    var match=mod.GetType("BlockLogger.AntiCheat.AntiCheatService",true)!.GetMethod("MatchConsequence",BindingFlags.Static|BindingFlags.NonPublic)!;
    var decision=(ITuple)match.Invoke(null,[(object)rule,(object)scanSession])!;
    Check((bool)decision[0]! == (id is "gimap" or "gimapcore"),"subject rule for "+id);
    var findings=((System.Collections.IEnumerable)result[2]!).Cast<dynamic>();
    Check(findings.Any(f=>f.Code=="FORBIDDEN_MOD" && f.Subject==id)==(id!="gimapcoreextra"),id);
}
Console.WriteLine("PASS starter kit clock, preserved age and template, forbidden IDs and near miss");

var read=mod.GetType("BlockLogger.AntiCheat.ModPackageIdentity",true)!.GetMethod("Read",BindingFlags.NonPublic|BindingFlags.Static)!;
ITuple Identity(string text)
{
    using var bytes=new MemoryStream();
    using(var zip=new System.IO.Compression.ZipArchive(bytes,System.IO.Compression.ZipArchiveMode.Create,true))
    using(var writer=new StreamWriter(zip.CreateEntry("modinfo.json").Open()))
        writer.Write(text);
    bytes.Position=0;
    using var archive=new System.IO.Compression.ZipArchive(bytes);
    return (ITuple)read.Invoke(null,[archive.Entries.Single()])!;
}
Check((string)Identity("""{"name":"Color Tooltip for Nutrient Level","version":"2.0.0"}""")[0]! == "colortooltipfornutrientlevel","game generated ID");
Check((string)Identity("""{"name":"Silent Plate Armor","modid":"silentplatearmorboomycraft","version":"1.0.0",}""")[0]! == "silentplatearmorboomycraft","explicit ID");
try
{
    Identity("""{"modid":"first","ModId":"second"}""");
    throw new Exception("duplicate IDs accepted");
}
catch(TargetInvocationException ex) when(ex.InnerException is InvalidDataException) { }
Console.WriteLine("PASS generated ID, trailing comma and rejection of conflicting IDs");

// Use the actual Suite HTTP parser, router, password hashing and cookie handling.
// Run queued game-thread callbacks inline against a temporary in-memory configuration.
const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
var clientType=mod.GetType("BlockLogger.Frontend.InvestigatorClient",true)!;
var clientApi=DispatchProxy.Create(clientType.GetConstructors().Single().GetParameters()[0].ParameterType,typeof(Stub));
var investigator=Activator.CreateInstance(clientType,[clientApi])!;
var channelField=clientType.GetField("channel",hidden)!;
var channel=(Stub)DispatchProxy.Create(channelField.FieldType,typeof(Stub));
var send=clientType.GetMethod("SendWebDashboard",hidden)!;
var packet=Activator.CreateInstance(send.GetParameters()[0].ParameterType)!;
send.Invoke(investigator,[packet]);
channelField.SetValue(investigator,channel);
send.Invoke(investigator,[packet]);
Check(channel.Sends==0,"disconnected network send");
channel.Connected=true;
channel.Drop=true;
send.Invoke(investigator,[packet]);
Check(channel.Sends==1,"no retry after dropped packet");
channel.Drop=false;
send.Invoke(investigator,[packet]);
Check(channel.Sends==2,"reconnected channel");
Console.WriteLine("PASS Integrations missing and disconnected channel, mid-send disconnect and recovery");
var web=mod.GetType("BlockLogger.WebDashboard.WebDashboardService",true)!;
var parameters=web.GetConstructors().Single().GetParameters();
var stub=DispatchProxy.Create(parameters[0].ParameterType,typeof(Stub));
var module=RuntimeHelpers.GetUninitializedObject(parameters[1].ParameterType);
var features=module.GetType().GetField("features",hidden)!;
dynamic settings=Activator.CreateInstance(features.FieldType)!;
settings.OperationsCenter=false;
features.SetValue(module,settings);
var service=Activator.CreateInstance(web,[stub,module])!;
web.GetMethod("SetPasswordHash",hidden)!.Invoke(service,["local-test-password"]);
using var listener=new TcpListener(IPAddress.Loopback,0);
listener.Start();
using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(20));
using var clientHttp=new HttpClient(new HttpClientHandler{UseProxy=false,AutomaticDecompression=DecompressionMethods.GZip});
clientHttp.BaseAddress=new Uri($"http://{listener.LocalEndpoint}/");
async Task<string> Request(HttpRequestMessage msg, HttpStatusCode expected=HttpStatusCode.OK)
{
    var response=clientHttp.SendAsync(msg,deadline.Token);
    using(var socket=await listener.AcceptTcpClientAsync(deadline.Token))
    {
        var stream=socket.GetStream();
        var parse=(Task)web.GetMethod("ReadRequestAsync",hidden)!.Invoke(service,[stream,deadline.Token])!;
        await parse;
        var request=parse.GetType().GetProperty("Result")!.GetValue(parse);
        await (Task)web.GetMethod("RouteAsync",hidden)!.Invoke(service,[stream,request,IPAddress.Loopback,deadline.Token])!;
    }
    using var result=await response;
    Check(result.StatusCode==expected,$"{msg.RequestUri} returned {result.StatusCode}, expected {expected}");
    return await result.Content.ReadAsStringAsync();
}
Check((await Request(new(HttpMethod.Get,"/"))).Contains("id=\"loginForm\""),"compressed dashboard");
Check((await Request(new(HttpMethod.Get,"/api/session"))).Contains("\"authenticated\":false"),"anonymous rejection");
var login=await Request(new(HttpMethod.Post,"/api/login"){Content=new StringContent("""{"username":"admin","password":"local-test-password"}""",Encoding.UTF8,"application/json")});
var session=await Request(new(HttpMethod.Get,"/api/session"));
Check(login.Contains("csrfToken")&&session.Contains("\"authenticated\":true"),"login and session cookie");
var acField=module.GetType().GetField("antiCheatService",hidden)!;
var acService=RuntimeHelpers.GetUninitializedObject(acField.FieldType);
var configField=acField.FieldType.GetField("config",hidden)!;
var recovery=Activator.CreateInstance(acField.FieldType,[stub,null])!;
acField.FieldType.GetField("api",hidden)!.SetValue(recovery,stub);
var temp=Directory.CreateTempSubdirectory("suite-schema-");
try
{
    ((Stub)stub).ConfigRoot=temp.FullName;
    var folder=Directory.CreateDirectory(Path.Combine(temp.FullName,"NewfiesServerEssentialsSuite"));
    var file=Path.Combine(folder.FullName,"NewfiesAntiCheat.json");
    var load=acField.FieldType.GetMethod("LoadConfig",hidden)!;
    string raw="""{"SchemaVersion":63,"Enabled":true,"ClientHelloGraceSeconds":137,"ForbiddenModIds":["existingmod"],"UnknownOption":{"flag":true,"number":18446744073709551615}}""";
    var backups=Path.Combine(folder.FullName,"backups");
    File.WriteAllText(file,raw);
    File.WriteAllText(backups,"simulate an unavailable backup directory");
    bool backupBlocked=false;
    try{load.Invoke(recovery,null);}
    catch(TargetInvocationException e) when(e.InnerException?.GetType().Name=="ConfigMigrationException"){backupBlocked=true;}
    Check(backupBlocked && File.ReadAllText(file)==raw,"failed backup must leave source unchanged");
    File.Delete(backups);
    Console.WriteLine("PASS failed backup aborts migration without modifying source");
    foreach(int version in new[]{62,63})
    {
        var input=raw.Replace(":63",":"+version);
        File.WriteAllText(file,input);
        load.Invoke(recovery,null);
        var backup=Directory.GetFiles(backups,$"NewfiesAntiCheat.pre-migration-v{version}-to-v64-*.json").Single();
        Check(File.ReadAllText(backup)==input,"exact pre-migration backup");
        var migrated=File.ReadAllText(file);
        using var migratedDoc=System.Text.Json.JsonDocument.Parse(migrated);
        Check(migratedDoc.RootElement.GetProperty("SchemaVersion").GetInt32()==64,"schema upgraded");
        load.Invoke(recovery,null);
        Check(File.ReadAllText(file)==migrated && Directory.GetFiles(backups).Length==version-61,"idempotent restart");
    }
    Console.WriteLine("PASS schemas 62 and 63 migrated to 64 with exact backups and no second migration");
    load.Invoke(recovery,null);
    dynamic activeConfig=configField.GetValue(recovery)!;
    Check(activeConfig.Enabled && activeConfig.ClientHelloGraceSeconds==137,"schema 63 known settings");
    Check(activeConfig.ForbiddenModIds.Count==1,"explicit blacklist must not inherit defaults");
    var saveClient=acField.FieldType.GetMethod("SaveClientScanSettings")!;
    dynamic requestSettings=Activator.CreateInstance(saveClient.GetParameters()[0].ParameterType)!;
    requestSettings.ClientHelloGraceSeconds=151;
    requestSettings.ClientModDbVerificationEnabled=activeConfig.ClientModDbVerificationEnabled;
    requestSettings.StrictClientModDbEnforcementEnabled=activeConfig.StrictClientModDbEnforcementEnabled;
    dynamic update=saveClient.Invoke(recovery,[(object)requestSettings])!;
    Check(update.Item1,"client settings save");
    load.Invoke(recovery,null);
    Check(((dynamic)configField.GetValue(recovery)!).ClientHelloGraceSeconds==151,"client settings persist");
    Console.WriteLine("PASS migrated client scan settings writable and persistent");
    dynamic migratedService=recovery;
    var fullDraft=System.Text.Json.Nodes.JsonNode.Parse((string)migratedService.GetFullConfigJson())!.AsObject();
    fullDraft["ClientHelloGraceSeconds"]=163;
    fullDraft["Enabled"]=false;
    fullDraft["SchemaVersion"]=5;
    fullDraft["StartupCoreAssemblyInspectionEnabled"]=false;
    fullDraft["CanonicalServerModIntegrityEnabled"]=false;
    fullDraft["OreShieldEnabled"]=false;
    var fullResult=migratedService.SaveFullConfigJson(fullDraft.ToJsonString());
    Check(fullResult.Item1,"advanced editor save");
    load.Invoke(recovery,null);
    Check(migratedService.Config.Enabled && migratedService.Config.SchemaVersion==64 && migratedService.Config.ClientHelloGraceSeconds==163,
        "advanced settings persist, lifecycle and schema fields stay protected");
    Console.WriteLine("PASS advanced settings save, reload and protected lifecycle fields");
    acField.SetValue(module,recovery);
    using var tokenDoc=System.Text.Json.JsonDocument.Parse(login);
    async Task Edit(string action,string id,HttpStatusCode status=HttpStatusCode.OK)
    {
        await Task.Delay(1100); // Respect the real moderation endpoint cooldown.
        var request=new HttpRequestMessage(HttpMethod.Post,"/api/anticheat/blacklist"){
            Content=new StringContent(System.Text.Json.JsonSerializer.Serialize(new{action,modId=id}),Encoding.UTF8,"application/json")};
        request.Headers.Add("X-CSRF-Token",tokenDoc.RootElement.GetProperty("csrfToken").GetString());
        await Request(request,status);
    }
    await Edit("add","testmod");

    using var saved=System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
    var root=saved.RootElement;
    Check(root.GetProperty("SchemaVersion").GetInt32()==64 && root.GetProperty("UnknownOption").GetProperty("number").GetUInt64()==ulong.MaxValue,"unknown data preserved");
    load.Invoke(recovery,null);
    dynamic reloaded=configField.GetValue(recovery)!;
    Check(reloaded.ForbiddenModIds.Contains("testmod") && reloaded.ForbiddenModIds.Contains("existingmod"),"blacklist persisted");
    await Edit("remove","testmod");
    Check(!File.ReadAllText(file).Contains("testmod"),"remove persisted");
    await Edit("add","game",HttpStatusCode.BadRequest);
    dynamic editor=recovery;
    var profile=editor.UpdateBlacklistProfile("save-as","","Test profile");
    Check(profile.Item1,"save profile");
    Check(editor.UpdateBlacklistProfile("load",profile.Item3,"").Item1,"load profile");
    Check(editor.UpdateBlacklistProfile("delete",profile.Item3,"").Item1,"delete profile");
    Check(editor.UpdateFingerprintReleaseDepth(2).Item1,"fingerprint depth");
    Check(editor.SaveConsequenceRules(reloaded.ConsequenceRules,false).Item1,"policy save");
    var external=File.ReadAllText(file)+" ";
    File.WriteAllText(file,external);
    await Edit("add","concurrentmod",HttpStatusCode.BadRequest);
    Check(!reloaded.ForbiddenModIds.Contains("concurrentmod") && File.ReadAllText(file)==external,"concurrent edit preserved");
    Console.WriteLine("PASS authenticated blacklist add, reload, remove, core protection, backup, unknown settings and conflict rollback");
    var nested=raw[..^1]+""","ForbiddenFingerprints":[{"ModId":"existingmod","UnknownSchema63":true}]}""";
    File.WriteAllText(file,nested);
    load.Invoke(recovery,null);
    var nested64=File.ReadAllText(file);
    Check(!editor.UpdateForbiddenMod("remove","existingmod","").Item1,"unknown nested property must block destructive edits");
    Check(File.ReadAllText(file)==nested64 && editor.Config.ForbiddenModIds.Contains("existingmod"),"nested rollback");
    Check(editor.UpdateForbiddenMod("add","unrelatedmod","").Item1 && File.ReadAllText(file).Contains("UnknownSchema63"),"unrelated edit preserved unknown fingerprint");
    Console.WriteLine("PASS unfamiliar nested fingerprint preserved and destructive edit refused");
    foreach(var fixture in new[]{raw.Replace(":63",":65"),raw.Replace(":137",":{}")})
    {
        File.WriteAllText(file,fixture);
        bool blocked=false;
        try{load.Invoke(recovery,null);}catch(TargetInvocationException){blocked=true;}
        Check(blocked && File.ReadAllText(file)==fixture,"unsupported schema or bad setting must not be overwritten");
    }
    Console.WriteLine("PASS malformed settings and future schema left intact");
}
finally { ((Stub)stub).ConfigRoot=null; temp.Delete(true); }
configField.SetValue(acService,Activator.CreateInstance(configField.FieldType));
acField.SetValue(module,acService);
const string fullRoute="/api/anticheat/full-config";
var snapshot=await Request(new(HttpMethod.Get,fullRoute));
using var document=System.Text.Json.JsonDocument.Parse(snapshot);
Check(document.RootElement.GetProperty("revision").GetString()?.Length==64,"configuration revision");
using var authDoc=System.Text.Json.JsonDocument.Parse(login);
var stale=new HttpRequestMessage(HttpMethod.Post,fullRoute){
    Content=new StringContent("""{"json":"{}","revision":"old"}""",Encoding.UTF8,"application/json")};
stale.Headers.Add("X-CSRF-Token",authDoc.RootElement.GetProperty("csrfToken").GetString());
await Request(stale,HttpStatusCode.Conflict);
Check(snapshot==await Request(new(HttpMethod.Get,fullRoute)),"stale save changed configuration");
Console.WriteLine("PASS full configuration conflict preserved server settings");
Console.WriteLine("PASS real loopback dashboard, anonymous check, password login and session cookie");

// Start the real accept loop with a transient port collision, then recover.
dynamic dashboard=service;
dashboard.Config.Enabled=false;
var passwordCommand=web.GetMethod("HandleCommand",hidden)!;
void PasswordCommand(string value)=>passwordCommand.Invoke(service,[null,0,Activator.CreateInstance(passwordCommand.GetParameters()[2].ParameterType,["web password "+value])]);
var pwRoot=Directory.CreateTempSubdirectory("suite-password-");
((Stub)stub).ConfigRoot=pwRoot.FullName;
PasswordCommand("short");
Check(Stub.ConsoleMessages.Last().Contains("at least 10"),"short password feedback");
PasswordCommand("new-test-password");
Check(Stub.ConsoleMessages.Last().Contains("password updated"),"console password feedback");
Check((await Request(new(HttpMethod.Get,"/api/session"))).Contains("\"authenticated\":false"),"session invalidated");
async Task LoginWith(string password){
 var response=await Request(new(HttpMethod.Post,"/api/login"){Content=new StringContent(System.Text.Json.JsonSerializer.Serialize(new{username="admin",password}),Encoding.UTF8,"application/json")});
 Check(response.Contains("csrfToken"),"login with updated owner password");
}
await LoginWith("new-test-password");
try{
    var mock=(Stub)stub;
    mock.ConfigRoot=pwRoot.FullName;
    File.WriteAllText(Path.Combine(pwRoot.FullName,"NewfiesServerEssentialsSuite","NewfiesWebServer.json"),System.Text.Json.JsonSerializer.Serialize((object)dashboard.Config));
    mock.Settings=dashboard.Config;
    dashboard.Config.Password="test passphrase with spaces";
    web.GetMethod("LoadConfig",hidden)!.Invoke(service,null);
    Check(dashboard.Config.Password=="" && mock.Stored,"one-time password cleared and stored");
    await LoginWith("test passphrase with spaces");
}finally{((Stub)stub).ConfigRoot=null;pwRoot.Delete(true);}
Console.WriteLine("PASS console password rejection, owner reset, session invalidation and one-time file password");

using var collision=new TcpListener(IPAddress.Loopback,0);
collision.Start();
int port=((IPEndPoint)collision.LocalEndpoint).Port;
dashboard.Config.BindAddress="127.0.0.1";
dashboard.Config.Port=port;
dashboard.Config.Enabled=true;
void Lifecycle(string name)=>web.GetMethod(name,hidden)!.Invoke(service,null);
try
{
    Lifecycle("RestartListener");
    Check(!dashboard.IsRunning,"occupied port must fail");
    var handler=web.GetMethod("HandleCommand",hidden)!;
    var command=Activator.CreateInstance(handler.GetParameters()[2].ParameterType,["web status"]);
    handler.Invoke(service,[null,0,command]);
    Check(Stub.ConsoleMessages.Any(text=>text.Contains("Last error: "+(string)dashboard.LastError)),"console status must include listener error");
    Check(((Stub)stub).Reply=="","console must not send to a null player");
    Console.WriteLine("PASS web status reports port collision");
    collision.Stop();
    Lifecycle("CheckListenerHealth");
    Check(dashboard.IsRunning,"health check must recover after port release");
    handler.Invoke(service,[null,0,Activator.CreateInstance(handler.GetParameters()[2].ParameterType,["web status"])]);
    Check(Stub.ConsoleMessages.Any(text=>text.Contains("Running: True") && text.Contains("Port: "+port)),"console running status");
    Console.WriteLine("PASS console replies for stopped and recovered listener");
    using var other=new TcpListener(IPAddress.Loopback,0);
    other.Start();
    string failure=dashboard.SetPort(((IPEndPoint)other.LocalEndpoint).Port);
    Check(failure.Contains("Restored") && dashboard.Config.Port==port && dashboard.IsRunning,"port rollback");
    using var http=new HttpClient(new HttpClientHandler{UseProxy=false,AutomaticDecompression=DecompressionMethods.GZip});
    var body=await http.GetStringAsync($"http://127.0.0.1:{port}/",deadline.Token);
    Check(body.Contains("id=\"loginForm\""),"recovered listener serves dashboard");
    Console.WriteLine("PASS occupied port recovery and working endpoint rollback");
}
finally { Lifecycle("StopListener"); }

public class Stub:DispatchProxy
{
    public static readonly List<string> ConsoleMessages=new();
    public object? Settings;
    public bool Stored;
    public string? ConfigRoot;
    public bool Connected,Drop;
    public int Sends;
    public string Reply="";
    protected override object? Invoke(MethodInfo? method,object?[]? values)
    {
        if(method!.Name=="GetOrCreateDataPath" && ConfigRoot!=null)return ConfigRoot;
        if(method.Name=="LoadModConfig" && Settings!=null)return Settings;
        if(method.Name=="StoreModConfig" && Settings!=null)Stored=ReferenceEquals(values![0],Settings);
        if(method.Name=="get_Connected")return Connected;
        if(method.Name=="Notification" && values is [string template, object[] fields])
            ConsoleMessages.Add(string.Format(template,fields));
        if(method.Name=="SendMessage")Reply=(string)values![2]!;
        if(method.Name=="SendPacket"){Sends++;if(Drop)throw new Exception("not connected");}
        if(method.Name=="EnqueueMainThreadTask") ((Action)values![0]!)();
        return method.Name is "get_Logger" or "get_Event" ? Create(method.ReturnType,typeof(Stub)) : null;
    }
}
