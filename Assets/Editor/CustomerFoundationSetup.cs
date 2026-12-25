#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class CustomerFoundationSetup
    {
        private const string PrefabPath =
            "Assets/Prefabs/Customer.prefab";

        static CustomerFoundationSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Customer Foundation")]
        public static void Setup()
        {
            CustomerController customerPrefab =
                CreateCustomerPrefab();
            if (customerPrefab == null)
            {
                return;
            }

            if (GameObject.Find("Customer Spawner") != null)
            {
                return;
            }

            GameObject spawnerObject =
                new GameObject("Customer Spawner");
            CustomerSpawner spawner =
                spawnerObject.AddComponent<CustomerSpawner>();

            Transform[] players =
            {
                GameObject.Find("Player 1")?.transform,
                GameObject.Find("Player 2")?.transform
            };

            spawner.Configure(
                customerPrefab,
                players,
                4,
                8f,
                1.5f,
                45f,
                3f,
                new Vector2(-9f, -9f),
                new Vector2(9f, 9f));

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static CustomerController CreateCustomerPrefab()
        {
            CustomerController existing =
                AssetDatabase.LoadAssetAtPath<CustomerController>(
                    PrefabPath);
            if (existing != null)
            {
                GameObject prefabContents =
                    PrefabUtility.LoadPrefabContents(PrefabPath);
                if (prefabContents.GetComponentInChildren<OrderDisplay>() ==
                    null)
                {
                    prefabContents.AddComponent<OrderDisplay>();
                    PrefabUtility.SaveAsPrefabAsset(
                        prefabContents,
                        PrefabPath);
                }

                PrefabUtility.UnloadPrefabContents(prefabContents);
                return AssetDatabase.LoadAssetAtPath<CustomerController>(
                    PrefabPath);
            }

            EnsureFolder("Assets", "Prefabs");

            GameObject customer = GameObject.CreatePrimitive(
                PrimitiveType.Capsule);
            customer.name = "Customer";
            customer.transform.localScale = new Vector3(0.75f, 1f, 0.75f);

            Renderer renderer = customer.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateCustomerMaterial();
            customer.AddComponent<CustomerController>();
            customer.AddComponent<OrderDisplay>();

            CustomerController controller =
                PrefabUtility.SaveAsPrefabAsset(
                    customer,
                    PrefabPath)
                    ?.GetComponent<CustomerController>();
            Object.DestroyImmediate(customer);
            return controller;
        }

        private static Material CreateCustomerMaterial()
        {
            const string materialPath =
                "Assets/Prefabs/CustomerMaterial.mat";
            Material existing =
                AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (existing != null)
            {
                return existing;
            }

            Shader shader =
                Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError(
                    "The Universal Render Pipeline/Lit shader could not be found.");
                return null;
            }

            Material material = new Material(shader)
            {
                name = "CustomerMaterial"
            };
            material.SetColor("_BaseColor", new Color(0.9f, 0.35f, 0.15f));
            AssetDatabase.CreateAsset(material, materialPath);
            return material;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
