#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class ArenaMeshDiagnostic
    {
        private const string ReportPath = "Temp/arena_mesh_report.txt";
        private const string SessionKey = "ScoopZ.ArenaMeshDiagnostic.v3";

        static ArenaMeshDiagnostic()
        {
            EditorApplication.delayCall += WriteReport;
        }

        private static void WriteReport()
        {
            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }

            GameObject arena = GameObject.Find("ScoopZ Field V3");
            if (arena == null)
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            StringBuilder report = new StringBuilder();
            MeshRenderer[] renderers = arena.GetComponentsInChildren<MeshRenderer>(true);
            report.AppendLine("Renderer count: " + renderers.Length);

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                report.AppendLine("----");
                report.AppendLine("Name: " + renderer.gameObject.name);
                report.AppendLine("Active: " + renderer.gameObject.activeInHierarchy);
                report.AppendLine("Enabled: " + renderer.enabled);
                report.AppendLine("World pos: " + renderer.transform.position);
                report.AppendLine("World rot: " + renderer.transform.rotation.eulerAngles);
                report.AppendLine("Lossy scale: " + renderer.transform.lossyScale);
                report.AppendLine("Bounds: " + renderer.bounds);

                Material[] materials = renderer.sharedMaterials;
                report.AppendLine("Materials: " + materials.Length);
                for (int m = 0; m < materials.Length; m++)
                {
                    Material material = materials[m];
                    if (material == null)
                    {
                        report.AppendLine("  [" + m + "] null");
                        continue;
                    }

                    string shaderName = material.shader != null ? material.shader.name : "null";
                    report.AppendLine("  [" + m + "] " + material.name + " shader=" + shaderName);
                }

                if (mesh == null)
                {
                    report.AppendLine("Mesh: null");
                    continue;
                }

                report.AppendLine("Mesh: " + mesh.name + " readable=" + mesh.isReadable);
                report.AppendLine("Verts: " + mesh.vertexCount + " submeshes: " + mesh.subMeshCount);
                report.AppendLine("Mesh bounds: " + mesh.bounds);

                Mesh.MeshDataArray dataArray = Mesh.AcquireReadOnlyMeshData(mesh);
                Mesh.MeshData data = dataArray[0];
                var normalsNative = new Unity.Collections.NativeArray<Vector3>(
                    data.vertexCount,
                    Unity.Collections.Allocator.Temp);
                var verticesNative = new Unity.Collections.NativeArray<Vector3>(
                    data.vertexCount,
                    Unity.Collections.Allocator.Temp);
                data.GetNormals(normalsNative);
                data.GetVertices(verticesNative);
                Vector3[] normals = normalsNative.ToArray();
                Vector3[] vertices = verticesNative.ToArray();
                normalsNative.Dispose();
                verticesNative.Dispose();
                dataArray.Dispose();
                int up = 0;
                int down = 0;
                int side = 0;
                Vector3 normalSum = Vector3.zero;
                for (int n = 0; n < normals.Length; n++)
                {
                    Vector3 worldNormal = renderer.transform.TransformDirection(normals[n]).normalized;
                    normalSum += worldNormal;
                    if (worldNormal.y > 0.5f)
                    {
                        up++;
                    }
                    else if (worldNormal.y < -0.5f)
                    {
                        down++;
                    }
                    else
                    {
                        side++;
                    }
                }

                report.AppendLine("Normals up/down/side: " + up + "/" + down + "/" + side);
                if (normals.Length > 0)
                {
                    report.AppendLine("Average normal: " + (normalSum / normals.Length));
                }

                if (vertices.Length > 0)
                {
                    Vector3 min = renderer.transform.TransformPoint(vertices[0]);
                    Vector3 max = min;
                    for (int v = 1; v < vertices.Length; v++)
                    {
                        Vector3 world = renderer.transform.TransformPoint(vertices[v]);
                        min = Vector3.Min(min, world);
                        max = Vector3.Max(max, world);
                    }

                    report.AppendLine("World vertex min: " + min);
                    report.AppendLine("World vertex max: " + max);
                }

                if (renderer.gameObject.name == "Arena Ground")
                {
                    AppendSubmeshFacing(report, renderer, mesh);
                }
            }

            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, report.ToString());
        }

        private static void AppendSubmeshFacing(
            StringBuilder report,
            MeshRenderer renderer,
            Mesh mesh)
        {
            Mesh.MeshDataArray dataArray = Mesh.AcquireReadOnlyMeshData(mesh);
            Mesh.MeshData data = dataArray[0];
            var verticesNative = new Unity.Collections.NativeArray<Vector3>(
                data.vertexCount,
                Unity.Collections.Allocator.Temp);
            data.GetVertices(verticesNative);

            bool use32Bit = mesh.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32;
            var indices32 = use32Bit
                ? data.GetIndexData<int>()
                : default;
            var indices16 = use32Bit
                ? default
                : data.GetIndexData<ushort>();

            for (int submesh = 0; submesh < data.subMeshCount; submesh++)
            {
                UnityEngine.Rendering.SubMeshDescriptor descriptor =
                    data.GetSubMesh(submesh);
                int up = 0;
                int down = 0;
                int side = 0;
                for (int i = 0; i < descriptor.indexCount; i += 3)
                {
                    int i0;
                    int i1;
                    int i2;
                    if (use32Bit)
                    {
                        i0 = indices32[descriptor.indexStart + i];
                        i1 = indices32[descriptor.indexStart + i + 1];
                        i2 = indices32[descriptor.indexStart + i + 2];
                    }
                    else
                    {
                        i0 = indices16[descriptor.indexStart + i];
                        i1 = indices16[descriptor.indexStart + i + 1];
                        i2 = indices16[descriptor.indexStart + i + 2];
                    }
                    Vector3 w0 = renderer.transform.TransformPoint(verticesNative[i0]);
                    Vector3 w1 = renderer.transform.TransformPoint(verticesNative[i1]);
                    Vector3 w2 = renderer.transform.TransformPoint(verticesNative[i2]);
                    Vector3 faceNormal = Vector3.Cross(w1 - w0, w2 - w0).normalized;
                    if (faceNormal.y > 0.5f)
                    {
                        up++;
                    }
                    else if (faceNormal.y < -0.5f)
                    {
                        down++;
                    }
                    else
                    {
                        side++;
                    }
                }

                Vector3 subMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 subMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                for (int i = 0; i < descriptor.indexCount; i++)
                {
                    int index = use32Bit
                        ? indices32[descriptor.indexStart + i]
                        : indices16[descriptor.indexStart + i];
                    Vector3 world = renderer.transform.TransformPoint(verticesNative[index]);
                    subMin = Vector3.Min(subMin, world);
                    subMax = Vector3.Max(subMax, world);
                }

                report.AppendLine(
                    "Arena Ground submesh " + submesh +
                    " faces up/down/side: " + up + "/" + down + "/" + side +
                    " bounds " + subMin + " .. " + subMax);
            }

            verticesNative.Dispose();
            dataArray.Dispose();
            Debug.Log("Arena mesh diagnostic written to " + ReportPath);
        }
    }
}
#endif
