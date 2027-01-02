using System;
using System.Collections.Generic;

namespace MKVArsenal.Weapons
{
    // A 3D model as plain numbers: a list of triangles. This file knows nothing about the game,
    // so the same model can be drawn by tests/ without starting Bannerlord.
    //
    // Directions: Z points out of the barrel, Y is up, X is your left. (0,0,0) is your right hand. Units are meters.
    public class Shape
    {
        public struct Corner
        {
            public float X, Y, Z;    // where it is
            public float NX, NY, NZ; // which way the surface faces, for lighting
            public float U, V;       // which spot of the metal texture goes here
            public uint Tint;        // color of just this corner, as alpha-red-green-blue
        }

        public readonly List<Corner> Corners = new List<Corner>(); // every 3 corners form one triangle
        public uint Color = 0xFFFFFFFF;                            // color of the whole shape
        public bool Glows;                                         // made of light instead of metal
        public bool Rough;                                         // dull instead of polished
        public bool Cloth;                                         // woven instead of metal
        public bool Spins;                                         // turns with the minigun's barrels

        private const float TexturesPerMeter = 2f;

        // Where new parts are placed: a starting point and three directions. Changed by At and Home.
        private float[] _o = { 0, 0, 0 }, _x = { 1, 0, 0 }, _y = { 0, 1, 0 }, _z = { 0, 0, 1 };

        public Shape Home() => At(0, 0, 0, 0, 0, 1, 0, 1, 0);

        // Parts added after this are built at (x,y,z), with their own Z pointing along (zx,zy,zz)
        // and their own Y as close as possible to (ux,uy,uz).
        public Shape At(float x, float y, float z, float zx, float zy, float zz, float ux, float uy, float uz)
        {
            _o = new[] { x, y, z };
            _z = Unit(zx, zy, zz);
            _x = Cross(new[] { ux, uy, uz }, _z);
            _x = Unit(_x[0], _x[1], _x[2]);
            _y = Cross(_z, _x);
            return this;
        }

        // A round part, like on a lathe. The profile is pairs of (z, radius), followed from back to front.
        // Going back again with a smaller radius makes a hole.
        public Shape Lathe(int sides, params float[] profile)
        {
            for (int p = 0; p + 3 < profile.Length; p += 2)
            {
                float z0 = profile[p], r0 = profile[p + 1], z1 = profile[p + 2], r1 = profile[p + 3];
                float dz = z1 - z0, dr = r1 - r0, n = (float)Math.Sqrt(dz * dz + dr * dr);
                if (n < 1e-6f)
                {
                    continue;
                }
                for (int i = 0; i < sides; i++)
                {
                    Corner Point(int side, float z, float r)
                    {
                        double a = 2 * Math.PI * side / sides;
                        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                        bool flat = Math.Abs(dz) < 1e-6f; // a flat end: lay the texture on like a sticker
                        return Make(r * c, r * s, z, c * dz / n, s * dz / n, -dr / n,
                            flat ? r * c : (float)a * Math.Max(r0, r1), flat ? r * s : z + r);
                    }
                    Corner a0 = Point(i, z0, r0), b0 = Point(i + 1, z0, r0), a1 = Point(i, z1, r1), b1 = Point(i + 1, z1, r1);
                    if (r0 > 1e-6f)
                    {
                        Triangle(a0, b0, r1 > 1e-6f ? b1 : a1);
                    }
                    if (r1 > 1e-6f)
                    {
                        Triangle(a0, b1, a1);
                    }
                }
            }
            return this;
        }

        // A solid cylinder along Z with flat ends.
        public Shape Tube(float z0, float z1, float radius, int sides) => Lathe(sides, z0, 0, z0, radius, z1, radius, z1, 0);

        // A box given by two opposite corners.
        public Shape Box(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            Face(x1, y0, z0, 0, y1 - y0, 0, 0, 0, z1 - z0);
            Face(x0, y0, z0, 0, 0, z1 - z0, 0, y1 - y0, 0);
            Face(x0, y1, z0, 0, 0, z1 - z0, x1 - x0, 0, 0);
            Face(x0, y0, z0, x1 - x0, 0, 0, 0, 0, z1 - z0);
            Face(x0, y0, z1, x1 - x0, 0, 0, 0, y1 - y0, 0);
            Face(x0, y0, z0, 0, y1 - y0, 0, x1 - x0, 0, 0);
            return this;
        }

