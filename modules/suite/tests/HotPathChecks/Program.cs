using BlockLogger.Services;
using NewfiesChatGuard;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

static void Check(bool ok)
{
    if (!ok) throw new InvalidOperationException("Hot path regression");
}

var first = new IServerPlayer("A");
var world = new ICoreServerAPI { Players = [first, new IServerPlayer("a"), new IServerPlayer("B")] };
var batch = new OnlinePlayerBatch();
Check(batch.Find(world, "a") == first);
Check(batch.Find(world, "A") == first);
Check(ReferenceEquals(batch.Find(world, "b"), world.Players[2]));
Check(batch.Find(world, "offline") == null && world.Reads == 1);
world.Players = [];
Check(new OnlinePlayerBatch().Find(world, "A") == null && world.Reads == 2);

var history = new Queue<ChatSample>();
for (int i = 0; i < 100; i++) history.Enqueue(new(i, i % 2 == 0 ? "a" : "b"));
foreach (var text in new[] { "", "a", "b", "A" })
foreach (int repeat in new[] { -1, 0, 50, 99, 100 })
foreach (int spam in new[] { -1, 0, 49, 99, 100 })
    Check(ChatSample.CountWindow(history, text, repeat, spam) ==
        (history.Count(s => s.TimestampUtcMs >= repeat && s.Normalized == text && text.Length > 0),
         history.Count(s => s.TimestampUtcMs >= spam)));

static (int, int) Previous(Queue<ChatSample> samples, string text, long repeat, long spam) =>
    (samples.Count(s => s.TimestampUtcMs >= repeat && s.Normalized == text && text.Length > 0),
     samples.Count(s => s.TimestampUtcMs >= spam));

Check(Previous(history, "a", 50, 49) == (25, 51));
long baseline = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10000; i++)
    Check(Previous(history, "a", 50, 49) == (25, 51));
baseline = GC.GetAllocatedBytesForCurrentThread() - baseline;
long start = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10000; i++)
    Check(ChatSample.CountWindow(history, "a", 50, 49) == (25, 51));
long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
Console.WriteLine($"PASS batch lookup and 100 window combinations. 10,000 history counts allocated {allocated} bytes versus {baseline} with two LINQ counts.");

Check(allocated < baseline);

namespace Vintagestory.API.Common { public interface IPlayer { } }
namespace Vintagestory.API.Server
{
    public record IServerPlayer(string PlayerUID) : IPlayer;
    public class ICoreServerAPI
    {
        public int Reads;
        public IPlayer[] Players = [];
        public ICoreServerAPI World => this;
        public IPlayer[] AllOnlinePlayers { get { Reads++; return Players; } }
    }
}
