using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Numerics;
namespace ConsoleApp1
{
    internal class RayTriangleIntersection
    {
        public static (bool intersects, float t, float u, float v) RayTriangleIntersect(
        Vector3[] vertices,
        Vector3 rayOrigin,
        Vector3 rayDirection,
        bool culling = false,
        float epsilon = 1e-6f)
        {
            Vector3 vertex0 = vertices[0];
            Vector3 vertex1 = vertices[1];
            Vector3 vertex2 = vertices[2];

            Vector3 edge1 = vertex1 - vertex0;
            Vector3 edge2 = vertex2 - vertex0;

            Vector3 pVec = Vector3.Cross(rayDirection, edge2);
            float determinant = Vector3.Dot(pVec, edge1);

            if (culling)
            {
                if (determinant < epsilon)
                    return (false, 0f, 0f, 0f);

                Vector3 tVec = rayOrigin - vertex0;
                float u = Vector3.Dot(pVec, tVec);
                if (u < 0.0f || u > determinant)
                    return (false, 0f, 0f, 0f);

                Vector3 qVec = Vector3.Cross(tVec, edge1);
                float v = Vector3.Dot(qVec, rayDirection);
                if (v < 0.0f || (u + v) > determinant)
                    return (false, 0f, 0f, 0f);

                float invDeterminant = 1.0f / determinant;
                float t = Vector3.Dot(qVec, edge2) * invDeterminant;

                u *= invDeterminant;
                v *= invDeterminant;

                return (true, t, u, v);
            }
            else
            {
                if (Math.Abs(determinant) < epsilon)
                    return (false, 0f, 0f, 0f);

                float invDeterminant = 1.0f / determinant;
                Vector3 tVec = rayOrigin - vertex0;
                float u = Vector3.Dot(pVec, tVec) * invDeterminant;
                if (u < 0.0f || u > 1.0f)
                    return (false, 0f, 0f, 0f);

                Vector3 qVec = Vector3.Cross(tVec, edge1);
                float v = Vector3.Dot(qVec, rayDirection) * invDeterminant;
                if (v < 0.0f || (u + v) > 1.0f)
                    return (false, 0f, 0f, 0f);

                float t = Vector3.Dot(qVec, edge2) * invDeterminant;
                if (t < epsilon)
                    return (false, 0f, 0f, 0f);

                return (true, t, u, v);
            }
        }
    }
}