        // A smooth, bent part, like clay pulled along a curve. It stays on the middle plane of the gun (X = 0).
        // The path is groups of four numbers: Y, Z, half its width (along X), half its thickness.
        public Shape Sweep(int sides, params float[] path)
        {
            const int Steps = 5; // extra points between the given ones, so bends look round
            int count = path.Length / 4, rings = (count - 1) * Steps + 1;
            float At4(int i, int k) => path[Math.Max(0, Math.Min(count - 1, i)) * 4 + k];
            float Smooth(int ring, int k) // a curve that passes through every given point (Catmull-Rom)
            {
                int i = Math.Min(ring / Steps, count - 2);
                float t = (ring - i * Steps) / (float)Steps;
                float a = At4(i - 1, k), b = At4(i, k), c = At4(i + 1, k), d = At4(i + 2, k);
                return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }

            var points = new Corner[rings, sides + 1];
            var ends = new Corner[2, sides + 1];
            float along = 0;
            for (int r = 0; r < rings; r++)
            {
                int before = Math.Max(0, r - 1), after = Math.Min(rings - 1, r + 1);
                float y = Smooth(r, 0), z = Smooth(r, 1), wide = Smooth(r, 2), thick = Smooth(r, 3);
                float[] t = Unit(0, Smooth(after, 0) - Smooth(before, 0), Smooth(after, 1) - Smooth(before, 1));
                along += r == 0 ? 0 : (float)Math.Sqrt(Math.Pow(y - Smooth(r - 1, 0), 2) + Math.Pow(z - Smooth(r - 1, 1), 2));
                for (int i = 0; i <= sides; i++)
                {
                    double a = 2 * Math.PI * i / sides;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    float[] n = Unit(c / wide, s / thick * t[2], -s / thick * t[1]);
                    points[r, i] = Make(wide * c, y + thick * s * t[2], z - thick * s * t[1], n[0], n[1], n[2], (float)a * (wide + thick) / 2, along);
                    if (r == 0 || r == rings - 1)
                    {
                        float way = r == 0 ? -1 : 1;
                        ends[r == 0 ? 0 : 1, i] = Make(wide * c, y + thick * s * t[2], z - thick * s * t[1], 0, way * t[1], way * t[2], wide * c, thick * s);
                    }
                }
            }
            for (int i = 0; i < sides; i++)
            {
                for (int r = 0; r + 1 < rings; r++)
                {
                    Triangle(points[r, i], points[r, i + 1], points[r + 1, i + 1]);
                    Triangle(points[r, i], points[r + 1, i + 1], points[r + 1, i]);
                }
                if (i > 0 && i < sides - 1)
                {
                    Triangle(ends[0, 0], ends[0, i + 1], ends[0, i]);
                    Triangle(ends[1, 0], ends[1, i], ends[1, i + 1]);
                }
            }
            return this;
        }

