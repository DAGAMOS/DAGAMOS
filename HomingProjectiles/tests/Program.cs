using System;
using HomingProjectiles;
using TaleWorlds.Library;

namespace TaleWorlds.Library
{
    // A tiny stand-in for the game's Vec3, so the test doesn't need the game.
    public struct Vec3
    {
        public float x, y, z;
        public Vec3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vec3 operator *(Vec3 a, float f) => new Vec3(a.x * f, a.y * f, a.z * f);
    }
}

static class Program
{
    static int _failed;

    static void Check(string name, bool ok)
    {
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + name);
        if (!ok) _failed++;
    }

    // Flies an arrow with gravity at 60 frames a second and returns how close it gets.
    static float ClosestDistance(Vec3 velocity, Vec3 target, Vec3 targetVelocity, float turnRate)
    {
        const float dt = 1f / 60f;
        Vec3 arrow = new Vec3(0, 0, 1.7f);
        float best = float.MaxValue;
        for (float t = 0; t < 6f; t += dt)
        {
            Vec3 toTarget = target - arrow;
            if (turnRate > 0 && HomingMath.AngleBetween(velocity, toTarget) < HomingMath.ToRadians(100f))
            {
                Vec3 aim = HomingMath.PredictTarget(arrow, HomingMath.Length(velocity), target, targetVelocity);
                velocity = HomingMath.Steer(velocity, aim - arrow, HomingMath.ToRadians(turnRate) * dt);
            }
            velocity += new Vec3(0, 0, -9.81f * dt);
            // Small steps, so a fast arrow can't skip over the target between frames.
            for (int i = 0; i < 20; i++)
            {
                arrow += velocity * (dt / 20);
                target += targetVelocity * (dt / 20);
                best = Math.Min(best, HomingMath.Length(target - arrow));
            }
        }
        return best;
    }

    static int Main()
    {
        Vec3 v = new Vec3(0, 60, 0);
        Vec3 turned = HomingMath.Steer(v, new Vec3(50, 0, 0), HomingMath.ToRadians(10));
        Check("steering keeps the speed", Math.Abs(HomingMath.Length(turned) - 60) < 0.01f);
        Check("steering turns exactly the limit", Math.Abs(HomingMath.AngleBetween(v, turned) - HomingMath.ToRadians(10)) < 0.001f);
        Check("steering turns toward the target", turned.x > 0);
        Check("small turns point straight at the target",
            HomingMath.AngleBetween(HomingMath.Steer(v, new Vec3(1, 60, 0), 1f), new Vec3(1, 60, 0)) < 0.001f);
        Vec3 behind = HomingMath.Steer(v, new Vec3(0, -5, 0), 0.1f);
        Check("target exactly behind gives a sane answer", Math.Abs(HomingMath.Length(behind) - 60) < 0.01f);
        Check("zero distance gives a sane answer", HomingMath.Length(HomingMath.Steer(v, new Vec3(0, 0, 0), 0.1f)) == 60f);

        Vec3 still = new Vec3(0, 0, 0);
        Vec3 off20 = new Vec3(60 * (float)Math.Sin(0.35), 60 * (float)Math.Cos(0.35), 3);
        float normal = ClosestDistance(off20, new Vec3(0, 60, 1.3f), still, 0);
        Check($"without homing, 20 degrees off misses ({normal:0.0} m)", normal > 5f);
        float homing = ClosestDistance(off20, new Vec3(0, 60, 1.3f), still, 180);
        Check($"homing hits a standing target at 60 m ({homing:0.00} m)", homing < 0.25f);
        float runner = ClosestDistance(off20, new Vec3(0, 60, 1.3f), new Vec3(6, 0, 0), 180);
        Check($"homing hits a runner ({runner:0.00} m)", runner < 0.25f);
        float horse = ClosestDistance(off20, new Vec3(0, 80, 2.3f), new Vec3(-15, 3, 0), 180);
        Check($"homing hits a galloping rider ({horse:0.00} m)", horse < 0.25f);
        float lob = ClosestDistance(new Vec3(0, 57, 18), new Vec3(3, 120, 1.3f), still, 180);
        Check($"homing hits from a high lob at 120 m ({lob:0.00} m)", lob < 0.25f);

        Vec3 up = new Vec3(0, 57, 10);
        Check("aiming above a far enemy picks them over one at the side",
            HomingMath.Score(up, new Vec3(0, 100, 0)) < HomingMath.Score(up, new Vec3(4, 15, 0)));

        Console.WriteLine(_failed == 0 ? "All passed." : _failed + " failed.");
        return _failed;
    }
}
