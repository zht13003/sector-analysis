using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Numerics;

namespace ConsoleApp1
{

    struct Point
    {
        public double x;
        public double y;
        public double z;
        private const double EPSILON = 1e-6;

        public override bool Equals(object obj)
        {
            if (obj is Point other)
            {
                return Math.Abs(x - other.x) < EPSILON &&
                       Math.Abs(y - other.y) < EPSILON &&
                       Math.Abs(z - other.z) < EPSILON;
            }
            return false;
        }
        public override int GetHashCode()
        {
            // Simple hash for approximate equality (not perfect, but sufficient for small meshes)
            int hashX = (int)(x * 1000000) % 1000000;
            int hashY = (int)(y * 1000000) % 1000000;
            int hashZ = (int)(z * 1000000) % 1000000;
            return hashX ^ hashY ^ hashZ;
        }

        public static bool operator ==(Point a, Point b) => a.Equals(b);
        public static bool operator !=(Point a, Point b) => !a.Equals(b);
        public Point(double x, double y, double z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
        public Vector3 ToVector()
        {
            Vector3 v;
            v.X = (float)x;
            v.Y = (float)y;
            v.Z = (float)z;
            return v;
        }
        public void Print()
        {
            Console.Write(x);
            Console.Write(" ");
            Console.Write(y);
            Console.Write(" ");
            Console.Write(z);
            Console.Write("\n");
        }
    }
    struct Triangle
    {
        public Point x;
        public Point y;
        public Point z;
        public Triangle(Point x, Point y, Point z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
        public Vector3[] ToVector()
        {
            Vector3[] result = new Vector3[3];
            result[0] = x.ToVector();
            result[1] = y.ToVector();
            result[2] = z.ToVector();
            return result;
        }
    }
    class Part
    {
        public List<Triangle> mesh;
        public Part()
        {
            mesh = new List<Triangle>();
        }
        public void add(Triangle t)
        {
            mesh.Add(t);
        }
        public (Point minPoint, Point maxPoint) ComputeAABB()
        {
            if (mesh == null || mesh.Count == 0)
            {
                // 如果没有三角形，返回默认值（原点）
                return (new Point(0, 0, 0), new Point(0, 0, 0));
            }

            // 初始化最小和最大点
            Point minPoint = new Point(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
            Point maxPoint = new Point(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);

            // 遍历所有三角形的顶点
            foreach (Triangle triangle in mesh)
            {
                // 检查每个三角形的三个顶点
                UpdateBounds(ref minPoint, ref maxPoint, triangle.x);
                UpdateBounds(ref minPoint, ref maxPoint, triangle.y);
                UpdateBounds(ref minPoint, ref maxPoint, triangle.z);
            }

            return (minPoint, maxPoint);
        }

        // 辅助方法：更新最小和最大边界
        private void UpdateBounds(ref Point minPoint, ref Point maxPoint, Point vertex)
        {
            minPoint.x = Math.Min(minPoint.x, vertex.x);
            minPoint.y = Math.Min(minPoint.y, vertex.y);
            minPoint.z = Math.Min(minPoint.z, vertex.z);

            maxPoint.x = Math.Max(maxPoint.x, vertex.x);
            maxPoint.y = Math.Max(maxPoint.y, vertex.y);
            maxPoint.z = Math.Max(maxPoint.z, vertex.z);
        }
        public static bool RayIntersectsAABB(Ray ray, Point minPoint, Point maxPoint)
        {
            double tMin = (minPoint.x - ray.Origin.x) / ray.Direction.x;
            double tMax = (maxPoint.x - ray.Origin.x) / ray.Direction.x;
            if (tMin > tMax) Swap(ref tMin, ref tMax);

            double tyMin = (minPoint.y - ray.Origin.y) / ray.Direction.y;
            double tyMax = (maxPoint.y - ray.Origin.y) / ray.Direction.y;
            if (tyMin > tyMax) Swap(ref tyMin, ref tyMax);

            if ((tMin > tyMax) || (tyMin > tMax))
                return false;

            if (tyMin > tMin)
                tMin = tyMin;

            if (tyMax < tMax)
                tMax = tyMax;

            double tzMin = (minPoint.z - ray.Origin.z) / ray.Direction.z;
            double tzMax = (maxPoint.z - ray.Origin.z) / ray.Direction.z;
            if (tzMin > tzMax) Swap(ref tzMin, ref tzMax);

            if ((tMin > tzMax) || (tzMin > tMax))
                return false;

            if (tzMin > tMin)
                tMin = tzMin;

            if (tzMax < tMax)
                tMax = tzMax;

            return tMax > 0;
        }

        private static void Swap(ref double a, ref double b)
        {
            double temp = a;
            a = b;
            b = temp;
        }
        public void LoadFromSTL(string filePath)
        {
            using (StreamReader sr = new StreamReader(filePath))
            {
                string line;
                bool inFacet = false;
                List<Point> vertices = new List<Point>(3);
                while ((line = sr.ReadLine()) != null)
                {
                    line = line.Trim().ToLowerInvariant();
                    if (line.StartsWith("facet normal"))
                    {
                        // Start of a new facet
                        inFacet = true;
                        vertices.Clear();
                    }
                    else if (line.StartsWith("vertex") && inFacet && vertices.Count < 3)
                    {
                        // Parse vertex line
                        string[] parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 4 && parts[0] == "vertex")
                        {
                            double x = double.Parse(parts[1]);
                            double y = double.Parse(parts[2]);
                            double z = double.Parse(parts[3]);
                            vertices.Add(new Point { x = x, y = y, z = z });
                        }
                    }
                    else if (line == "endfacet" && inFacet)
                    {
                        // End of facet, add triangle if we have 3 vertices
                        if (vertices.Count == 3)
                        {
                            Triangle t = new Triangle
                            {
                                x = vertices[0],
                                y = vertices[1],
                                z = vertices[2]
                            };
                            add(t);
                        }
                        inFacet = false;
                    }
                    // Ignore other lines like "solid", "outer loop", "endloop", "endsolid"
                }
            }
        }
        private class UnionFind
        {
            private int[] parent;
            private int[] rank;

