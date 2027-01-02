using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Minigun;

int failed = 0;
void Check(string what, bool ok)
{
    Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
    if (!ok) failed++;
}

int Fire(int fps, float seconds, float spinUp, float rate)
{
    var clock = new FireClock();
    int total = 0;
    for (int i = 0; i < (int)Math.Round(seconds * fps); i++) total += clock.Tick(1f / fps, spinUp, rate);
    return total;
}

foreach (int fps in new[] { 20, 60, 144 })
{
    int n = Fire(fps, 4.5f, 0.5f, 25f);
    Check($"{fps} fps: 4 s at 25/s gives about 100 bullets (got {n})", Math.Abs(n - 100) <= 2);
}
Check("nothing fires during spin-up", Fire(60, 0.45f, 0.5f, 25f) == 0);
Check("a lag spike doesn't dump bullets", new FireClock().Tick(3f, 0f, 60f) <= 6);

foreach (var (name, shapes) in new[] { ("gun", Models.Gun()), ("ammo", Models.AmmoBox()), ("round", Models.Round()), ("tracer", Models.Tracer()),
    ("hammer", BreachingModels.Hammer()), ("shield", BreachingModels.Shield()) })
{
    int wrong = 0, count = 0;
    foreach (var s in shapes)
        for (int i = 0; i < s.Corners.Count; i += 3, count++)
        {
            var (a, b, c) = (s.Corners[i], s.Corners[i + 1], s.Corners[i + 2]);
            float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            float dot = (uy * vz - uz * vy) * (a.NX + b.NX + c.NX) + (uz * vx - ux * vz) * (a.NY + b.NY + c.NY) + (ux * vy - uy * vx) * (a.NZ + b.NZ + c.NZ);
            if (!(dot > 0)) wrong++;
        }
    int before = 0, after = 0;
    bool same = true;
    foreach (var s in shapes)
    {
        s.Weld(out var unique, out var triangles);
        before += s.Corners.Count;
        after += unique.Count;
        same &= triangles.Length == s.Corners.Count && triangles.Select((t, i) => unique[t].Equals(s.Corners[i])).All(x => x);
    }
    Check($"{name}: sharing corners keeps the same triangles ({before} corners become {after})", same);
    Check($"{name}: all {count} triangles face outward ({wrong} wrong)", wrong == 0);
    if (args.Length > 0)
        File.WriteAllLines(Path.Combine(args[0], name + ".txt"), shapes.SelectMany((s, k) => s.Corners.Select(c =>
            FormattableString.Invariant($"{c.X} {c.Y + (name == "gun" && k >= Models.FirstSpinning ? Models.BarrelAxisY : 0)} {c.Z} {s.Color} {c.NX} {c.NY} {c.NZ} {(s.Rough ? 1 : 0)}"))));
}
// The game crashes on a weapon without holsters, even a bullet that is never worn. That broke autofire in v1.0.0.
var items = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "minigun_items.xml")).Root!.Elements("Item").ToList();
foreach (var item in items)
    Check($"{item.Attribute("id")!.Value} has item_holsters", !string.IsNullOrEmpty(item.Attribute("item_holsters")?.Value));
foreach (var item in items.Where(i => i.Attribute("Type")!.Value == "Bolts"))
{
    var flags = item.Descendants("WeaponFlags").Single();
    Check($"{item.Attribute("id")!.Value} goes through people", flags.Attribute("MultiplePenetration")?.Value == "true");
    Check($"{item.Attribute("id")!.Value} is stopped by shields", flags.Attribute("CanPenetrateShield") == null && flags.Attribute("BonusAgainstShield")?.Value == "true");
}

// The numbers on the hammer's tooltip (from the XML) should be what its hits really do.
var hammer = items.Single(i => i.Attribute("id")!.Value == "dagamos_breaching_hammer");
foreach (var w in hammer.Descendants("Weapon"))
{
    float N(string name) => float.Parse(w.Attribute(name)!.Value, CultureInfo.InvariantCulture);
    bool two = w.Attribute("weapon_class")!.Value == "TwoHandedMace";
    float weight = float.Parse(hammer.Attribute("weight")!.Value, CultureInfo.InvariantCulture);
    float best = Enumerable.Range(0, 5).Max(i => Hit(N("speed_rating") / 4.5454545f, 0.75f + 0.045f * i, weight, N("weapon_length") / 100, HammerBalance.Inertia, HammerBalance.Center));
    float damage = best * (two ? HammerBalance.TwoHanded : HammerBalance.OneHanded);
    Check($"hammer {w.Attribute("item_usage")!.Value}: says {N("swing_damage")}, a good hit does about {damage:0}", Math.Abs(damage - N("swing_damage")) < 6);
}
return failed;

// The game's own formula for how hard a swing lands (CombatStatCalculator.CalculateStrikeMagnitudeForSwing).
static float Hit(float speed, float where, float weight, float length, float inertia, float center)
{
    float arm = length * where - center, v = speed * (0.5f + center);
    float push = (v + speed * arm) / (1 / weight + arm * arm / inertia);
    float v2 = v - push / weight, spin2 = speed - push * arm / inertia;
    float lost = 0.5f * weight * (v * v - v2 * v2) + 0.5f * inertia * (speed * speed - spin2 * spin2) + 0.5f;
    return 0.067f * lost;
}
