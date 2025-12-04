// See https://aka.ms/new-console-template for more information


using ConsoleApp1;
using System.Numerics;
using System.Diagnostics;
using System.IO;


var parts = PartFactory.GenerateUniformParts(
    count: 85,
    shape: "random",
    gridResolution: 15,
    sizeRange: (1.0, 5.0),
    bounds: (new Point(-50, -50, -50), new Point(50, 50, 50)),
    seed: 42
);
int sum = 0;
foreach (var part in parts)
{
    sum += part.mesh.Count;
}
Console.WriteLine(sum);
//GDML g = new("D:\\Debug\\SATELLITE3.gdml");
//var parts = g.parts.Values.ToList();

//parts.Clear();
//var pa = new Part();
//pa.LoadFromSTL("D:/Untitled.stl");
//Console.WriteLine(pa.GetNumberOfComponents());
////return;
//parts.Add(pa);

//var newpart = new Part();
//foreach (var part in parts)
//{
//    newpart.mesh.AddRange(part.mesh);
//}
//parts.Clear();
//parts.Add(newpart);

var sw = Stopwatch.StartNew();
OctreeParts partsOctree = new OctreeParts(parts);
Dictionary<Part, KDTree> trees = new();
foreach(var part in parts)
{
    trees[part] = new KDTree(part);
}
sw.Stop();
Console.WriteLine(sw.ElapsedMilliseconds);
sw.Restart();
for(int numRays = 20000; numRays < 20001; numRays += 1000)
{
    Point origin = new Point(0, 0, 0);
    var dirs = GenerateUniformDirections(numRays);
    var straightResults = ComputeResultsStraight(parts, partsOctree, origin, dirs);
    double[] x = { 1.00E-02, 1.00E-01, 2.00E-01, 3.00E-01, 4.00E-01, 5.00E-01, 6.00E-01, 7.00E-01, 8.00E-01, 9.00E-01, 1.00E+00, 1.10E+00, 1.20E+00, 1.30E+00, 1.40E+00, 1.50E+00, 1.60E+00, 1.70E+00, 1.80E+00, 1.90E+00, 2.00E+00, 2.25E+00, 2.50E+00, 2.75E+00, 3.00E+00, 3.25E+00, 3.50E+00, 3.75E+00, 4.00E+00, 4.25E+00, 4.50E+00, 4.75E+00, 5.00E+00, 5.25E+00, 5.50E+00, 5.75E+00, 6.00E+00, 6.25E+00, 6.50E+00, 6.75E+00, 7.00E+00, 7.25E+00, 7.50E+00, 7.75E+00, 8.00E+00, 8.25E+00, 8.50E+00, 8.75E+00, 9.00E+00, 9.50E+00, 1.00E+01, 1.05E+01, 1.10E+01, 1.15E+01, 1.20E+01, 1.25E+01, 1.30E+01, 1.35E+01, 1.40E+01, 1.45E+01, 1.50E+01, 1.60E+01, 1.70E+01, 1.80E+01, 1.90E+01, 2.00E+01, 3.00E+01, 4.00E+01, 5.00E+01, 1.00E+02 };
    double[] y = { 5.69E+08, 1.19E+08, 5.13E+07, 2.81E+07, 1.74E+07, 1.16E+07, 8.07E+06, 5.84E+06, 4.34E+06, 3.30E+06, 2.56E+06, 2.01E+06, 1.60E+06, 1.29E+06, 1.05E+06, 8.67E+05, 7.19E+05, 6.01E+05, 5.05E+05, 4.27E+05, 3.63E+05, 2.45E+05, 1.68E+05, 1.17E+05, 8.20E+04, 5.85E+04, 4.25E+04, 3.15E+04, 2.39E+04, 1.86E+04, 1.48E+04, 1.21E+04, 1.01E+04, 8.53E+03, 7.36E+03, 6.44E+03, 5.71E+03, 5.13E+03, 4.67E+03, 4.29E+03, 3.98E+03, 3.73E+03, 3.52E+03, 3.35E+03, 3.20E+03, 3.07E+03, 2.96E+03, 2.86E+03, 2.78E+03, 2.63E+03, 2.50E+03, 2.39E+03, 2.29E+03, 2.20E+03, 2.11E+03, 2.03E+03, 1.96E+03, 1.89E+03, 1.83E+03, 1.77E+03, 1.71E+03, 1.61E+03, 1.51E+03, 1.43E+03, 1.35E+03, 1.28E+03, 8.12E+02, 5.58E+02, 3.99E+02, 8.75E+01 };
    double[] newx = new double[dirs.Count];
    for (int i = 0; i < dirs.Count; i++)
    {
        newx[i] = straightResults[i].d;
    }
    double[] newy = SmoothingFunction.LinearSpline(x, y, newx);
    double res = 0;
    for (int i = 0; i < dirs.Count; i++)
    {
        res += newy[i];
    }
    res /= dirs.Count;
    Console.WriteLine($"[直线传输] 平均剂量: {res:F6}");
    sw.Stop();
    //SaveResultsCsv("straight.csv", straightResults);
    float avgStraight = straightResults.Count > 0 ? straightResults.Average(r => r.d) : 0f;
    Console.WriteLine($"[直线传输] 平均路径长度: {avgStraight:F6}");
    Console.WriteLine($"[直线传输] 总耗时: {sw.ElapsedMilliseconds} ms, 每射线: {(sw.Elapsed.TotalMilliseconds / Math.Max(1, straightResults.Count)):F3} ms");

    // 可选：直线传输监控指标（平均）：八叉树候选部件数、KD筛选前三角数、KD筛选后三角数
    //{
    //    double avgOctreeParts, avgTrisBeforeKD, avgTrisAfterKD;
    //    ComputeStraightDiagnostics(parts, partsOctree, origin, numRays, out avgOctreeParts, out avgTrisBeforeKD, out avgTrisAfterKD);
    //    Console.WriteLine($"[直线传输][监控] 平均八叉树候选部件数: {avgOctreeParts:F2}");
    //    Console.WriteLine($"[直线传输][监控] 平均KD前三角数: {avgTrisBeforeKD:F2}");
    //    Console.WriteLine($"[直线传输][监控] 平均KD后三角数: {avgTrisAfterKD:F2}");
    //}
}
//int numRays = 400; // 射线数量（可按需调整）
//Point origin = new Point(0, 0, 0);
//var dirs = GenerateUniformDirections(numRays);
//// 直线传输：生成结果、保存CSV并统计
//sw.Restart();
//var straightResults = ComputeResultsStraight(parts, partsOctree, origin, dirs);
//sw.Stop();
////SaveResultsCsv("straight.csv", straightResults);
//float avgStraight = straightResults.Count > 0 ? straightResults.Average(r => r.d) : 0f;
//Console.WriteLine($"[直线传输] 平均路径长度: {avgStraight:F6}");
//Console.WriteLine($"[直线传输] 总耗时: {sw.ElapsedMilliseconds} ms, 每射线: {(sw.Elapsed.TotalMilliseconds / Math.Max(1, straightResults.Count)):F3} ms");

