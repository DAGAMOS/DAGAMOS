using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using MKVArsenal.Quad;

const int S = ModelFile.Size;
int failed = 0;
void Check(string what, bool ok)
{
    Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
    if (!ok) failed++;
}

string module = Path.Combine(AppContext.BaseDirectory, "Module");

// ----- The model -----
ModelFile model = ModelFile.Read(Path.Combine(module, "Model", "quad.bin"));
for (int group = 0; group < ModelFile.Groups; group++)
{
    var pieces = model.Pieces.Where(p => p.Group == group).ToList();
    int wrong = 0, flat = 0, total = 0;
    foreach (var p in pieces)
        for (int i = 0; i < p.Triangles.Length; i += 3, total++)
        {
            float[] C(int k) => p.Corners[(p.Triangles[i + k] * S)..(p.Triangles[i + k] * S + S)];
            float[] a = C(0), b = C(1), c = C(2);
            float ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            if (nx * nx + ny * ny + nz * nz < 1e-16f) { flat++; continue; }
            if (nx * (a[3] + b[3] + c[3]) + ny * (a[4] + b[4] + c[4]) + nz * (a[5] + b[5] + c[5]) < 0) wrong++;
        }
    Check($"group {group}: {pieces.Count} pieces, {total} triangles, {wrong} facing the wrong way, {flat} too thin to see", total > 0 && wrong == 0 && flat < total / 50);
}
var all = model.Pieces.SelectMany(p => p.Corners.Chunk(S)).ToList();
Check("every number is a real number", all.All(c => c.All(float.IsFinite)));
Check("normals have length 1", all.All(c => Math.Abs(c[3] * c[3] + c[4] * c[4] + c[5] * c[5] - 1f) < 0.01f));
Check("every corner gets some light", all.All(c => c[8] is > 0.2f and <= 1f));
Check("kinds are known", model.Pieces.All(p => p.Kind is >= 0 and <= ModelFile.Writing));
Check("triangles use existing corners", model.Pieces.All(p => p.Triangles.All(t => t >= 0 && t < p.Corners.Length / S)));
var wheel = model.Pieces.Where(p => p.Group == ModelFile.Wheel).SelectMany(p => p.Corners.Chunk(S)).ToList();
float radius = wheel.Max(c => MathF.Sqrt(c[1] * c[1] + c[2] * c[2]));
Check($"the wheel's radius ({radius:0.000}) matches the number the motion uses", Math.Abs(radius - ModelFile.WheelRadius) < 0.02f);

