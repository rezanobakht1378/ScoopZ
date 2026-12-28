#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class ArenaSetup
    {
        private const string ModelPath = "Assets/ART/Models/Field v1.fbx";
        private const string TexturePath = "Assets/ART/Textures/ArenaField.png";
        private const string MaterialPath = "Assets/ART/Materials/ArenaField.mat";
        private const string ArenaName = "Field v1 Arena";

        static ArenaSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Field v1 Arena")]
        public static void Setup()
        {
            if (GameObject.Find(ArenaName) != null ||
                GameObject.Find("ScoopZ Field V3") != null ||
                GameObject.Find("ScoopZ Field V2") != null)
            {
                return;
            }

            GameObject modelPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelPrefab == null)
            {
                Debug.LogError($"Arena setup could not load '{ModelPath}'.");
                return;
            }

            Texture2D texture = CreateOrLoadTexture();
            Material material = CreateOrLoadMaterial(texture);
            if (texture == null || material == null)
            {
                return;
            }

            RemovePrimitiveArena();

            GameObject arena =
                PrefabUtility.InstantiatePrefab(modelPrefab) as GameObject;
            if (arena == null)
            {
                Debug.LogError("Arena setup could not instantiate the Field v1 prefab.");
                return;
            }

            arena.name = ArenaName;
            AssignMaterialAndColliders(arena, material);
            FitArena(arena);
            AddInvisibleBoundaryColliders(arena);

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static Texture2D CreateOrLoadTexture()
        {
            if (File.Exists(TexturePath))
            {
                AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
                Texture2D existingTexture =
                    AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
                if (existingTexture != null)
                {
                    return existingTexture;
                }
            }

            EnsureFolder("Assets/ART", "Textures");
            Texture2D texture = new Texture2D(512, 512, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[512 * 512];

            for (int y = 0; y < 512; y++)
            {
                for (int x = 0; x < 512; x++)
                {
                    float noise = Mathf.PerlinNoise(x * 0.035f, y * 0.035f);
                    bool gridLine = x % 64 < 2 || y % 64 < 2;
                    bool majorGridLine = x % 128 < 3 || y % 128 < 3;
                    Color color = new Color(
                        0.16f + noise * 0.07f,
                        0.34f + noise * 0.12f,
                        0.16f + noise * 0.04f);

                    if (gridLine)
                    {
                        color *= 0.72f;
                    }

                    if (majorGridLine)
                    {
                        color *= 0.58f;
                    }

                    pixels[y * 512 + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer =
                AssetImporter.GetAtPath(TexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        private static Material CreateOrLoadMaterial(Texture2D texture)
        {
            EnsureFolder("Assets/ART", "Materials");

            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                Shader shader =
                    Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    Debug.LogError(
                        "The Universal Render Pipeline/Lit shader could not be found.");
                    return null;
                }

                material = new Material(shader)
                {
                    name = "ArenaField"
                };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static void AssignMaterialAndColliders(
            GameObject arena,
            Material material)
        {
            MeshFilter[] meshFilters =
                arena.GetComponentsInChildren<MeshFilter>(true);

            foreach (MeshFilter meshFilter in meshFilters)
            {
                MeshRenderer renderer =
                    meshFilter.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = material;
                }

                MeshCollider collider =
                    meshFilter.GetComponent<MeshCollider>();
                if (collider == null)
                {
                    collider = meshFilter.gameObject.AddComponent<MeshCollider>();
                }

                collider.sharedMesh = meshFilter.sharedMesh;
                collider.convex = false;
            }
        }

        private static void FitArena(GameObject arena)
        {
            Bounds bounds = CalculateBounds(arena);
            if (bounds.size == Vector3.zero)
            {
                Debug.LogError("The Field v1 arena has no renderable bounds.");
                return;
            }

            arena.transform.position = new Vector3(
                -bounds.center.x,
                -bounds.min.y,
                -bounds.center.z);

            float horizontalSize = Mathf.Max(bounds.size.x, bounds.size.z);
            if (horizontalSize > 0f)
            {
                arena.transform.localScale =
                    Vector3.one * (20f / horizontalSize);
            }

            bounds = CalculateBounds(arena);
            arena.transform.position = new Vector3(
                -bounds.center.x,
                -bounds.min.y,
                -bounds.center.z);
        }

        private static Bounds CalculateBounds(GameObject arena)
        {
            Renderer[] renderers =
                arena.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(arena.transform.position, Vector3.zero);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static void AddInvisibleBoundaryColliders(GameObject arena)
        {
            Bounds bounds = CalculateBounds(arena);
            GameObject boundaryRoot =
                new GameObject("Invisible Arena Boundaries");
            boundaryRoot.transform.SetParent(arena.transform, true);

            float thickness = 0.5f;
            float height = 3f;
            float width = bounds.size.x + thickness * 2f;
            float depth = bounds.size.z + thickness * 2f;

            CreateBoundary(
                boundaryRoot.transform,
                "North Boundary",
                new Vector3(0f, height * 0.5f, bounds.max.z),
                new Vector3(width, height, thickness));
            CreateBoundary(
                boundaryRoot.transform,
                "South Boundary",
                new Vector3(0f, height * 0.5f, bounds.min.z),
                new Vector3(width, height, thickness));
            CreateBoundary(
                boundaryRoot.transform,
                "West Boundary",
                new Vector3(bounds.min.x, height * 0.5f, 0f),
                new Vector3(thickness, height, depth));
            CreateBoundary(
                boundaryRoot.transform,
                "East Boundary",
                new Vector3(bounds.max.x, height * 0.5f, 0f),
                new Vector3(thickness, height, depth));
        }

        private static void CreateBoundary(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 size)
        {
            GameObject boundary = new GameObject(name);
            boundary.transform.SetParent(parent, false);
            boundary.transform.localPosition = position;
            BoxCollider collider = boundary.AddComponent<BoxCollider>();
            collider.size = size;
        }

        private static void RemovePrimitiveArena()
        {
            string[] primitiveNames =
            {
                "Ground",
                "North Wall",
                "South Wall",
                "West Wall",
                "East Wall"
            };

            foreach (string primitiveName in primitiveNames)
            {
                GameObject primitive = GameObject.Find(primitiveName);
                if (primitive != null)
                {
                    Object.DestroyImmediate(primitive);
                }
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string folderPath = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