            public UnionFind(int size)
            {
                parent = new int[size];
                rank = new int[size];
                for (int i = 0; i < size; i++)
                {
                    parent[i] = i;
                    rank[i] = 0;
                }
            }

            public int Find(int p)
            {
                if (parent[p] != p)
                    parent[p] = Find(parent[p]);
                return parent[p];
            }

            public void Union(int p, int q)
            {
                int rootP = Find(p);
                int rootQ = Find(q);
                if (rootP == rootQ) return;

                if (rank[rootP] < rank[rootQ])
                    parent[rootP] = rootQ;
                else if (rank[rootP] > rank[rootQ])
                    parent[rootQ] = rootP;
                else
                {
                    parent[rootQ] = rootP;
                    rank[rootP]++;
                }
            }
        }
        public int GetNumberOfComponents()
        {
            if (mesh.Count == 0) return 0;

            // Step 1: Collect all unique vertices and assign indices
            var uniquePoints = new HashSet<Point>();
            foreach (var tri in mesh)
            {
                uniquePoints.Add(tri.x);
                uniquePoints.Add(tri.y);
                uniquePoints.Add(tri.z);
            }

            var pointToIndex = new Dictionary<Point, int>();
            int index = 0;
            foreach (var point in uniquePoints)
            {
                pointToIndex[point] = index++;
            }

            int numVertices = uniquePoints.Count;

            // Step 2: Initialize Union-Find
            var uf = new UnionFind(numVertices);

            // Step 3: Union vertices that share an edge in each triangle
            foreach (var tri in mesh)
            {
                int i1 = pointToIndex[tri.x];
                int i2 = pointToIndex[tri.y];
                int i3 = pointToIndex[tri.z];

                uf.Union(i1, i2);
                uf.Union(i1, i3);
                uf.Union(i2, i3);
            }

            // Step 4: Count distinct roots (connected components)
            var roots = new HashSet<int>();
            for (int i = 0; i < numVertices; i++)
            {
                roots.Add(uf.Find(i));
            }

            return roots.Count;
        }
    }
    class Ray
    {
        public Point Origin;
        public Point Direction;

        public Ray(Point origin, Point direction)
        {
            Origin = origin;
            Direction = direction;
        }
    }
    internal class GDML
    {
        XmlDocument doc;
        XmlElement root;
        Dictionary<string, Point> points;
        public Dictionary<string, Part> parts;
        public GDML(string name){
            doc = new();
            doc.Load(name);
            root = doc.DocumentElement;
            if (root == null)
            {
                return;
            }
            var define = root.SelectSingleNode("define");
            points = new Dictionary<string, Point>();
            foreach(XmlNode i in define.ChildNodes)
            {
                var x = Convert.ToDouble(i.Attributes["x"].Value);
                var y = Convert.ToDouble(i.Attributes["y"].Value);
                var z = Convert.ToDouble(i.Attributes["z"].Value);
                Point p;
                p.x = x;
                p.y = y;
                p.z = z;
                points[i.Attributes["name"].Value] = p;
            }
            parts = new Dictionary<string, Part>();
            var solids = root.SelectSingleNode("solids");
            foreach(XmlNode i in solids.SelectNodes("tessellated"))
            {
                string n = i.Attributes["name"].Value;
                Part p = new();
                foreach(XmlNode j in i.ChildNodes)
                {
                    var m1 = j.Attributes["vertex1"].Value;
                    var m2 = j.Attributes["vertex2"].Value;
                    var m3 = j.Attributes["vertex3"].Value;
                    Triangle t;
                    t.x = points[m1];
                    t.y = points[m2];
                    t.z = points[m3];
                    p.add(t);
                }
                parts[n] = p;
            }
        }
    }
}