// 扩散传输：生成结果、保存CSV并统计
//sw.Restart();
//var diffusionResults = ComputeResultsDiffusion(parts, partsOctree, origin, dirs);
//sw.Stop();
//SaveResultsCsv("diffusion.csv", diffusionResults);
//float avgDiffusion = diffusionResults.Count > 0 ? diffusionResults.Average(r => r.d) : 0f;
//Console.WriteLine($"[扩散传输] 平均路径长度: {avgDiffusion:F6}");
//Console.WriteLine($"[扩散传输] 总耗时: {sw.ElapsedMilliseconds} ms, 每射线: {(sw.Elapsed.TotalMilliseconds / Math.Max(1, diffusionResults.Count)):F3} ms");



// 逐射线结果：方向(x y z) 与厚度 d
static void SaveResultsCsv(string path, List<(Vector3 dir, float d)> rows)
{
    using var writer = new StreamWriter(path, false);
    writer.WriteLine("x y z d");
    for (int i = 0; i < rows.Count; i++)
    {
        var v = rows[i].dir;
        var d = rows[i].d;
        writer.WriteLine($"{v.X} {v.Y} {v.Z} {d}");
    }
}

// 直线传输：返回每条射线的结果
List<(Vector3 dir, float d)> ComputeResultsStraight(List<Part> parts, OctreeParts octree, Point origin, List<Vector3> dirs)
{
    var results = new List<(Vector3 dir, float d)>(dirs.Count);
    for (int i = 0; i < dirs.Count; i++)
    {
        var (len, _, _, _) = RunStraightForRay(parts, octree, origin, dirs[i]);
        results.Add((dirs[i], len));
    }
    return results;
}

// 扩散传输：返回每条射线的结果（将每条扩散段长度求和作为厚度）
List<(Vector3 dir, float d)> ComputeResultsDiffusion(List<Part> parts, OctreeParts octree, Point origin, List<Vector3> dirs)
{
    var results = new List<(Vector3 dir, float d)>(dirs.Count);
    for (int i = 0; i < dirs.Count; i++)
    {
        Ray r = new Ray(origin, new Point(dirs[i].X, dirs[i].Y, dirs[i].Z));
        var paths = DiffusionTransport.ComputePaths(r, parts, octree: octree);
        float raySum = 0f;
        for (int j = 0; j < paths.Count; j++) raySum += paths[j].pathLength;
        results.Add((dirs[i], raySum));
    }
    return results;
}

float ComputeAverageStraight(List<Part> parts, OctreeParts octree, Point origin, int n)
{
    var dirs = GenerateUniformDirections(n);
    float sum = 0f;
    for (int i = 0; i < dirs.Count; i++)
    {
        var (len, _, _, _) = RunStraightForRay(parts, octree, origin, dirs[i]);
        sum += len;
    }
    return sum / Math.Max(1, dirs.Count);
}