        // A part with hard edges, like something milled from a block: a stack of rectangles with cut-off corners, joined up.
        // Each ring is four numbers: Z, half its size along X, half along Y, how much of each corner is cut off.
        public Shape Loft(params float[] rings)
        {
            int count = rings.Length / 4;
            float[][] Ring(int r)
            {
                float z = rings[r * 4], a = rings[r * 4 + 1], b = rings[r * 4 + 2], c = rings[r * 4 + 3];
                return new[]
                {
                    new[] { a, c - b, z }, new[] { a, b - c, z }, new[] { a - c, b, z }, new[] { c - a, b, z },
                    new[] { -a, b - c, z }, new[] { -a, c - b, z }, new[] { c - a, -b, z }, new[] { a - c, -b, z },
                };
            }
            float[][] first = Ring(0), last = Ring(count - 1);
            for (int i = 1; i < 7; i++)
            {
                Flat(first[0], first[i + 1], first[i]);
                Flat(last[0], last[i], last[i + 1]);
            }
            for (int r = 0; r + 1 < count; r++)
            {
                float[][] low = Ring(r), high = Ring(r + 1);
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) % 8;
                    Flat(low[i], low[j], high[j]);
                    Flat(low[i], high[j], high[i]);
                }
            }
            return this;
        }

        // A tall plate with cut-off corners that curves back toward its left and right edges, like a shield.
        // Its front faces Z. "bow" is how strongly it curves: the edge sits bow x (half width) squared further back.
        public Shape Plate(float halfWidth, float halfHeight, float cut, float thick, float bow)
        {
            const int Columns = 16;
            float X(int i) => i == 0 ? -halfWidth : i == Columns ? halfWidth
                : (halfWidth - cut) * (2f * (i - 1) / (Columns - 2) - 1f);
            float Top(float x) => halfHeight - Math.Max(0f, Math.Abs(x) - (halfWidth - cut));
            Corner Point(float x, float y, int side)
            {
                float[] n = Unit(2 * bow * x, 0, 1);
                return Make(x, y, side * thick / 2 - bow * x * x, side * n[0], 0, side * n[2], side * x, y);
            }
            float[] Edge(float x, float y, int side) => new[] { x, y, side * thick / 2 - bow * x * x };
            for (int i = 0; i < Columns; i++)
            {
                float a = X(i), b = X(i + 1), ta = Top(a), tb = Top(b);
                foreach (int side in new[] { 1, -1 })
                {
                    Corner p = Point(a, -ta, side), q = Point(b, -tb, side), r = Point(b, tb, side), t = Point(a, ta, side);
                    Triangle(p, side > 0 ? q : r, side > 0 ? r : q);
                    Triangle(p, side > 0 ? r : t, side > 0 ? t : r);
                }
                Flat(Edge(a, ta, 1), Edge(b, tb, 1), Edge(b, tb, -1));
                Flat(Edge(a, ta, 1), Edge(b, tb, -1), Edge(a, ta, -1));
                Flat(Edge(a, -ta, 1), Edge(b, -tb, -1), Edge(b, -tb, 1));
                Flat(Edge(a, -ta, 1), Edge(a, -ta, -1), Edge(b, -tb, -1));
            }
            foreach (int side in new[] { 1, -1 })
            {
                float x = side * halfWidth, t = Top(x);
                Flat(Edge(x, -t, side), Edge(x, -t, -side), Edge(x, t, -side));
                Flat(Edge(x, -t, side), Edge(x, t, -side), Edge(x, t, side));
            }
            return this;
        }

        // A little four-sided spike standing on a surface that faces Z.
        public Shape Stud(float x, float y, float half, float height)
        {
            var tip = new[] { x, y, height };
            var foot = new[] { new[] { x + half, y - half, 0 }, new[] { x + half, y + half, 0 }, new[] { x - half, y + half, 0 }, new[] { x - half, y - half, 0 } };
            for (int i = 0; i < 4; i++)
            {
                Flat(foot[i], foot[(i + 1) % 4], tip);
            }
            return this;
        }

        // A flat part cut from sheet metal, like a blade: a grid of points, each with Y, Z and half its thickness (along X).
        // Every row has the same number of points. Thickness 0 makes a sharp edge.
        public Shape Slab(int columns, params float[] points)
        {
            int rows = points.Length / 3 / columns;
            float[] P(int r, int c, int side)
            {
                int i = (r * columns + c) * 3;
                return new[] { side * points[i + 2], points[i], points[i + 1] };
            }
            float Turn(float[] a, float[] b, float[] c) => (b[1] - a[1]) * (c[2] - a[2]) - (b[2] - a[2]) * (c[1] - a[1]);
            var faces = new List<float[][]>();
            float sum = 0;
            for (int r = 0; r + 1 < rows; r++)
            {
                for (int c = 0; c + 1 < columns; c++)
                {
                    foreach (int side in new[] { 1, -1 })
                    {
                        float[] a = P(r, c, side), b = P(r, c + 1, side), d = P(r + 1, c + 1, side), e = P(r + 1, c, side);
                        faces.Add(new[] { a, b, d });
                        faces.Add(new[] { a, d, e });
                        sum += Turn(a, b, d) + Turn(a, d, e);
                    }
                }
            }
            bool flip = sum < 0; // the points may go around either way
            foreach (float[][] f in faces)
            {
                float turn = Turn(f[0], f[1], f[2]);
                if (flip ? turn > 1e-8f : turn < -1e-8f)
                {
                    throw new ArgumentException("A slab folds over itself near Y " + f[0][1] + ", Z " + f[0][2]);
                }
            }
            for (int i = 0; i < faces.Count; i++)
            {
                bool front = i / 2 % 2 == 0;
                float[][] f = faces[i];
                if (front != flip)
                {
                    Flat(f[0], f[1], f[2]);
                }
                else
                {
                    Flat(f[0], f[2], f[1]);
                }
            }
            // The rim: walk once around the outside.
            var rim = new List<int[]>();
            for (int c = 0; c < columns; c++) rim.Add(new[] { 0, c });
            for (int r = 1; r < rows; r++) rim.Add(new[] { r, columns - 1 });
            for (int c = columns - 2; c >= 0; c--) rim.Add(new[] { rows - 1, c });
            for (int r = rows - 2; r > 0; r--) rim.Add(new[] { r, 0 });
            if (flip)
            {
                rim.Reverse();
            }
            for (int i = 0; i < rim.Count; i++)
            {
                int[] a = rim[i], b = rim[(i + 1) % rim.Count];
                Flat(P(a[0], a[1], 1), P(a[0], a[1], -1), P(b[0], b[1], -1));
                Flat(P(a[0], a[1], 1), P(b[0], b[1], -1), P(b[0], b[1], 1));
            }
            return this;
        }

        // A piece of cloth: a grid of points, bent any way you like, with a color for each square.
        // "where" gives a point's X, Y, Z; the front is the side you see it from when columns go right and rows go down.
        // Without a back you can't see it from behind.
        public Shape Sheet(int columns, int rows, float thick, Func<int, int, float[]> where, Func<int, int, uint> color, bool back = true)
        {
            // Which way the cloth faces at a point, from its neighbors. This makes the folds look soft.
            float[] Facing(int c, int r)
            {
                float[] a = where(Math.Max(0, c - 1), r), b = where(Math.Min(columns - 1, c + 1), r);
                float[] d = where(c, Math.Min(rows - 1, r + 1)), e = where(c, Math.Max(0, r - 1));
                float[] n = Cross(new[] { b[0] - a[0], b[1] - a[1], b[2] - a[2] }, new[] { e[0] - d[0], e[1] - d[1], e[2] - d[2] });
                return Unit(n[0], n[1], n[2]);
            }
            Corner Point(int c, int r, int side, uint tint)
            {
                float[] p = where(c, r), n = Facing(c, r);
                float h = side * thick / 2;
                Corner k = Make(p[0] + n[0] * h, p[1] + n[1] * h, p[2] + n[2] * h, side * n[0], side * n[1], side * n[2], p[0], p[2]);
                k.Tint = tint;
                return k;
            }
            for (int r = 0; r + 1 < rows; r++)
            {
                for (int c = 0; c + 1 < columns; c++)
                {
                    uint tint = color(c, r);
                    foreach (int side in back ? new[] { 1, -1 } : new[] { 1 })
                    {
                        Corner a = Point(c, r, side, tint), b = Point(c, r + 1, side, tint), d = Point(c + 1, r + 1, side, tint), e = Point(c + 1, r, side, tint);
                        Triangle(a, side > 0 ? b : d, side > 0 ? d : b);
                        Triangle(a, side > 0 ? d : e, side > 0 ? e : d);
                    }
                }
            }
            return this;
        }

        // One triangle with a single flat direction. Skips triangles squeezed to nothing.
        private void Flat(float[] a, float[] b, float[] c)
        {
            float[] n = Cross(new[] { b[0] - a[0], b[1] - a[1], b[2] - a[2] }, new[] { c[0] - a[0], c[1] - a[1], c[2] - a[2] });
            float size = (float)Math.Sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]);
            if (size < 1e-9f)
            {
                return;
            }
            // Lay the metal texture on from the side this triangle faces most.
            float ax = Math.Abs(n[0]), ay = Math.Abs(n[1]), az = Math.Abs(n[2]);
            Corner Point(float[] p) => Make(p[0], p[1], p[2], n[0] / size, n[1] / size, n[2] / size,
                ax > ay && ax > az ? p[1] : p[0], az >= ax && az >= ay ? p[1] : p[2]);
            Triangle(Point(a), Point(b), Point(c));
        }

        // A flat bar from one point to another: wide along X, thick the other way.
        public Shape Bar(float x0, float y0, float z0, float x1, float y1, float z1, float wide, float thick)
        {
            float dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, length = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            // "Up" for the bar is whatever is square to both the bar and X.
            At(x0, y0, z0, dx, dy, dz, 0, dz, -dy);
            Box(-wide / 2, -thick / 2, 0, wide / 2, thick / 2, length);
            return Home();
        }

        // A streak of light along Z: brightest in the middle, fading to nothing at both ends and around the edge.
        // It looks the same from both ends, so it doesn't matter which end the game puts first.
        public Shape Streak(float halfLength, float radius, uint color, int sides)
        {
            for (int end = -1; end <= 1; end += 2)
            {
                for (int i = 0; i < sides; i++)
                {
                    double a = 2 * Math.PI * i / sides, b = 2 * Math.PI * (i + 1) / sides;
                    Corner middleA = Make(radius * (float)Math.Cos(a), radius * (float)Math.Sin(a), 0, (float)Math.Cos(a), (float)Math.Sin(a), 0, 0, 0);
                    Corner middleB = Make(radius * (float)Math.Cos(b), radius * (float)Math.Sin(b), 0, (float)Math.Cos(b), (float)Math.Sin(b), 0, 0, 0);
                    Corner tip = Make(0, 0, end * halfLength, (float)Math.Cos((a + b) / 2), (float)Math.Sin((a + b) / 2), 0, 0, 0);
                    middleA.Tint = middleB.Tint = color;
                    tip.Tint = 0x00000000;
                    if (end > 0)
                    {
                        Triangle(middleA, middleB, tip);
                    }
                    else
                    {
                        Triangle(middleB, middleA, tip);
                    }
                }
            }
            return this;
        }

        // A flat rectangle: one corner plus two edges. It faces the direction of edge1 x edge2.
        private void Face(float x, float y, float z, float ax, float ay, float az, float bx, float by, float bz)
        {
            float[] n = Cross(new[] { ax, ay, az }, new[] { bx, by, bz });
            n = Unit(n[0], n[1], n[2]);
            float la = (float)Math.Sqrt(ax * ax + ay * ay + az * az), lb = (float)Math.Sqrt(bx * bx + by * by + bz * bz);
            Corner Point(float s, float t) => Make(x + ax * s + bx * t, y + ay * s + by * t, z + az * s + bz * t, n[0], n[1], n[2], la * s, lb * t);
            Triangle(Point(0, 0), Point(1, 0), Point(1, 1));
            Triangle(Point(0, 0), Point(1, 1), Point(0, 1));
        }

        // The same triangles without repeated corners: each different corner once, plus which three make each triangle.
        // Neighbors share corners, so the game has far fewer to store and draw.
        public void Weld(out List<Corner> unique, out int[] triangles)
        {
            unique = new List<Corner>();
            triangles = new int[Corners.Count];
            var seen = new Dictionary<(float, float, float, float, float, float, (float, float, uint)), int>();
            for (int i = 0; i < Corners.Count; i++)
            {
                Corner c = Corners[i];
                var key = (c.X, c.Y, c.Z, c.NX, c.NY, c.NZ, (c.U, c.V, c.Tint));
                if (!seen.TryGetValue(key, out triangles[i]))
                {
                    triangles[i] = seen[key] = unique.Count;
                    unique.Add(c);
                }
            }
        }

        // Moves a point from the part's own directions to the model's.
        private Corner Make(float x, float y, float z, float nx, float ny, float nz, float u, float v) => new Corner
        {
            X = _o[0] + _x[0] * x + _y[0] * y + _z[0] * z,
            Y = _o[1] + _x[1] * x + _y[1] * y + _z[1] * z,
            Z = _o[2] + _x[2] * x + _y[2] * y + _z[2] * z,
            NX = _x[0] * nx + _y[0] * ny + _z[0] * nz,
            NY = _x[1] * nx + _y[1] * ny + _z[1] * nz,
            NZ = _x[2] * nx + _y[2] * ny + _z[2] * nz,
            U = u * TexturesPerMeter,
            V = v * TexturesPerMeter,
            Tint = 0xFFFFFFFF,
        };

        private void Triangle(Corner a, Corner b, Corner c)
        {
            Corners.Add(a);
            Corners.Add(b);
            Corners.Add(c);
        }

        private static float[] Cross(float[] a, float[] b) =>
            new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };

        private static float[] Unit(float x, float y, float z)
        {
            float n = (float)Math.Sqrt(x * x + y * y + z * z);
            return new[] { x / n, y / n, z / n };
        }
    }
}
