using CompactSuitDocks;
using HarmonyLib;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;

static void Require(bool condition, string reason)
{
    if (!condition) throw new InvalidOperationException(reason);
}

Require(DockRules.MenuActions(0, 0) == (true, false, false), "Empty dock");
Require(DockRules.MenuActions(0, 10) == (false, true, false), "All slots requested");
Require(DockRules.MenuActions(4, 6) == (false, true, true), "Remaining deliveries");
Require(DockRules.MenuActions(4, 0) == (true, false, true), "After cancelling requests");
Require(DockRules.MenuActions(0, 6) == (true, true, false), "After undocking with requests pending");
Require(DockRules.MenuActions(4, 3) == (true, true, true), "Mixed dock");
Require(DockRules.MenuActions(10, 0) == (false, false, true), "Full dock");
Console.WriteLine("PASS: menu actions for seven dock states.");

Require(DockRules.Empty(7, 3) == 0 && DockRules.Empty(4, 3) == 3, "Pending slots aren't empty");
Require(DockRules.Warnings(false, false, false) == (false, false), "Idle dock");
Require(DockRules.Warnings(false, true, true) == (true, false), "Offline takes priority");
Require(DockRules.Warnings(false, true, false) == (true, false), "Offline with oxygen");
Require(DockRules.Warnings(true, true, true) == (false, true), "A slot lacks oxygen");
Require(DockRules.Warnings(true, true, false) == (false, false), "Charging normally");
Console.WriteLine("PASS: vacant slots and charging warnings.");

var levels = new float[DockRules.Count];
int cursor = 0;
for (int packet = 0; packet < 2000; packet++)
{
    int i = DockRules.NextTank(levels, cursor);
    Require(i == packet % 10, "Expected round-robin distribution");
    levels[i]++;
    cursor = (i + 1) % levels.Length;
}
Require(DockRules.NextTank(levels, cursor) == -1, "Inlet should stop when full");
for (int empty = 0; empty < 10; empty++)
{
    levels[empty] = 0;
    for (int start = 0; start < 10; start++)
        Require(DockRules.NextTank(levels, start) == empty, "Skip full tanks and wrap");
    levels[empty] = DockRules.TankKg;
}
for (int charging = 0; charging <= 10; charging++)
    Require(DockRules.Watts(charging) == 120 * charging, "Power must track transfers");
Console.WriteLine("PASS: 2,000 packets, 100 skip/wrap cases, 11 power levels.");

object[] Slots() => Enumerable.Range(0, DockRules.Count).Select(_ => new object()).ToArray();
var first = Slots();
var second = Slots();
var normal = new object();
var row = new List<object> { first[0], normal, second[0] };
DockRules.ExpandAt(row, 2, second);
DockRules.ExpandAt(row, 0, first);
Require(row.Count == 21 && row.Distinct().Count() == 21, "Count each adjacent locker once");
Require(row.SequenceEqual(first.Append(normal).Concat(second)), "Preserve checkpoint order");
for (int i = row.Count - 1; i >= 0; i--)
    if (row[i] != normal)
        DockRules.ExpandAt(row, i, i < 10 ? first : second);
Require(row.Count == 21, "Repeated discovery must not multiply slots");
Console.WriteLine("PASS: mixed row has 21 distinct lockers in order after repeated discovery.");

// Resolve metadata and read IL without starting Unity or applying runtime patches.
string lib = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../..", "lib"));
string managed = args.Length == 0 ? lib : Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    foreach (string root in new[] { managed, lib })
    {
        string path = Path.Combine(root, name.Name + ".dll");
        if (File.Exists(path)) return context.LoadFromAssemblyPath(path);
    }
    return null;
};
var game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));
var mod = Assembly.Load("CompactSuitDocks");
const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
Type GameType(string name) => game.GetType(name, true);
Type Patch(string name) => mod.GetType("CompactSuitDocks." + name, true);

var isTrim = Patch("DockFinish").GetMethod("IsTrim", flags)
    .CreateDelegate<Func<float, float, float, bool>>();
Require(isTrim(0, 48, 6) && isTrim(1, 54, 7), "Gold top and base");
Require(!isTrim(-24, 12, 3) && !isTrim(24, 12, 3), "Dark side bars");
Require(!isTrim(0, 54, 104) && !isTrim(18, 4, 90), "Dark housing and rails");
Console.WriteLine("PASS: compact dock trim selection on sample geometry.");

void CheckPatch(MethodBase target, Type patch, int expected)
{
    var code = ReadInstructions(target);
    var transpiler = patch.GetMethod("Transpiler", flags);
    var edited = (IEnumerable<CodeInstruction>)transpiler.Invoke(null, new object[] { code, target });
    int hits = edited.Count(op => op.operand is MethodInfo m && m.DeclaringType == patch && m.Name == "Resolve");
    Require(hits == expected, target.Name + " did not redirect the expected calls");
    Console.WriteLine($"PASS: {target.DeclaringType.Name}.{target.Name} ({hits} redirected)");
}

var storagePatch = Patch("SlotStorage");
var methods = (IEnumerable<MethodBase>)storagePatch.GetMethod("TargetMethods", flags).Invoke(null, null);
foreach (var method in methods) CheckPatch(method, storagePatch, 1);
CheckPatch(GameType("SuitLocker+ReturnSuitWorkable").GetMethod("OnCompleteWork", flags),
    Patch("ReturnToVacancy"), 2);

foreach (var (type, name) in new[] {
    ("SuitMarker", "Update"), ("SuitMarker+EquipSuitReactable", "Run"),
    ("SuitMarker+UnequipSuitReactable", "Run") })
{
    var method = GameType(type).GetMethod(name, flags);
    Require(ReadInstructions(method).Any(op => op.operand is MethodInfo m
        && m.DeclaringType == GameType("SuitMarker") && m.Name == "GetAttachedLockers"),
        type + " no longer calls GetAttachedLockers");
}
Console.WriteLine("PASS: all three checkpoint paths use GetAttachedLockers.");

// Harmony 2.2's PatchProcessor initializes Mono runtime detours even when just
// reading instructions. Decode the opcodes directly so the checks run on .NET 8.
// Only method operands are used by the two transpilers and the call-site checks.
static IEnumerable<CodeInstruction> ReadInstructions(MethodBase method)
{
    var opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)).ToDictionary(op => unchecked((ushort)op.Value));
    using var reader = new BinaryReader(new MemoryStream(method.GetMethodBody().GetILAsByteArray()));
    while (reader.BaseStream.Position < reader.BaseStream.Length)
    {
        int value = reader.ReadByte();
        if (value == 0xfe) value = 0xfe00 + reader.ReadByte();
        var op = opcodes[(ushort)value];
        object operand = null;
        if (op.OperandType == OperandType.InlineMethod)
            operand = method.Module.ResolveMethod(reader.ReadInt32());
        else
        {
            int size = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineI or OperandType.ShortInlineBrTarget or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 * reader.ReadInt32(),
                _ => 4
            };
            reader.BaseStream.Seek(size, SeekOrigin.Current);
        }
        yield return new CodeInstruction(op, operand);
    }
}
