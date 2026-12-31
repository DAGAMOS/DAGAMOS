using System;
using TaleWorlds.Library;

namespace HomingProjectiles
{
    // The pure geometry of homing. Nothing in here knows about the game's battles,
    // which lets the tests folder check it without starting Bannerlord.
    // A Vec3 is three numbers (x, y, z). It can mean a place, or a direction with a speed.
    public static class HomingMath
    {
        // Where to aim so the arrow meets a moving target: its position now, plus how far
        // it will move in the time the arrow needs to get there.
        public static Vec3 PredictTarget(Vec3 arrowPos, float arrowSpeed, Vec3 targetPos, Vec3 targetVelocity)
        {
            float distance = Length(targetPos - arrowPos);
            float time = Math.Min(distance / Math.Max(arrowSpeed, 1f), 2f); // Don't guess more than 2 seconds ahead.
            return targetPos + targetVelocity * time;
        }

        // Turns the arrow toward the aim point, by at most maxTurn radians.
        // The arrow's speed stays exactly the same, so its damage isn't changed by steering.
        public static Vec3 Steer(Vec3 velocity, Vec3 toAim, float maxTurn)
        {
            float speed = Length(velocity);
            float aimLength = Length(toAim);
            if (speed < 0.001f || aimLength < 0.001f)
            {
                return velocity;
            }

            Vec3 from = velocity * (1f / speed);
            Vec3 to = toAim * (1f / aimLength);
            float angle = AngleBetween(from, to);
            if (angle <= maxTurn)
            {
                return to * speed; // Close enough to point straight at it.
            }

            // "sideways" is the part of the wanted direction at a right angle to where we're going.
            // Mixing a bit of it in rotates the arrow by exactly maxTurn.
            Vec3 sideways = to - from * Dot(from, to);
            float sidewaysLength = Length(sideways);
            if (sidewaysLength < 0.0001f)
            {
                return velocity; // Target is exactly behind: there is no "correct" way to turn.
            }
            sideways = sideways * (1f / sidewaysLength);
            return (from * (float)Math.Cos(maxTurn) + sideways * (float)Math.Sin(maxTurn)) * speed;
        }

        // The angle between two directions, in radians (0 = same way, pi = opposite).
        public static float AngleBetween(Vec3 a, Vec3 b)
        {
            float lengths = Length(a) * Length(b);
            if (lengths < 0.000001f)
            {
                return 0f;
            }
            return (float)Math.Acos(Math.Max(-1f, Math.Min(1f, Dot(a, b) / lengths)));
        }

        // How good a target is; lower is better. Left/right aim counts most. Up/down counts less,
        // because you naturally aim above a far enemy. Distance only breaks near-ties.
        public static float Score(Vec3 direction, Vec3 toTarget)
        {
            float sideAngle = AngleBetween(new Vec3(direction.x, direction.y, 0f), new Vec3(toTarget.x, toTarget.y, 0f));
            float fullAngle = AngleBetween(direction, toTarget);
            return sideAngle + 0.3f * fullAngle + 0.0005f * Length(toTarget);
        }

        public static float ToRadians(float degrees) => degrees * (float)Math.PI / 180f;

        public static float Dot(Vec3 a, Vec3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        public static float Length(Vec3 v) => (float)Math.Sqrt(Dot(v, v));
    }
}
