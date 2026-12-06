using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenvale
{
    /// <summary>
    /// Turns a soft "shape function" into one smooth piece of ground with rounded edges
    /// and sloping sides. This is what makes the road look like a road instead of blocks.
    ///
    /// The shape function says, for any spot (x, z): above 0 = ground here, below 0 = no ground.
    /// </summary>
    public static class ContourMesher
    {
        public static Mesh Build(string name, Func<float, float, float> shape, Rect area, float step,
            float topY, float bottomY, float flare, float uvScale)
        {
            int nx = Mathf.CeilToInt(area.width / step), nz = Mathf.CeilToInt(area.height / step);
            int px = nx + 1, pz = nz + 1;

            // Measure the shape on a fine net of points.
            var value = new float[px * pz];
            for (int j = 0; j < pz; j++)
                for (int i = 0; i < px; i++)
                    value[j * px + i] = shape(area.xMin + i * step, area.yMin + j * step);

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var cornerVertex = NewIndexArray(px * pz);
            var edgeVertexH = NewIndexArray(nx * pz);   // crossings on edges that run along x
            var edgeVertexV = NewIndexArray(px * nz);   // crossings on edges that run along z
            var bottomH = NewIndexArray(nx * pz);
            var bottomV = NewIndexArray(px * nz);

            var polygon = new List<int>(8);
            var crossingTop = new List<int>(4);
            var crossingBottom = new List<int>(4);
            var crossingIsExit = new List<bool>(4);
            var cx = new int[4];
            var cz = new int[4];

            for (int j = 0; j < nz; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    // The four corners of this little square, going round anticlockwise.
                    cx[0] = i; cz[0] = j;
                    cx[1] = i + 1; cz[1] = j;
                    cx[2] = i + 1; cz[2] = j + 1;
                    cx[3] = i; cz[3] = j + 1;

                    polygon.Clear();
                    crossingTop.Clear();
                    crossingBottom.Clear();
                    crossingIsExit.Clear();

                    for (int k = 0; k < 4; k++)
                    {
                        int n = (k + 1) % 4;
                        float a = value[cz[k] * px + cx[k]], b = value[cz[n] * px + cx[n]];
                        bool insideA = a > 0f, insideB = b > 0f;

                        if (insideA)
                        {
                            int corner = cz[k] * px + cx[k];
                            if (cornerVertex[corner] < 0)
                            {
                                cornerVertex[corner] = vertices.Count;
                                float x = area.xMin + cx[k] * step, z = area.yMin + cz[k] * step;
                                vertices.Add(new Vector3(x, topY, z));
                                uvs.Add(new Vector2(x, z) * uvScale);
                            }
                            polygon.Add(cornerVertex[corner]);
                        }

                        if (insideA == insideB) continue;

                        // The outline of the shape cuts through this side of the square.
                        bool alongX = cz[k] == cz[n];
                        int edge = alongX
                            ? cz[k] * nx + Mathf.Min(cx[k], cx[n])
                            : Mathf.Min(cz[k], cz[n]) * px + cx[k];
                        int[] tops = alongX ? edgeVertexH : edgeVertexV;
                        int[] bottoms = alongX ? bottomH : bottomV;

                        if (tops[edge] < 0)
                        {
                            float t = a / (a - b);
                            float x = area.xMin + Mathf.Lerp(cx[k], cx[n], t) * step;
                            float z = area.yMin + Mathf.Lerp(cz[k], cz[n], t) * step;

                            // Which way is "outwards" here? Downhill on the shape function.
                            float e = step * 0.5f;
                            var outward = new Vector2(shape(x - e, z) - shape(x + e, z), shape(x, z - e) - shape(x, z + e));
                            outward = outward.sqrMagnitude > 1e-10f ? outward.normalized : Vector2.zero;

                            tops[edge] = vertices.Count;
                            vertices.Add(new Vector3(x, topY, z));
                            uvs.Add(new Vector2(x, z) * uvScale);

                            bottoms[edge] = vertices.Count;
                            vertices.Add(new Vector3(x + outward.x * flare, bottomY, z + outward.y * flare));
                            uvs.Add(new Vector2(x, z) * uvScale);
                        }

                        polygon.Add(tops[edge]);
                        crossingTop.Add(tops[edge]);
                        crossingBottom.Add(bottoms[edge]);
                        crossingIsExit.Add(insideA);
                    }

                    // The flat top.
                    for (int k = 1; k + 1 < polygon.Count; k++)
                    {
                        triangles.Add(polygon[0]);
                        triangles.Add(polygon[k + 1]);
                        triangles.Add(polygon[k]);
                    }

                    // The sloping side, from where the outline leaves the square to where it comes back.
                    for (int k = 0; k < crossingTop.Count; k++)
                    {
                        if (!crossingIsExit[k]) continue;
                        int n = (k + 1) % crossingTop.Count;
                        triangles.Add(crossingTop[k]); triangles.Add(crossingTop[n]); triangles.Add(crossingBottom[n]);
                        triangles.Add(crossingTop[k]); triangles.Add(crossingBottom[n]); triangles.Add(crossingBottom[k]);
                    }
                }
            }

            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); // shared corners give the soft, rounded "clay" edge
            mesh.RecalculateBounds();
            return mesh;
        }

        static int[] NewIndexArray(int length)
        {
            var array = new int[length];
            for (int i = 0; i < length; i++) array[i] = -1;
            return array;
        }
    }
}
