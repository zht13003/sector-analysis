using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ConsoleApp1
{
	internal static class DiffusionTransport
	{
		private const float Epsilon = 1e-5f;
		private static Dictionary<Part, KDTree> s_treeCache = new Dictionary<Part, KDTree>();

		public static void PrebuildTrees(IEnumerable<Part> parts)
		{
			foreach (var p in parts)
			{
				if (!s_treeCache.ContainsKey(p))
				{
					s_treeCache[p] = new KDTree(p);
				}
			}
		}

		public static List<(Part part, float pathLength)> ComputePaths(Ray initialRay, IEnumerable<Part> parts, int maxSteps = 128, OctreeParts octree = null)
		{
			var results = new List<(Part part, float pathLength)>();

			Vector3 currentOrigin = initialRay.Origin.ToVector();
			Vector3 initialThrough = initialRay.Direction.ToVector();
			Vector3 currentDir = NormalizeSafe(initialThrough - currentOrigin);

			if (currentDir.LengthSquared() < Epsilon * Epsilon)
			{
				return results;
			}

			Part partToExclude = null; // 仅用于忽略极近距离的自交
			float excludeMinT = 1e-3f; // 允许在足够远处再次命中同一部件
			for (int step = 0; step < maxSteps; step++)
			{
				// 找到最近交点（入射）
				var candidateParts = (octree == null) ? parts : (IEnumerable<Part>)octree.QueryRay(currentOrigin, currentDir);
				var hit = FindNearestIntersectionAcrossParts(parts, currentOrigin, currentDir, partToExclude, excludeMinT);
				if (!hit.found)
				{
					break;
				}
				Vector3 hitPoint = hit.point;
				Vector3 faceNormal = ComputeFaceNormal(hit.triangle);
				float ndotd = Vector3.Dot(faceNormal, currentDir);

				// 仅对入射点进行扩散：外法线与入射方向点积<0为入射
				if (ndotd >= 0)
				{
					// 非入射（例如从内部射向外部的出射），略过并沿原方向继续前进。
					currentOrigin = hitPoint + currentDir * Epsilon;
					// 仍然避免与刚退出的部件发生数值回击
					partToExclude = hit.part;
					continue;
				}

				// 构建沿内法线的新射线（内法线 = -外法线）
				Vector3 innerNormal = -faceNormal;
				Vector3 newOrigin = hitPoint + innerNormal * (Epsilon * 10);
				Vector3 newDir = innerNormal; // 单位向量

				// 在同一部件内部寻找出射点
				var exitHit = FindNearestIntersectionInPart(hit.part, newOrigin, newDir);
				if (!exitHit.found)
				{
					// 理论上闭合网格应能找到出射点；若未找到，则终止以避免死循环
					break;
				}

				float pathLen = Vector3.Distance(hitPoint, exitHit.point);
				results.Add((hit.part, pathLen));
				// 用新射线替代原射线，继续传播
				currentOrigin = exitHit.point + newDir * (Epsilon * 10);
				currentDir = newDir;
				partToExclude = hit.part; // 下一次寻找交点时跳过刚退出的部件

				// 终止条件：新射线只穿过一个部件（即自身）——
				// 这里用AABB粗测统计穿过的部件数，若<=1则停止
				int crossing = octree.QueryRay(currentOrigin, currentDir).Count();
				//int crossing = CountAabbCrossing(parts, currentOrigin, currentDir);
				if (crossing <= 1)
				{
					break;
				}
			}

			return results;
		}

		private static (bool found, Part part, Triangle triangle, Vector3 point, float t, float u, float v) FindNearestIntersectionAcrossParts(IEnumerable<Part> parts, Vector3 origin, Vector3 dir, Part exclude, float excludeMinT)
		{
			bool found = false;
			float bestT = float.MaxValue;
			Part bestPart = null;
			Triangle bestTri = default;
			float bestU = 0, bestV = 0;
			Vector3 bestP = default;

			foreach (var part in parts)
			{
				var (minP, maxP) = part.ComputeAABB();
				Ray rayForAabb = new Ray(new Point(origin.X, origin.Y, origin.Z), new Point(origin.X + dir.X, origin.Y + dir.Y, origin.Z + dir.Z));
				if (!Part.RayIntersectsAABB(rayForAabb, minP, maxP))
					continue;

				var (hit, tri, p, t, u, v) = FindNearestIntersectionInPartDetailed(part, origin, dir);
				// 若为刚退出的部件，仅在极近距离内忽略，允许远处再次进入
				if (hit && exclude != null && object.ReferenceEquals(part, exclude) && t < excludeMinT)
				{
					Console.WriteLine("?");
					continue;
				}
				if (hit && t > Epsilon && t < bestT)
				{
					found = true;
					bestT = t;
					bestPart = part;
					bestTri = tri;
					bestU = u; bestV = v; bestP = p;
				}
			}

			return (found, bestPart, bestTri, bestP, bestT, bestU, bestV);
		}

		private static (bool found, Triangle triangle, Vector3 point, float t, float u, float v) FindNearestIntersectionInPart(Part part, Vector3 origin, Vector3 dir)
		{
			var detailed = FindNearestIntersectionInPartDetailed(part, origin, dir);
			return (detailed.hit, detailed.tri, detailed.p, detailed.t, detailed.u, detailed.v);
		}

		private static (bool hit, Triangle tri, Vector3 p, float t, float u, float v) FindNearestIntersectionInPartDetailed(Part part, Vector3 origin, Vector3 dir)
		{
			KDTree tree = GetOrCreateTree(part);
			List<Triangle> candidates = tree.FindPotentialIntersections(origin, dir);

			bool hitAny = false;
			float bestT = float.MaxValue;
			Triangle bestTri = default;
			float bestU = 0, bestV = 0;
			Vector3 bestP = default;

			foreach (var tri in candidates)
			{
				var (intersects, t, u, v) = RayTriangleIntersection.RayTriangleIntersect(tri.ToVector(), origin, dir);
				if (!intersects || t <= Epsilon)
					continue;
				if (t < bestT)
				{
					hitAny = true;
					bestT = t; bestTri = tri; bestU = u; bestV = v;
					Vector3[] vtx = tri.ToVector();
					bestP = (1 - bestU - bestV) * vtx[0] + bestU * vtx[1] + bestV * vtx[2];
				}
			}

			return (hitAny, bestTri, bestP, bestT, bestU, bestV);
		}

		private static KDTree GetOrCreateTree(Part part)
		{
			if (!s_treeCache.TryGetValue(part, out var tree))
			{
				tree = new KDTree(part);
				s_treeCache[part] = tree;
			}
			return tree;
		}

		private static Vector3 ComputeFaceNormal(Triangle tri)
		{
			Vector3[] v = tri.ToVector();
			Vector3 e1 = v[1] - v[0];
			Vector3 e2 = v[2] - v[0];
			Vector3 n = Vector3.Cross(e1, e2);
			return NormalizeSafe(n);
		}

		private static Vector3 NormalizeSafe(Vector3 v)
		{
			float len = v.Length();
			if (len < Epsilon) return new Vector3(0, 0, 0);
			return v / len;
		}

		private static int CountAabbCrossing(IEnumerable<Part> parts, Vector3 origin, Vector3 dir)
		{
			int count = 0;
			var ray = new Ray(new Point(origin.X, origin.Y, origin.Z), new Point(origin.X + dir.X, origin.Y + dir.Y, origin.Z + dir.Z));
			foreach (var part in parts)
			{
				var (minP, maxP) = part.ComputeAABB();
				if (Part.RayIntersectsAABB(ray, minP, maxP)) count++;
			}
			return count;
		}
	}
}


