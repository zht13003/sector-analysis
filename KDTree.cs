using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Numerics;

namespace ConsoleApp1
{
    struct AABB
    {
        public Vector3 Min;
        public Vector3 Max;

        public AABB(Triangle triangle)
        {
            Vector3[] vertices = triangle.ToVector();
            Min = Max = vertices[0];
            for (int i = 1; i < 3; i++)
            {
                Min = Vector3.Min(Min, vertices[i]);
                Max = Vector3.Max(Max, vertices[i]);
            }
        }

        public bool IntersectsRay(Vector3 origin, Vector3 direction)
        {
            // 简单射线-AABB相交测试（Slab法）
            float tMin = 0.0f;
            float tMax = float.MaxValue;

            // X轴
            if (Math.Abs(direction.X) < 1e-6)
            {
                if (origin.X < Min.X || origin.X > Max.X)
                    return false;
            }
            else
            {
                float t1 = (Min.X - origin.X) / direction.X;
                float t2 = (Max.X - origin.X) / direction.X;
                tMin = Math.Max(tMin, Math.Min(t1, t2));
                tMax = Math.Min(tMax, Math.Max(t1, t2));
            }

            // Y轴
            if (Math.Abs(direction.Y) < 1e-6)
            {
                if (origin.Y < Min.Y || origin.Y > Max.Y)
                    return false;
            }
            else
            {
                float t1 = (Min.Y - origin.Y) / direction.Y;
                float t2 = (Max.Y - origin.Y) / direction.Y;
                tMin = Math.Max(tMin, Math.Min(t1, t2));
                tMax = Math.Min(tMax, Math.Max(t1, t2));
            }

            // Z轴
            if (Math.Abs(direction.Z) < 1e-6)
            {
                if (origin.Z < Min.Z || origin.Z > Max.Z)
                    return false;
            }
            else
            {
                float t1 = (Min.Z - origin.Z) / direction.Z;
                float t2 = (Max.Z - origin.Z) / direction.Z;
                tMin = Math.Max(tMin, Math.Min(t1, t2));
                tMax = Math.Min(tMax, Math.Max(t1, t2));
            }

            return tMin <= tMax && tMax >= 0;
        }
    }

    // KD树节点
    class KDNode
    {
        public AABB Bounds;           // 节点的包围盒
        public List<Triangle> Triangles; // 叶子节点中的三角形
        public KDNode Left;           // 左子节点
        public KDNode Right;          // 右子节点
        public int SplitAxis;         // 分割轴（0=x, 1=y, 2=z）
        public float SplitValue;      // 分割值

        public bool IsLeaf => Left == null && Right == null;
    }

    // KD树类
    class KDTree
    {
        private KDNode root;
        private const int MaxTrianglesPerLeaf = 2;
        private const int MaxDepth = 20; // 添加最大深度限制

        public KDTree(Part part)
        {
            root = Build(part.mesh, 0);
        }

        private KDNode Build(List<Triangle> triangles, int depth)
        {
            // 终止条件：三角形数量少或达到最大深度
            if (triangles.Count <= MaxTrianglesPerLeaf || depth >= MaxDepth)
            {
                return new KDNode
                {
                    Triangles = triangles,
                    Bounds = ComputeBounds(triangles)
                };
            }

            int axis = depth % 3; // 轮换x, y, z轴
            float splitValue = FindMedianSplit(triangles, axis);

            var leftTriangles = new List<Triangle>();
            var rightTriangles = new List<Triangle>();

            // 改进分割：基于三角形中心点分配，避免过多重复
            foreach (var triangle in triangles)
            {
                Vector3 centroid = GetCentroid(triangle);
                float centroidValue = GetAxisValue(centroid, axis);

                if (centroidValue <= splitValue)
                    leftTriangles.Add(triangle);
                else
                    rightTriangles.Add(triangle);
            }

            // 检查分割是否有效，若无效则停止递归
            if (leftTriangles.Count == triangles.Count || rightTriangles.Count == triangles.Count)
            {
                return new KDNode
                {
                    Triangles = triangles,
                    Bounds = ComputeBounds(triangles)
                };
            }

            // 递归构建子节点
            KDNode leftNode = leftTriangles.Count > 0 ? Build(leftTriangles, depth + 1) : null;
            KDNode rightNode = rightTriangles.Count > 0 ? Build(rightTriangles, depth + 1) : null;

            return new KDNode
            {
                SplitAxis = axis,
                SplitValue = splitValue,
                Left = leftNode,
                Right = rightNode,
                Bounds = ComputeBounds(triangles)
            };
        }

        private Vector3 GetCentroid(Triangle triangle)
        {
            Vector3[] vertices = triangle.ToVector();
            return (vertices[0] + vertices[1] + vertices[2]) / 3.0f;
        }

        private float FindMedianSplit(List<Triangle> triangles, int axis)
        {
            var values = new List<float>();
            foreach (var triangle in triangles)
            {
                Vector3 centroid = GetCentroid(triangle);
                values.Add(GetAxisValue(centroid, axis));
            }
            values.Sort();
            return values[values.Count / 2];
        }

        private float GetAxisValue(Vector3 v, int axis)
        {
            switch (axis)
            {
                case 0: return v.X;
                case 1: return v.Y;
                case 2: return v.Z;
                default: throw new ArgumentException("Invalid axis");
            }
        }

        private AABB ComputeBounds(List<Triangle> triangles)
        {
            if (triangles.Count == 0) return new AABB();
            AABB bounds = new AABB(triangles[0]);
            for (int i = 1; i < triangles.Count; i++)
            {
                AABB triBounds = new AABB(triangles[i]);
                bounds.Min = Vector3.Min(bounds.Min, triBounds.Min);
                bounds.Max = Vector3.Max(bounds.Max, triBounds.Max);
            }
            return bounds;
        }

        public List<Triangle> FindPotentialIntersections(Vector3 rayOrigin, Vector3 rayDirection)
        {
            var result = new List<Triangle>();
            Traverse(root, rayOrigin, rayDirection, result);
            return result;
        }

        private void Traverse(KDNode node, Vector3 rayOrigin, Vector3 rayDirection, List<Triangle> result)
        {
            if (node == null) return;

            if (!node.Bounds.IntersectsRay(rayOrigin, rayDirection))
                return;

            if (node.IsLeaf)
            {
                result.AddRange(node.Triangles);
                return;
            }

            Traverse(node.Left, rayOrigin, rayDirection, result);
            Traverse(node.Right, rayOrigin, rayDirection, result);
        }
    }
}
