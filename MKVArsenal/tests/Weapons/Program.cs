using System;
using System.Globalization;
using System.IO;
using System.Linq;
using MKVArsenal.Weapons;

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
    ("hammer", BreachingModels.Hammer()), ("shield", BreachingModels.Shield()),
    ("sword", BladeModels.Sword()), ("sword_sheathed", BladeModels.SwordSheathed()), ("sword_sheath", BladeModels.SwordSheathOnly()),
    ("knife", BladeModels.Knife()), ("knife_sheathed", BladeModels.KnifeSheathed()), ("knife_sheath", BladeModels.KnifeSheathOnly()),
    ("tomahawk", BladeModels.Tomahawk()), ("pistol", PistolModels.Pistol()), ("pouch", PistolModels.Pouch()),
    ("banner", BannerModels.Standard()) })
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
            FormattableString.Invariant($"{c.X} {c.Y + (name == "gun" && k >= Models.FirstSpinning ? Models.BarrelAxisY : 0)} {c.Z} {(s.Cloth ? c.Tint : s.Color)} {c.NX} {c.NY} {c.NZ} {(s.Cloth ? 2 : s.Rough ? 1 : 0)}{(name == "banner" && k == BannerModels.LogoPart ? $" {c.U} {c.V}" : "")}"))));
}
// The game crashes on a weapon without holsters, even a bullet that is never worn. That broke autofire in v1.0.0.
var items = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "weapon_items.xml")).Root!.Elements("Item").ToList();
foreach (var item in items)
    Check($"{item.Attribute("id")!.Value} has item_holsters", !string.IsNullOrEmpty(item.Attribute("item_holsters")?.Value));
foreach (var item in items.Where(i => i.Attribute("Type")!.Value == "Bolts"))
{
    var flags = item.Descendants("WeaponFlags").Single();
    Check($"{item.Attribute("id")!.Value} goes through people", flags.Attribute("MultiplePenetration")?.Value == "true");
    Check($"{item.Attribute("id")!.Value} is stopped by shields", flags.Attribute("CanPenetrateShield") == null && flags.Attribute("BonusAgainstShield")?.Value == "true");
}

// The damage on each tooltip (from the XML) should be what a good hit really does.
foreach (var item in items)
    foreach (var w in item.Descendants("Weapon"))
    {
        string id = item.Attribute("id")!.Value, kind = w.Attribute("weapon_class")!.Value;
        if (kind == "ThrowingAxe" || GearBalance.For(id, kind) is not { } balance) continue;
        float N(string name) => float.Parse(w.Attribute(name)?.Value ?? "0", CultureInfo.InvariantCulture);
        float weight = float.Parse(item.Attribute("weight")!.Value, CultureInfo.InvariantCulture), length = N("weapon_length") / 100;
        float spread = Math.Min(0.4f / length, 1);
        float swing = balance.Swing * Enumerable.Range(0, 5).Select(i => 0.75f + spread * i / 4).Where(p => p < 1)
            .Max(p => Hit(N("speed_rating") / 4.5454545f, p, weight, length, balance.Inertia, balance.Center));
        Check($"{id} {w.Attribute("item_usage")!.Value}: swing says {N("swing_damage")}, a good hit does about {swing:0}", Math.Abs(swing - N("swing_damage")) < 6);
        if (N("thrust_damage") == 0) continue;
        float speed = N("thrust_speed") / 11.764706f, thrust = balance.Thrust * 0.0625f * (weight + 2.5f) * speed * speed;
        Check($"{id} {w.Attribute("item_usage")!.Value}: thrust says {N("thrust_damage")}, a good hit does about {thrust:0}", Math.Abs(thrust - N("thrust_damage")) < 6);
    }
foreach (string id in new[] { "dagamos_combat_knife", "dagamos_pistol", "dagamos_pistol_ammo" })
    Check($"{id} is a civilian weapon", items.Single(i => i.Attribute("id")!.Value == id).Element("Flags")!.Attribute("Civilian")?.Value == "true");

// The clan's logo must be the right way around from both sides: up is up, and its right is your right.
Shape badge = BannerModels.Standard()[BannerModels.LogoPart];
Check("the banner's logo isn't mirrored or upside down", badge.Corners.Chunk(3).All(t =>
{
    double Area(double ax, double ay, double bx, double by, double cx, double cy) => (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
    // Seen from the front (+Y), right is -X.
    double right = t[0].NY > 0 ? -1 : 1, seen = Area(right * t[0].X, t[0].Z, right * t[1].X, t[1].Z, right * t[2].X, t[2].Z);
    return Math.Abs(seen) < 1e-7 || t.All(c => Math.Abs(c.NY) < .05) || seen * Area(t[0].U, t[0].V, t[1].U, t[1].V, t[2].U, t[2].V) > 0;
}));
Check("the badge stays inside the painted picture", badge.Corners.All(c => c.U is > 0.2f and < 0.8f && c.V is > 0.2f and < 0.8f));

// The logo's id must match in the banner editor's list and in its small picture.
string Data(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));
string icon = System.Xml.Linq.XDocument.Parse(Data("banner_icons.xml")).Descendants("Icon").Single().Attribute("id")!.Value;
Check("the logo has a picture for the banner editor", System.Xml.Linq.XDocument.Parse(Data("MKVArsenalSpriteData.xml")).Descendants("GenericSprite").Single().Element("Name")!.Value == icon);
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
