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
        private const string BaseMeshPath =
            "Assets/ithappy/Creative_Characters_FREE/Prefabs/Base_Mesh.prefab";
        private const string CharacterFolder =
            "Assets/ithappy/Creative_Characters_FREE/Saved_Characters";

        static CustomerFoundationSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Customer Foundation")]
        public static void Setup()
        {
            if (GameObject.Find("GameController") != null)
            {
                return;
            }

            CustomerController customerPrefab =
                CreateCustomerPrefab();
            if (customerPrefab == null)
            {
                return;
            }

            GameObject spawnerObject =
                GameObject.Find("Customer Spawner");
            if (spawnerObject == null)
            {
                spawnerObject = new GameObject("Customer Spawner");
            }

            CustomerSpawner spawner =
                spawnerObject.GetComponent<CustomerSpawner>();
            if (spawner == null)
            {
                spawner =
                    spawnerObject.AddComponent<CustomerSpawner>();
            }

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
                1.2f,
                2f,
                45f,
                3f,
                new Vector2(-9f, -9f),
                new Vector2(9f, 9f));
            spawner.ConfigureCharacterPrefabs(
                new[]
                {
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{CharacterFolder}/Character1/Character 3.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{CharacterFolder}/Character2/Character.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{CharacterFolder}/Character3/Character.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{CharacterFolder}/Character4/Character 1.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{CharacterFolder}/Character5/Character.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{CharacterFolder}/Character6/Character.prefab")
                });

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
                ConfigureCustomer(prefabContents);
                PrefabUtility.SaveAsPrefabAsset(
                    prefabContents,
                    PrefabPath);
                PrefabUtility.UnloadPrefabContents(prefabContents);
                return AssetDatabase.LoadAssetAtPath<CustomerController>(
                    PrefabPath);
            }

            EnsureFolder("Assets", "Prefabs");

            GameObject customer = new GameObject("Customer");
            ConfigureCustomer(customer);

            CustomerController controller =
                PrefabUtility.SaveAsPrefabAsset(
                    customer,
                    PrefabPath)
                    ?.GetComponent<CustomerController>();
            Object.DestroyImmediate(customer);
            return controller;
        }

        private static void ConfigureCustomer(GameObject customer)
        {
            customer.name = "Customer";
            customer.transform.localPosition = Vector3.zero;
            customer.transform.localRotation = Quaternion.identity;
            customer.transform.localScale = Vector3.one;

            MeshFilter meshFilter =
                customer.GetComponent<MeshFilter>();
            if (meshFilter != null)
            {
                Object.DestroyImmediate(meshFilter);
            }

            MeshRenderer meshRenderer =
                customer.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                Object.DestroyImmediate(meshRenderer);
            }

            for (int i = customer.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = customer.transform.GetChild(i);
                if (child.name == "Base_Mesh")
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            GameObject baseMesh =
                AssetDatabase.LoadAssetAtPath<GameObject>(BaseMeshPath);
            if (baseMesh == null)
            {
                Debug.LogError(
                    $"Customer setup could not load '{BaseMeshPath}'.");
                return;
            }

            GameObject baseMeshInstance =
                PrefabUtility.InstantiatePrefab(baseMesh) as GameObject;
            if (baseMeshInstance == null)
            {
                Debug.LogError(
                    $"Customer setup could not instantiate '{BaseMeshPath}'.");
                return;
            }

            baseMeshInstance.name = "Base_Mesh";
            baseMeshInstance.transform.SetParent(
                customer.transform,
                false);
            baseMeshInstance.transform.localPosition =
                new Vector3(0f, -1f, 0f);

            CapsuleCollider collider =
                customer.GetComponent<CapsuleCollider>();
            if (collider == null)
            {
                collider =
                    customer.AddComponent<CapsuleCollider>();
            }
            collider.radius = 0.5f;
            collider.height = 2f;
            collider.center = Vector3.zero;

            if (customer.GetComponent<CustomerController>() == null)
            {
                customer.AddComponent<CustomerController>();
            }

            if (customer.GetComponent<OrderDisplay>() == null)
            {
                customer.AddComponent<OrderDisplay>();
            }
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
