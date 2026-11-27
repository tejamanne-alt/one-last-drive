using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>Oriented box on the ground plane (xz).</summary>
    public struct Obb
    {
        public Vector2 Center;
        public Vector2 AxisX; // right
        public Vector2 AxisZ; // forward
        public float HalfX, HalfZ;

        public Obb(Vector2 center, float yaw, float halfX, float halfZ)
        {
            Center = center;
            AxisZ = MathX.Forward(yaw);
            AxisX = MathX.Right(yaw);
            HalfX = halfX;
            HalfZ = halfZ;
        }

        public Vector2 Corner(int i)
        {
            float sx = (i == 0 || i == 3) ? -1f : 1f;
            float sz = (i < 2) ? 1f : -1f;
            return Center + AxisX * (HalfX * sx) + AxisZ * (HalfZ * sz);
        }

        public float ProjectRadius(Vector2 axis) =>
            HalfX * MathX.Abs(Vector2.Dot(AxisX, axis)) + HalfZ * MathX.Abs(Vector2.Dot(AxisZ, axis));

        public bool Contains(Vector2 p, float margin = 0f)
        {
            Vector2 d = p - Center;
            return MathX.Abs(Vector2.Dot(d, AxisX)) <= HalfX + margin && MathX.Abs(Vector2.Dot(d, AxisZ)) <= HalfZ + margin;
        }

        public Vector2 ClosestPoint(Vector2 p)
        {
            Vector2 d = p - Center;
            float x = MathX.Clamp(Vector2.Dot(d, AxisX), -HalfX, HalfX);
            float z = MathX.Clamp(Vector2.Dot(d, AxisZ), -HalfZ, HalfZ);
            return Center + AxisX * x + AxisZ * z;
        }
    }

    public struct Contact
    {
        public Vector2 Normal;  // from A toward B
        public float Depth;
        public Vector2 Point;
    }

    public static class Collision2D
    {
        /// <summary>Separating-axis test between two boxes. Normal points from a to b.</summary>
        public static bool ObbObb(in Obb a, in Obb b, out Contact c)
        {
            c = default;
            Vector2 d = b.Center - a.Center;
            float best = float.MaxValue;
            Vector2 bestAxis = Vector2.Zero;
            for (int i = 0; i < 4; i++)
            {
                Vector2 ax = i == 0 ? a.AxisX : (i == 1 ? a.AxisZ : (i == 2 ? b.AxisX : b.AxisZ));
                float dist = Vector2.Dot(d, ax);
                float overlap = a.ProjectRadius(ax) + b.ProjectRadius(ax) - MathX.Abs(dist);
                if (overlap <= 0f) return false;
                if (overlap < best)
                {
                    best = overlap;
                    bestAxis = dist < 0f ? -ax : ax;
                }
            }
            c.Normal = bestAxis;
            c.Depth = best;
            // Contact point: the corner of b deepest along -n if inside a, else a's corner deepest along n.
            Vector2 pb = Support(b, -bestAxis);
            Vector2 pa = Support(a, bestAxis);
            bool bIn = a.Contains(pb, 0.05f), aIn = b.Contains(pa, 0.05f);
            if (bIn && !aIn) c.Point = pb;
            else if (aIn && !bIn) c.Point = pa;
            else c.Point = (pa + pb) * 0.5f;
            return true;
        }

        public static bool ObbCircle(in Obb a, Vector2 center, float radius, out Contact c)
        {
            c = default;
            Vector2 q = a.ClosestPoint(center);
            Vector2 diff = center - q;
            float dist2 = diff.LengthSquared();
            if (dist2 > radius * radius) return false;
            if (dist2 > 1e-8f)
            {
                float dist = MathX.Sqrt(dist2);
                c.Normal = diff / dist;
                c.Depth = radius - dist;
                c.Point = q;
                return true;
            }
            // Centre inside the box: push out along the shallowest face.
            Vector2 d = center - a.Center;
            float lx = Vector2.Dot(d, a.AxisX), lz = Vector2.Dot(d, a.AxisZ);
            float ox = a.HalfX - MathX.Abs(lx), oz = a.HalfZ - MathX.Abs(lz);
            if (ox < oz) { c.Normal = a.AxisX * MathX.Sign(lx); c.Depth = ox + radius; }
            else { c.Normal = a.AxisZ * MathX.Sign(lz); c.Depth = oz + radius; }
            c.Point = center;
            return true;
        }

        public static bool CircleCircle(Vector2 a, float ra, Vector2 b, float rb, out Contact c)
        {
            c = default;
            Vector2 d = b - a;
            float r = ra + rb;
            float l2 = d.LengthSquared();
            if (l2 >= r * r) return false;
            float l = MathX.Sqrt(l2);
            c.Normal = l > 1e-5f ? d / l : new Vector2(1, 0);
            c.Depth = r - l;
            c.Point = a + c.Normal * ra;
            return true;
        }

        private static Vector2 Support(in Obb o, Vector2 dir)
        {
            float sx = Vector2.Dot(dir, o.AxisX) >= 0f ? 1f : -1f;
            float sz = Vector2.Dot(dir, o.AxisZ) >= 0f ? 1f : -1f;
            return o.Center + o.AxisX * (o.HalfX * sx) + o.AxisZ * (o.HalfZ * sz);
        }

        /// <summary>
        /// Resolves a contact between two bodies with an impulse (restitution and a little friction).
        /// Pass invMass/invInertia 0 for immovable things. Returns the normal impulse magnitude.
        /// </summary>
        public static float ResolveBodies(VehicleBody a, VehicleBody b, in Contact c, float restitution, float friction)
        {
            float invMa = a != null ? 1f / a.Mass : 0f, invMb = b != null ? 1f / b.Mass : 0f;
            float invIa = a != null ? 1f / a.Inertia : 0f, invIb = b != null ? 1f / b.Inertia : 0f;
            float totalInv = invMa + invMb;
            if (totalInv <= 0f) return 0f;

            // Positional correction, split by mass.
            Vector2 corr = c.Normal * (c.Depth / totalInv) * 0.9f;
            if (a != null) { var p = a.Position; a.Position = new Vector3(p.X - corr.X * invMa, p.Y, p.Z - corr.Y * invMa); }
            if (b != null) { var p = b.Position; b.Position = new Vector3(p.X + corr.X * invMb, p.Y, p.Z + corr.Y * invMb); }

            Vector2 va = a != null ? a.PointVelocity(c.Point) : Vector2.Zero;
            Vector2 vb = b != null ? b.PointVelocity(c.Point) : Vector2.Zero;
            Vector2 rel = vb - va;
            float vn = Vector2.Dot(rel, c.Normal);
            if (vn > 0f) return 0f; // already separating

            Vector2 ra = a != null ? c.Point - a.Pos2 : Vector2.Zero;
            Vector2 rb = b != null ? c.Point - b.Pos2 : Vector2.Zero;
            float rna = MathX.Cross(ra, c.Normal), rnb = MathX.Cross(rb, c.Normal);
            float denom = totalInv + rna * rna * invIa + rnb * rnb * invIb;
            float j = -(1f + restitution) * vn / denom;
            Vector2 impulse = c.Normal * j;
            a?.ApplyImpulse(-impulse, c.Point);
            b?.ApplyImpulse(impulse, c.Point);

            // Friction along the contact tangent.
            Vector2 t = new Vector2(-c.Normal.Y, c.Normal.X);
            float vt = Vector2.Dot(rel, t);
            float rta = MathX.Cross(ra, t), rtb = MathX.Cross(rb, t);
            float denomT = totalInv + rta * rta * invIa + rtb * rtb * invIb;
            float jt = MathX.Clamp(-vt / denomT, -friction * j, friction * j);
            Vector2 ft = t * jt;
            a?.ApplyImpulse(-ft, c.Point);
            b?.ApplyImpulse(ft, c.Point);
            return j;
        }
    }
}
