using System;
using System.Collections.Generic;

namespace Minigun
{
    // A 3D model as plain numbers: a list of triangles. This file knows nothing about the game,
    // so the same model can be drawn by tests/ without starting Bannerlord.
    //
    // Directions: Z points out of the barrel, Y is up, X is sideways. (0,0,0) is your right hand. Units are meters.
    public class Shape
    {
        public struct Corner
        {
            public float X, Y, Z;    // where it is
            public float NX, NY, NZ; // which way the surface faces, for lighting
            public float U, V;       // which spot of the metal texture goes here
        }

        public readonly List<Corner> Corners = new List<Corner>(); // every 3 corners form one triangle
        public uint Color = 0xFFFFFFFF;                            // tint, as alpha-red-green-blue

        private const float TexturesPerMeter = 2f;

        // A cylinder along Z from z0 to z1, centered on (cx, cy), with flat caps. r0 and r1 let it taper.
        public Shape Tube(float cx, float cy, float z0, float z1, float r0, float r1, int sides)
        {
            float slope = (r0 - r1) / (z1 - z0);
            float length = (float)Math.Sqrt(1f + slope * slope);
            for (int i = 0; i < sides; i++)
            {
                double a = 2 * Math.PI * i / sides, b = 2 * Math.PI * (i + 1) / sides;
                float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), cb = (float)Math.Cos(b), sb = (float)Math.Sin(b);
                float ua = (float)a * r0 * TexturesPerMeter, ub = (float)b * r0 * TexturesPerMeter;
                Corner a0 = Side(cx, cy, z0, r0, ca, sa, slope, length, ua), b0 = Side(cx, cy, z0, r0, cb, sb, slope, length, ub);
                Corner a1 = Side(cx, cy, z1, r1, ca, sa, slope, length, ua), b1 = Side(cx, cy, z1, r1, cb, sb, slope, length, ub);
                Triangle(a0, b0, b1);
                Triangle(a0, b1, a1);
                Triangle(Cap(cx, cy, z1, 0, 0, 0, 1), Cap(cx, cy, z1, r1, ca, sa, 1), Cap(cx, cy, z1, r1, cb, sb, 1));
                Triangle(Cap(cx, cy, z0, 0, 0, 0, -1), Cap(cx, cy, z0, r0, cb, sb, -1), Cap(cx, cy, z0, r0, ca, sa, -1));
            }
            return this;
        }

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

        // A flat rectangle: one corner plus two edges. It faces the direction of edge1 x edge2.
        private void Face(float x, float y, float z, float ax, float ay, float az, float bx, float by, float bz)
        {
            float nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx;
            float n = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            float la = (float)Math.Sqrt(ax * ax + ay * ay + az * az) * TexturesPerMeter;
            float lb = (float)Math.Sqrt(bx * bx + by * by + bz * bz) * TexturesPerMeter;
            Corner At(float s, float t) => new Corner
            {
                X = x + ax * s + bx * t, Y = y + ay * s + by * t, Z = z + az * s + bz * t,
                NX = nx / n, NY = ny / n, NZ = nz / n, U = la * s, V = lb * t,
            };
            Triangle(At(0, 0), At(1, 0), At(1, 1));
            Triangle(At(0, 0), At(1, 1), At(0, 1));
        }

        private static Corner Side(float cx, float cy, float z, float r, float cos, float sin, float slope, float length, float u) => new Corner
        {
            X = cx + r * cos, Y = cy + r * sin, Z = z,
            NX = cos / length, NY = sin / length, NZ = slope / length, U = u, V = z * TexturesPerMeter,
        };

        private static Corner Cap(float cx, float cy, float z, float r, float cos, float sin, float facing) => new Corner
        {
            X = cx + r * cos, Y = cy + r * sin, Z = z, NZ = facing,
            U = r * cos * TexturesPerMeter, V = r * sin * TexturesPerMeter,
        };

        private void Triangle(Corner a, Corner b, Corner c)
        {
            Corners.Add(a);
            Corners.Add(b);
            Corners.Add(c);
        }
    }
}
