using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using NewfiesOptimizer;
string game=Environment.GetEnvironmentVariable("VINTAGE_STORY")!;
AssemblyLoadContext.Default.Resolving+=(_,name)=>{foreach(var folder in new[]{game,Path.Combine(game,"Lib"),Path.Combine(game,"Mods")}){var path=Path.Combine(folder,name.Name+".dll");if(File.Exists(path))return AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));}return null;};
Checks.Run();
SettingsChecks.Run();
static class Checks
{
 [MethodImpl(MethodImplOptions.NoInlining)]public static void Run()
 {
  var type=typeof(RuntimeProfiler);var profiler=(RuntimeProfiler)RuntimeHelpers.GetUninitializedObject(type);
  void Set(string name,object value)=>type.GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(profiler,value);
  foreach(string name in new[]{"timingCounters","blockedHookGroups"}){var field=type.GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!;Set(name,Activator.CreateInstance(field.FieldType)!);}
  var session=new ProfileSession(60,8);session.Tick(5);Set("<Session>k__BackingField",session);
  if(profiler.ClearCapture().Success||!ReferenceEquals(profiler.Session,session)||session.TickCount!=1)throw new Exception("Running capture cleared");
  var oldCounter=session.FindHotspot("old","old","fixture")!;
  var pending=new RuntimeProfiler.TimingState { Session=session, Counter=oldCounter, Sampled=true, Started=System.Diagnostics.Stopwatch.GetTimestamp() };
  session.Stop();
  var next=new ProfileSession(60,8);
  Set("<Session>k__BackingField",next);
  var active=type.GetField("active",BindingFlags.NonPublic|BindingFlags.Static)!;
  active.SetValue(null,profiler);
  try
  {
   RuntimeProfiler.TimingPostfix(pending);
   if(oldCounter.Calls!=0||next.HookCalls!=0)throw new Exception("Old hook mutated the stopped or replacement capture");
   var current=next.FindHotspot("next","next","fixture")!;
   RuntimeProfiler.TimingPostfix(new RuntimeProfiler.TimingState { Session=next, Counter=current });
   if(current.Calls!=1||next.HookCalls!=1)throw new Exception("Active capture lost its own hook");
  }
  finally { active.SetValue(null,null); }
  session.AddHookOverhead(1);session.AddSampleOverhead(1);session.OmitHotspotLookup();
  if(session.HookCalls!=0||session.SampleCalls!=0||session.FindHotspot("late","late","fixture")!=null)
   throw new Exception("Stopped capture remained mutable");
  Set("<Session>k__BackingField",session);
  Set("config",new OptimizerConfig());
  Set("diagnosticsGate",new object());
  Set("hooks",new Dictionary<MethodBase,string>());
  Set("modules",new Dictionary<string,ModuleStatus>());
  var harmonyType=type.GetField("harmony",BindingFlags.NonPublic|BindingFlags.Instance)!.FieldType;
  Set("harmony",Activator.CreateInstance(harmonyType,RuntimeProfiler.HarmonyId)!);
  var counters=new Dictionary<string,long>{{"fixture",10}};
  profiler.ExternalCounters=()=>counters;
  type.GetMethod("FreezeCapture",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(profiler,null);
  counters["fixture"]=12;
  var report=profiler.Snapshot();
  ((Dictionary<string,long>)report.EngineCounters)["fixture"]=13;
  if(profiler.Snapshot().EngineCounters["fixture"]!=10)
   throw new Exception("Frozen report changed with live counters or caller mutation");
  if(!profiler.ClearCapture().Success||profiler.Session!=null||report.Tick.Count!=1)throw new Exception("Stopped capture not released or independent export snapshot damaged");
  if(!profiler.ClearCapture().Success)throw new Exception("Empty release is not idempotent");
  Console.WriteLine("PASS running-capture refusal, stopped-report release, independent export snapshot and idempotent cleanup; no collection requested.");
 }
}
