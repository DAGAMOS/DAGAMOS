using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Gunboat;

int failed = 0;
void Check(string what, bool ok)
{
    Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
    if (!ok) failed++;
}
string module = Path.Combine(AppContext.BaseDirectory, "Module");

// ----- The model -----
var model = ModelFile.Read(Path.Combine(module, "Model", "gunboat.bin"));
Check($"{model.Pieces.Count} pieces, all of known groups and kinds", model.Pieces.All(p => p.Group >= 0 && p.Group < ModelFile.Groups && p.Kind >= 0 && p.Kind < ModelFile.Kinds));
Check("every part has pieces", Enumerable.Range(0, ModelFile.Groups).All(g => model.Pieces.Any(p => p.Group == g)));
Check("no piece is too big to build quickly", model.Pieces.All(p => p.Triangles.Length <= 4500));
Check("triangles point to existing corners", model.Pieces.All(p => p.Triangles.All(i => i >= 0 && i < p.Corners.Length / ModelFile.Size)));
Check("all numbers are real", model.Pieces.All(p => p.Corners.All(float.IsFinite)));
int wrong = 0, total = 0;
foreach (var p in model.Pieces)
    for (int i = 0; i < p.Triangles.Length; i += 3)
    {
        float C(int corner, int k) => p.Corners[p.Triangles[i + corner] * ModelFile.Size + k];
        float ax = C(1, 0) - C(0, 0), ay = C(1, 1) - C(0, 1), az = C(1, 2) - C(0, 2), bx = C(2, 0) - C(0, 0), by = C(2, 1) - C(0, 1), bz = C(2, 2) - C(0, 2);
        float dot = (ay * bz - az * by) * (C(0, 3) + C(1, 3) + C(2, 3)) + (az * bx - ax * bz) * (C(0, 4) + C(1, 4) + C(2, 4)) + (ax * by - ay * bx) * (C(0, 5) + C(1, 5) + C(2, 5));
        total++;
        if (dot <= 0) wrong++;
    }
Check($"surfaces face the way they are lit ({wrong} of {total} don't)", wrong < total / 500);
float Reach(int group, int axis, bool top) => model.Pieces.Where(p => p.Group == group).SelectMany(p => p.Corners.Where((_, i) => i % ModelFile.Size == axis)).Aggregate(top ? float.MinValue : float.MaxValue, top ? Math.Max : Math.Min);
Check("the barrel is as long as the code thinks", Math.Abs(Reach(ModelFile.Gun, 1, true) - ModelFile.Muzzle) < 0.01f);
Check("the turret turns without touching the cabin", Math.Max(-Reach(ModelFile.Turret, 1, false), Reach(ModelFile.Turret, 0, true)) < ModelFile.TurretY - 2.9f);
string shape = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../tools/gunboat.py"));
Check("the tools use the same measurements", new[] { "TURRET = np.array((0, 4.45, 1.10))", "TRUNNION = np.array((0, .62, .62))", "GUN_X, MUZZLE = .31, 3.55", "WHEEL = np.array((0, 1.33, 1.60))", "SEAT_X, SEAT_ROWS = 1.33, (-3.95, -4.80, -5.65, -6.50)", "(-9.6, .61), (-8, .57), (-7, .525), (-5.5, .418), (-4.5, .352), (-3, .332)" }.All(shape.Contains)
    && ModelFile.TurretY == 4.45f && ModelFile.TurretZ == 1.10f && ModelFile.TrunnionY == 0.62f && ModelFile.TrunnionZ == 0.62f && ModelFile.GunX == 0.31f && ModelFile.WheelY == 1.33f && ModelFile.WheelZ == 1.60f);

// ----- Driving, with the water's resistance as the game's files have it -----
const float Top = 20f;
float Drag(float v) => -Math.Sign(v) * (214.9f * v * v + 573f * Math.Abs(v) + Math.Min(1f, Math.Abs(v)) * 40000f) / 220000f;
foreach (int fps in new[] { 30, 60, 120 })
{
    float v = 0f, time = 0f, dt = 1f / fps;
    for (; v < Top * 0.9f && time < 60f; time += dt) v += (Driving.Push(1, v, Top, false) + Drag(v)) * dt;
    Check($"{fps} steps a second: nearly full speed after {time:0.0} s", time < 8f);
    for (int i = 0; i < 20 * fps; i++) v += (Driving.Push(1, v, Top, false) + Drag(v)) * dt;
    Check($"   keeps {v:0.0} m/s", v > Top * 0.95f && v <= Top);
    float way = 0f;
    for (time = 0f; v > 0.2f && time < 60f; time += dt) { v += (Driving.Push(-1, v, Top, false) + Drag(v)) * dt; way += v * dt; }
    Check($"   stops in {time:0.0} s and {way:0} m", time < 4f);
    for (int i = 0; i < 20 * fps; i++) v += (Driving.Push(-1, v, Top, false) + Drag(v)) * dt;
    Check($"   goes backward at {-v:0.0} m/s", v < -5f && v >= -Top * Driving.ReverseShare);
    float turning = 0f;
    for (int i = 0; i < 10 * fps; i++) turning += Driving.Turn(1f, Top, turning) * dt;
    Check($"   turns right, {-turning * 57.3f:0} degrees a second", turning < -0.4f && turning > -0.6f);
    for (int i = 0; i < 10 * fps; i++) turning += Driving.Turn(0f, Top, turning) * dt;
    Check("   stops turning when you let go", Math.Abs(turning) < 0.01f);
}
Check("turns the other way when going backward", Driving.Turn(1f, -5f, 0f) > 0f);

