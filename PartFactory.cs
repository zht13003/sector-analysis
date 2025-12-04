using System;
using System.Collections.Generic;
using System.Numerics;

namespace ConsoleApp1
{
    internal static class PartFactory
    {
        public static List<Part> GenerateUniformParts(
            int count,
            string shape,
            int gridResolution,
            (double min, double max) sizeRange,
            (Point min, Point max) bounds,
            int? seed = null)
        {
            if (count <= 0) return new List<Part>();
            if (gridResolution < 1) gridResolution = 1;

            Random random = seed.HasValue ? new Random(seed.Value) : new Random();

            // 将空间均匀划分为近似立方网格，按顺序放置
            int cellsPerAxis = (int)Math.Ceiling(Math.Pow(count, 1.0 / 3.0));
            double cellSizeX = (bounds.max.x - bounds.min.x) / cellsPerAxis;
            double cellSizeY = (bounds.max.y - bounds.min.y) / cellsPerAxis;
            double cellSizeZ = (bounds.max.z - bounds.min.z) / cellsPerAxis;

            List<Part> parts = new List<Part>(count);
            string shapeLower = (shape ?? "cube").ToLower();
            bool choosePerItemRandomly = shapeLower == "random" || shapeLower == "mixed";
            int placed = 0;
            for (int ix = 0; ix < cellsPerAxis && placed < count; ix++)
            {
                for (int iy = 0; iy < cellsPerAxis && placed < count; iy++)
                {
                    for (int iz = 0; iz < cellsPerAxis && placed < count; iz++)
                    {
                        // 单元中心
                        double cx = bounds.min.x + (ix + 0.5) * cellSizeX;
                        double cy = bounds.min.y + (iy + 0.5) * cellSizeY;
                        double cz = bounds.min.z + (iz + 0.5) * cellSizeZ;

                        double size = sizeRange.min + random.NextDouble() * (sizeRange.max - sizeRange.min);

                        bool makeCube = choosePerItemRandomly
                            ? random.NextDouble() < 0.5
                            : shapeLower == "cube";

                        Part part = makeCube
                            ? CreateCube(new Point(cx, cy, cz), size, gridResolution)
                            : CreateSphere(new Point(cx, cy, cz), size * 0.5, gridResolution);

                        parts.Add(part);
                        placed++;
                    }
                }
            }

            return parts;
        }

        public static Part CreateCube(Point center, double size, int resolution)
        {
            Part part = new Part();
            double half = size * 0.5;

            // 在每个面上创建 resolution x resolution 的网格，并用两个三角形拼合
            // 定义六个面的法向和局部轴
            Vector3[] normals = new Vector3[]
            {
                new Vector3( 1, 0, 0),
                new Vector3(-1, 0, 0),
                new Vector3( 0, 1, 0),
                new Vector3( 0,-1, 0),
                new Vector3( 0, 0, 1),
                new Vector3( 0, 0,-1)
            };

            for (int f = 0; f < 6; f++)
            {
                Vector3 n = Vector3.Normalize(normals[f]);

                // 为每个面选择切向和副切向，保证正交
                Vector3 tangent = Math.Abs(n.X) > 0.5f ? new Vector3(0, 1, 0) : new Vector3(1, 0, 0);
                tangent = Vector3.Normalize(Vector3.Cross(n, tangent));
                Vector3 bitangent = Vector3.Normalize(Vector3.Cross(n, tangent));

                for (int i = 0; i < resolution; i++)
                {
                    for (int j = 0; j < resolution; j++)
                    {
                        // 单元在面内的 [0,1] 范围
                        double u0 = (double)i / resolution;
                        double v0 = (double)j / resolution;
                        double u1 = (double)(i + 1) / resolution;
                        double v1 = (double)(j + 1) / resolution;

                        // 将 (u,v) 映射到 [-half, half] 平面，并推到对应面的固定深度
                        Vector3 p00 = FacePoint(center, half, n, tangent, bitangent, u0, v0);
                        Vector3 p10 = FacePoint(center, half, n, tangent, bitangent, u1, v0);
                        Vector3 p01 = FacePoint(center, half, n, tangent, bitangent, u0, v1);
                        Vector3 p11 = FacePoint(center, half, n, tangent, bitangent, u1, v1);

                        // 两个三角形：p00-p10-p11 与 p00-p11-p01（保持一致绕序）
                        AddTri(part, p00, p10, p11);
                        AddTri(part, p00, p11, p01);
                    }
                }
            }

            return part;
        }

        private static Vector3 FacePoint(Point center, double half, Vector3 n, Vector3 t, Vector3 b, double u, double v)
        {
            // 将 u,v 映射到 [-half, half]
            float du = (float)((u * 2.0 - 1.0) * half);
            float dv = (float)((v * 2.0 - 1.0) * half);
            Vector3 c = new Vector3((float)center.x, (float)center.y, (float)center.z);
            Vector3 p = c + t * du + b * dv + n * (float)half;
            return p;
        }

        public static Part CreateSphere(Point center, double radius, int resolution)
        {
            Part part = new Part();

            // 使用经纬线参数化，theta: [0,pi], phi: [0,2pi]
            int lat = Math.Max(2, resolution * 2); // 纵向
            int lon = Math.Max(3, resolution * 3); // 横向

            for (int i = 0; i < lat; i++)
            {
                double theta0 = Math.PI * i / lat;
                double theta1 = Math.PI * (i + 1) / lat;

                for (int j = 0; j < lon; j++)
                {
                    double phi0 = 2.0 * Math.PI * j / lon;
                    double phi1 = 2.0 * Math.PI * (j + 1) / lon;

                    Vector3 p00 = Sph(center, radius, theta0, phi0);
                    Vector3 p10 = Sph(center, radius, theta1, phi0);
                    Vector3 p01 = Sph(center, radius, theta0, phi1);
                    Vector3 p11 = Sph(center, radius, theta1, phi1);

                    // 避免极点退化的三角形，分两三角
                    AddTri(part, p00, p10, p11);
                    AddTri(part, p00, p11, p01);
                }
            }

            return part;
        }

        private static Vector3 Sph(Point c, double r, double theta, double phi)
        {
            double st = Math.Sin(theta);
            double ct = Math.Cos(theta);
            double sp = Math.Sin(phi);
            double cp = Math.Cos(phi);
            float x = (float)(c.x + r * st * cp);
            float y = (float)(c.y + r * st * sp);
            float z = (float)(c.z + r * ct);
            return new Vector3(x, y, z);
        }

        private static void AddTri(Part part, Vector3 a, Vector3 b, Vector3 c)
        {
            Triangle t;
            t.x = new Point(a.X, a.Y, a.Z);
            t.y = new Point(b.X, b.Y, b.Z);
            t.z = new Point(c.X, c.Y, c.Z);
            part.add(t);
        }
    }
}


