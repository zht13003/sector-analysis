using System;
using System.Collections.Generic;
using System.Numerics;

namespace ConsoleApp1
{
	internal class OctreeParts
	{
		private class Node
		{
			public AABB Bounds;
			public List<Part> Parts;
			public Node[] Children; // 8
			public bool IsLeaf => Children == null;
		}

		private readonly Node _root;
		private readonly int _maxPartsPerLeaf;
		private readonly int _maxDepth;

		public OctreeParts(IEnumerable<Part> parts, int maxPartsPerLeaf = 8, int maxDepth = 12)
		{
			_maxPartsPerLeaf = Math.Max(1, maxPartsPerLeaf);
			_maxDepth = Math.Max(1, maxDepth);

			// 计算整体AABB
			var partList = new List<Part>(parts);
			AABB world = ComputeWorldBounds(partList);
			_root = BuildNode(world, partList, 0);
		}

		public List<Part> QueryRay(Vector3 origin, Vector3 direction)
		{
			var unique = new HashSet<Part>();
			var stack = new Stack<Node>();
			stack.Push(_root);
			while (stack.Count > 0)
			{
				var n = stack.Pop();
				if (!n.Bounds.IntersectsRay(origin, direction)) continue;
				if (n.IsLeaf)
				{
					if (n.Parts != null)
					{
						for (int i = 0; i < n.Parts.Count; i++) unique.Add(n.Parts[i]);
					}
				}
				else
				{
					for (int i = 0; i < 8; i++)
					{
						if (n.Children[i] != null) stack.Push(n.Children[i]);
					}
				}
			}
			return new List<Part>(unique);
		}

		private Node BuildNode(AABB bounds, List<Part> parts, int depth)
		{
			if (parts.Count <= _maxPartsPerLeaf || depth >= _maxDepth)
			{
				return new Node { Bounds = bounds, Parts = parts, Children = null };
			}

			// 生成8个子盒
			AABB[] childBounds = Subdivide(bounds);
			var childParts = new List<Part>[8];
			for (int i = 0; i < 8; i++) childParts[i] = new List<Part>();

			foreach (var p in parts)
			{
				var pb = ComputePartBounds(p);
				for (int i = 0; i < 8; i++)
				{
					if (AabbOverlap(childBounds[i], pb)) childParts[i].Add(p);
				}
			}

			// 如果所有部件都落入相同或多个子盒且没有有效分裂，则作为叶子
			int nonEmptyChildren = 0;
			for (int i = 0; i < 8; i++) if (childParts[i].Count > 0) nonEmptyChildren++;
			if (nonEmptyChildren == 0 || nonEmptyChildren == 1)
			{
				return new Node { Bounds = bounds, Parts = parts, Children = null };
			}

			var node = new Node { Bounds = bounds, Parts = null, Children = new Node[8] };
			for (int i = 0; i < 8; i++)
			{
				if (childParts[i].Count == 0) continue;
				node.Children[i] = BuildNode(childBounds[i], childParts[i], depth + 1);
			}
			return node;
		}

		private static AABB[] Subdivide(AABB b)
		{
			Vector3 c = (b.Min + b.Max) * 0.5f;
			AABB[] boxes = new AABB[8];
			// 8个象限：x:[min,c.x]/[c.x,max]，y同，z同
			int idx = 0;
			for (int xi = 0; xi < 2; xi++)
			for (int yi = 0; yi < 2; yi++)
			for (int zi = 0; zi < 2; zi++)
			{
				Vector3 mn = new Vector3(
					xi == 0 ? b.Min.X : c.X,
					yi == 0 ? b.Min.Y : c.Y,
					zi == 0 ? b.Min.Z : c.Z);
				Vector3 mx = new Vector3(
					xi == 0 ? c.X : b.Max.X,
					yi == 0 ? c.Y : b.Max.Y,
					zi == 0 ? c.Z : b.Max.Z);
				boxes[idx] = new AABB { Min = mn, Max = mx };
				idx++;
			}
			return boxes;
		}

		private static bool AabbOverlap(AABB a, AABB b)
		{
			if (a.Max.X < b.Min.X || a.Min.X > b.Max.X) return false;
			if (a.Max.Y < b.Min.Y || a.Min.Y > b.Max.Y) return false;
			if (a.Max.Z < b.Min.Z || a.Min.Z > b.Max.Z) return false;
			return true;
		}

		private static AABB ComputeWorldBounds(List<Part> parts)
		{
			bool init = false;
			Vector3 mn = default, mx = default;
			foreach (var p in parts)
			{
				var pb = ComputePartBounds(p);
				if (!init)
				{
					mn = pb.Min;
					mx = pb.Max;
					init = true;
				}
				else
				{
					mn = Vector3.Min(mn, pb.Min);
					mx = Vector3.Max(mx, pb.Max);
				}
			}
			return new AABB { Min = mn, Max = mx };
		}

		private static AABB ComputePartBounds(Part part)
		{
			var (minP, maxP) = part.ComputeAABB();
			return new AABB
			{
				Min = new Vector3((float)minP.x, (float)minP.y, (float)minP.z),
				Max = new Vector3((float)maxP.x, (float)maxP.y, (float)maxP.z)
			};
		}
	}
}


