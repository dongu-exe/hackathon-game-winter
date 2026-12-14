using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameHackathon.Editor
{
    public sealed class MetreModelPostprocessor : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Art/Models/", StringComparison.Ordinal)
                || !assetPath.EndsWith(".obj", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Unity's OBJ importer mirrors X. Restore the library coordinates so
            // saved metre positions in park_layout.json match the imported meshes.
            var processed = new HashSet<Mesh>();

            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;

                if (mesh == null || !processed.Add(mesh))
                {
                    continue;
                }

                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;
                Vector4[] tangents = mesh.tangents;

                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i].x = -vertices[i].x;
                }

                for (int i = 0; i < normals.Length; i++)
                {
                    normals[i].x = -normals[i].x;
                }

                for (int i = 0; i < tangents.Length; i++)
                {
                    tangents[i].x = -tangents[i].x;
                    tangents[i].w = -tangents[i].w;
                }

                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.tangents = tangents;

                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    int[] indices = mesh.GetTriangles(submesh);

                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
                    }

                    mesh.SetTriangles(indices, submesh);
                }

                mesh.RecalculateBounds();
            }
        }
    }
}