float ComputeAverageDiffusion(List<Part> parts, OctreeParts octree, Point origin, int n)
{
    var dirs = GenerateUniformDirections(n);
    float sum = 0f;
    for (int i = 0; i < dirs.Count; i++)
    {
        Ray r = new Ray(origin, new Point(dirs[i].X, dirs[i].Y, dirs[i].Z));
        var paths = DiffusionTransport.ComputePaths(r, parts, octree: octree);
        float raySum = 0f;
        for (int j = 0; j < paths.Count; j++) raySum += paths[j].pathLength;
        sum += raySum;
    }
    return sum / Math.Max(1, dirs.Count);
}

void ComputeStraightDiagnostics(List<Part> parts, OctreeParts octree, Point origin, int n, out double avgOctreeParts, out double avgTrisBeforeKD, out double avgTrisAfterKD)
{
    var dirs = GenerateUniformDirections(n);
    long sumOctree = 0;
    long sumBefore = 0;
    long sumAfter = 0;
    for (int i = 0; i < dirs.Count; i++)
    {
        var (_, oc, tb, ta) = RunStraightForRay(parts, octree, origin, dirs[i]);
        sumOctree += oc;
        sumBefore += tb;
        sumAfter += ta;
    }
    double denom = Math.Max(1, dirs.Count);
    avgOctreeParts = sumOctree / denom;
    avgTrisBeforeKD = sumBefore / denom;
    avgTrisAfterKD = sumAfter / denom;
}

(float length, int octreeCount, int trisBeforeKD, int trisAfterKD) RunStraightForRay(List<Part> parts, OctreeParts octree, Point originPoint, Vector3 dir)
{
    const float EPS = 1e-6f;
    Vector3 oV = originPoint.ToVector();
    Vector3 dV = Vector3.Normalize(dir);
    if (dV.LengthSquared() < EPS * EPS) return (0f, 0, 0, 0);

    int octreeCountAccum = 0;
    int trisBeforeAccum = 0;
    int trisAfterAccum = 0;

    var candidateParts = octree.QueryRay(oV, dV);
    octreeCountAccum += candidateParts.Count;
    for (int i = 0; i < candidateParts.Count; i++) trisBeforeAccum += candidateParts[i].mesh.Count;
    List<(float t, Vector3 p)> hits = new List<(float t, Vector3 p)>();
    for (int i = 0; i < candidateParts.Count; i++)
    {
        var part = candidateParts[i];
        KDTree tree = trees[part];
        var triangles = tree.FindPotentialIntersections(oV, dV);
        // 遍历计算
        if (true)
        {
            triangles = part.mesh;
        }
        trisAfterAccum += triangles.Count;
        for (int k = 0; k < triangles.Count; k++)
        {
            var tri = triangles[k];
            var (intersects, t, u, v) = RayTriangleIntersection.RayTriangleIntersect(tri.ToVector(), oV, dV);
            if (!intersects || t <= EPS) continue;
            var vtx = tri.ToVector();
            var P = (1 - u - v) * vtx[0] + u * vtx[1] + v * vtx[2];
            hits.Add((t, P));
        }
    }

    hits.Sort((a, b) => a.t.CompareTo(b.t));
    List<Vector3> orderedPoints = new List<Vector3>();
    const float T_EPS = 1e-5f;
    float lastT = -1f;
    for (int i = 0; i < hits.Count; i++)
    {
        var h = hits[i];
        if (lastT < 0 || Math.Abs(h.t - lastT) > T_EPS)
        {
            orderedPoints.Add(h.p);
            lastT = h.t;
        }
    }

    float straightPathLen = 0f;
    if (orderedPoints.Count > 0)
    {
        if ((orderedPoints.Count % 2) == 0)
        {
            for (int i = 0; i < orderedPoints.Count; i += 2)
            {
                straightPathLen += Vector3.Distance(orderedPoints[i], orderedPoints[i + 1]);
            }
        }
        else
        {
            // 若起点在内部，第一段从起点到第一个交点
            straightPathLen += Vector3.Distance(oV, orderedPoints[0]);
            for (int i = 1; i + 1 < orderedPoints.Count; i += 2)
            {
                straightPathLen += Vector3.Distance(orderedPoints[i], orderedPoints[i + 1]);
            }
        }
    }

    return (straightPathLen, octreeCountAccum, trisBeforeAccum, trisAfterAccum);
}

static List<Vector3> GenerateUniformDirections(int n)
{
    var dirs = new List<Vector3>(Math.Max(1, n));
    if (n <= 0) return dirs;
    const float PI = (float)Math.PI;
    float phi = (1 + (float)Math.Sqrt(5)) * 0.5f; // 黄金比
    float ga = 2 * PI * (1 - 1 / phi);
    for (int i = 0; i < n; i++)
    {
        float t = (i + 0.5f) / n;
        float z = 1 - 2 * t;
        float r = (float)Math.Sqrt(Math.Max(0.0, 1 - z * z));
        float theta = ga * i;
        float x = r * (float)Math.Cos(theta);
        float y = r * (float)Math.Sin(theta);
        dirs.Add(Vector3.Normalize(new Vector3(x, y, z)));
    }
    return dirs;
}