// ----- The motion -----
Motion Drive(int fps, float seconds, float speed, float turnRate)
{
    var m = new Motion();
    for (int i = 0; i <= (int)(seconds * fps); i++) m.Update(1f / fps, i == 0 ? 0 : speed / fps, 3f + turnRate * i / fps, 1f);
    return m;
}
foreach (int fps in new[] { 20, 60, 144 })
{
    Motion straight = Drive(fps, 3f, 10f, 0f), left = Drive(fps, 3f, 8f, 1f), right = Drive(fps, 3f, 8f, -1f), back = Drive(fps, 3f, -2f, 1f);
    double rolled = 30 / ModelFile.WheelRadius % (2 * Math.PI);
    Check($"{fps} fps: wheels roll exactly as far as the quad drives", Math.Abs(Math.IEEERemainder(straight.Roll - rolled, 2 * Math.PI)) < 0.05);
    Check($"{fps} fps: speed is right ({straight.Speed:0.00})", Math.Abs(straight.Speed - 10f) < 0.1f);
    Check($"{fps} fps: straight on, nothing steers or leans", Math.Abs(straight.Steer) < 1e-4f && Math.Abs(straight.LeanSide) < 1e-4f && Math.Abs(straight.LeanBack) < 1e-3f);
    Check($"{fps} fps: steers into the corner (left {left.Steer:0.00}, right {right.Steer:0.00})", left.Steer > 0.1f && right.Steer < -0.1f);
    Check($"{fps} fps: leans out of the corner", left.LeanSide > 0.01f && right.LeanSide < -0.01f);
    Check($"{fps} fps: backing up steers the other way", back.Steer < -0.1f);
}
var shaky = new Motion();
float worstLean = 0f, worstSteer = 0f;
var random = new Random(1);
for (int i = 0; i < 1200; i++)
{
    // A frame rate that isn't steady: the distance of one frame arrives with the time of another.
    shaky.Update((float)(0.012 + 0.008 * random.NextDouble()), 15f * (float)(0.012 + 0.008 * random.NextDouble()), (float)(0.01 * random.NextDouble()), 1f);
    if (i > 300) { worstLean = Math.Max(worstLean, Math.Max(Math.Abs(shaky.LeanBack), Math.Abs(shaky.LeanSide))); worstSteer = Math.Max(worstSteer, Math.Abs(shaky.Steer)); }
}
Check($"an unsteady frame rate doesn't shake the body ({worstLean:0.0000} rad) or the steering ({worstSteer:0.000} rad)", worstLean < 0.012f && worstSteer < 0.05f);
var jump = new Motion();
jump.Update(0.02f, 0f, 1f, 1f);
jump.Update(0.02f, 300f, 2f, 1f);
Check("being moved across the map doesn't spin the wheels", jump.Speed == 0f && jump.Roll == 0f);
foreach (int fps in new[] { 30, 144 })
{
    // A game that ignores the allowed speed, and one that follows it: both must stop, and never roll backward.
    foreach (bool obeys in new[] { false, true })
    {
        float speed = 20f, allowed = 20f, time = 0f, lowest = 20f;
        for (; speed > 0.4f && time < 9f; time += 1f / fps)
        {
            allowed = Motion.BrakeTo(speed, allowed, 14f, 1f / fps);
            speed = obeys ? Math.Min(speed, allowed) : speed - Motion.BrakePush(speed, allowed) / fps;
            lowest = Math.Min(lowest, speed);
        }
        Check($"{fps} fps: brakes from 20 m/s in {time:0.0} s", time < 5f && lowest >= 0f);
    }
}
Check("engine sounds go from 0 to 7", Motion.EngineStep(0f, 15f) == 0 && Motion.EngineStep(15f, 15f) == 7 && Motion.EngineStep(-50f, 0f) == 7);

// ----- The game files -----
string data = Path.Combine(module, "ModuleData");
var items = XDocument.Load(Path.Combine(data, "quadbike_items.xml")).Root!.Elements("Item").ToList();
var item = items.Single(i => i.Attribute("Type")!.Value == "Horse");
var armor = items.Single(i => i.Attribute("Type")!.Value == "HorseHarness");
var monster = XDocument.Load(Path.Combine(data, "quadbike_monsters.xml")).Root!.Element("Monster")!;
Check("the item uses our monster", item.Descendants("Horse").Single().Attribute("monster")!.Value == "Monster." + monster.Attribute("id")!.Value);
Check("the armor fits the quad bike and nothing else", armor.Descendants("Armor").Single().Attribute("family_type")!.Value is var family
    && family == monster.Attribute("family_type")!.Value && int.Parse(family) > 8);
string give = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Quad/Ids.cs"));
Check("the code looks for the same items", items.All(i => give.Contains('"' + i.Attribute("id")!.Value + '"')));
string sounds = File.ReadAllText(Path.Combine(data, "module_sounds.xml"));
var wavs = Directory.GetFiles(Path.Combine(module, "ModuleSounds")).Select(Path.GetFileName).ToList();
Check($"all {wavs.Count} sound files are listed", wavs.Count == 17 && wavs.All(w => sounds.Contains('"' + w + '"')));
foreach (string name in Enumerable.Range(0, 8).Select(i => "quadbike/engine_" + i).Append("quadbike/start").Append("quadbike/wreck"))
    if (!sounds.Contains('"' + name + '"')) Check(name + " is listed", false);

Console.WriteLine(failed == 0 ? "All good." : failed + " failed.");
return failed;