// ----- Waves: a simple boat on a spring, like the game's water, going through waves at full speed -----
float Bob(float calm)
{
    float z = 0f, v = 0f, worstSpeed = 0f, dt = 1f / 60f;
    Driving.Steady(Top, calm, out float bobbing, out _, out _);
    for (int i = 0; i < 3600; i++)
    {
        float wave = 0.3f * (float)Math.Sin(6f * i * dt);
        v += (11f * (wave - z) - 1f * v - bobbing * v) * dt; z += v * dt;
        if (i > 1200) worstSpeed = Math.Max(worstSpeed, Math.Abs(v));
    }
    return worstSpeed;
}
Check($"bobs less: {Bob(0f):0.00} m/s before, {Bob(1f):0.00} now, {Bob(2f):0.00} at most calm", Bob(1f) < Bob(0f) * 0.75f && Bob(2f) < Bob(1f));
Check("the engine's push comes and goes softly", Driving.Ease(0f, 5f, 1f / 60f) < 0.3f && Driving.Ease(4.9f, 5f, 1f / 60f) == 5f && Driving.Grip(0f) == 0f && Driving.Grip(1f) == 1f);

// ----- Aiming: follow the shell with much smaller steps than the code does -----
float worst = 0f;
foreach (float friction in new[] { 0f, 0.002f, 0.006f })
    foreach (float distance in new[] { 5f, 40f, 150f, 300f, 420f })
        foreach (float height in new[] { -3f, 0f, 12f })
        {
            if (height > distance * 0.7f) continue;
            if (!Gunnery.Elevation(distance, height, 110f, friction, out float angle)) { if (distance < 200f) Check($"reaches {distance} m", false); continue; }
            double x = 0, z = 0, vx = 110 * Math.Cos(angle), vz = 110 * Math.Sin(angle), h = 0.0005;
            while (x < distance) { double s = Math.Sqrt(vx * vx + vz * vz); x += vx * h; z += vz * h; vx -= friction * s * vx * h; vz -= (friction * s * vz + 9.806) * h; }
            worst = Math.Max(worst, (float)Math.Abs(z - height));
        }
Check($"shells come down where you aim (at most {worst:0.00} m off)", worst < 1f);
Check("knows when something is too far", !Gunnery.Elevation(5000f, 0f, 110f, 0.002f, out _));
float turn = 2.4f, tip = 0f;
for (int i = 0; i < 600; i++) { Gunnery.Follow(ref turn, ref tip, -3f, 2f, 1f / 60f); }
Check("the turret stops before it points at the cabin", Math.Abs(turn + Gunnery.BlockedFrom) < 0.001f && Math.Abs(tip - Gunnery.MaxUp) < 0.001f && !Gunnery.OnTarget(turn, tip, -3f, 2f));

// ----- The game files -----
string data = Path.Combine(module, "ModuleData");
var hull = XDocument.Load(Path.Combine(data, "gunboat_ship_hulls.xml")).Root!.Element("ShipHull")!;
var ship = XDocument.Load(Path.Combine(data, "gunboat_mission_ships.xml")).Root!.Element("MissionShip")!;
var shell = XDocument.Load(Path.Combine(data, "gunboat_items.xml")).Root!.Element("Item")!;
Check("the ids match the code", hull.Attribute("id")!.Value == Ids.Ship && shell.Attribute("id")!.Value == Ids.Shell && hull.Attribute("mission_ship")!.Value == ship.Attribute("id")!.Value);
Check("one person can sail it", hull.Attribute("skeletal_crew_capacity")!.Value == "1");
Check("the shell has item_holsters", shell.Attribute("item_holsters") != null);
var listed = XDocument.Load(Path.Combine(module, "SubModule.xml")).Descendants("XmlName").Select(n => n.Attribute("path")!.Value).ToList();
Check("SubModule.xml lists files that exist", listed.Count == 3 && listed.All(n => File.Exists(Path.Combine(data, n + ".xml"))));
var sounds = XDocument.Load(Path.Combine(data, "module_sounds.xml")).Descendants("module_sound").ToList();
var wavs = Directory.GetFiles(Path.Combine(module, "ModuleSounds")).Select(Path.GetFileName).OrderBy(n => n).ToList();
Check($"all {wavs.Count} sound files are listed", wavs.Count == 7 && sounds.Select(s => s.Attribute("path")!.Value).OrderBy(n => n).SequenceEqual(wavs));

Console.WriteLine(failed == 0 ? "All good." : failed + " failed.");
return failed;
