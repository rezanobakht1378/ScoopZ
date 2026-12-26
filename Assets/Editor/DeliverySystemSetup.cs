#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class DeliverySystemSetup
    {
        private const string DataFolder =
            "Assets/ART/Data";
        private const string IngredientFolder =
            "Assets/Prefabs/Ingredients";

        static DeliverySystemSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Delivery System")]
        public static void Setup()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            RecipeBook recipeBook =
                AssetDatabase.LoadAssetAtPath<RecipeBook>(
                    $"{DataFolder}/RecipeBook.asset");
            if (recipeBook == null)
            {
                Debug.LogError(
                    "Delivery setup requires the RecipeBook asset.");
                return;
            }

            GameObject deliveryObject =
                GameObject.Find("Delivery Handler");
            if (deliveryObject == null)
            {
                deliveryObject = new GameObject("Delivery Handler");
            }

            DeliveryHandler deliveryHandler =
                deliveryObject.GetComponent<DeliveryHandler>();
            if (deliveryHandler == null)
            {
                deliveryHandler =
                    deliveryObject.AddComponent<DeliveryHandler>();
            }

            ProjectileController projectilePrefab =
                CreateProjectilePrefab();
            IngredientSpawner.SpawnEntry[] entries =
                CreateIngredientPrefabs();

            GameObject ingredientSpawnerObject =
                GameObject.Find("Ingredient Spawner");
            if (ingredientSpawnerObject == null)
            {
                ingredientSpawnerObject =
                    new GameObject("Ingredient Spawner");
            }

            IngredientSpawner ingredientSpawner =
                ingredientSpawnerObject.GetComponent<IngredientSpawner>();
            if (ingredientSpawner == null)
            {
                ingredientSpawner =
                    ingredientSpawnerObject.AddComponent<IngredientSpawner>();
            }
            CustomerSpawner customerSpawner =
                GameObject.Find("Customer Spawner")
                    ?.GetComponent<CustomerSpawner>();
            ingredientSpawner.Configure(
                entries,
                customerSpawner);

            ConfigurePlayer(
                "Player 1",
                1,
                recipeBook,
                projectilePrefab,
                deliveryHandler);
            ConfigurePlayer(
                "Player 2",
                2,
                recipeBook,
                projectilePrefab,
                deliveryHandler);

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayer(
            string playerName,
            int playerId,
            RecipeBook recipeBook,
            ProjectileController projectilePrefab,
            DeliveryHandler deliveryHandler)
        {
            GameObject player = GameObject.Find(playerName);
            if (player == null)
            {
                Debug.LogError(
                    $"Delivery setup could not find '{playerName}'.");
                return;
            }

            PlayerInputHandler inputHandler =
                player.GetComponent<PlayerInputHandler>();
            Camera playerCamera =
                player.GetComponentInChildren<Camera>();

            PlayerInventory inventory =
                player.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                inventory = player.AddComponent<PlayerInventory>();
            }

            PlayerPickupController pickup =
                player.GetComponent<PlayerPickupController>();
            if (pickup == null)
            {
                pickup = player.AddComponent<PlayerPickupController>();
            }
            pickup.Configure(
                inputHandler,
                inventory,
                playerCamera,
                3f);

            WeaponController weapon =
                player.GetComponent<WeaponController>();
            if (weapon == null)
            {
                weapon = player.AddComponent<WeaponController>();
            }
            weapon.Configure(
                inputHandler,
                inventory,
                playerCamera,
                recipeBook,
                projectilePrefab,
                deliveryHandler,
                playerId);
        }

        private static IngredientSpawner.SpawnEntry[]
            CreateIngredientPrefabs()
        {
            EnsureFolder("Assets/Prefabs", "Ingredients");

            string[] baseIds =
            {
                "Vanilla",
                "Chocolate",
                "Strawberry"
            };
            string[] toppingIds =
            {
                "ChocolateSauce",
                "Nuts",
                "Sprinkles"
            };

            IngredientSpawner.SpawnEntry[] entries =
                new IngredientSpawner.SpawnEntry[6];
            int index = 0;

            for (int i = 0; i < baseIds.Length; i++)
            {
                IngredientDefinition definition =
                    AssetDatabase.LoadAssetAtPath<IngredientDefinition>(
                        $"{DataFolder}/{baseIds[i]}.asset");
                entries[index++] = CreateIngredientEntry(
                    definition,
                    PrimitiveType.Sphere,
                    new Vector3(-6f + i * 2f, 0.5f, 4f));
            }

            for (int i = 0; i < toppingIds.Length; i++)
            {
                IngredientDefinition definition =
                    AssetDatabase.LoadAssetAtPath<IngredientDefinition>(
                        $"{DataFolder}/{toppingIds[i]}.asset");
                entries[index++] = CreateIngredientEntry(
                    definition,
                    PrimitiveType.Cube,
                    new Vector3(-6f + i * 2f, 0.5f, -4f));
            }

            return entries;
        }

        private static IngredientSpawner.SpawnEntry
            CreateIngredientEntry(
                IngredientDefinition definition,
                PrimitiveType primitive,
                Vector3 position)
        {
            IngredientSpawner.SpawnEntry entry =
                new IngredientSpawner.SpawnEntry
                {
                    Definition = definition,
                    Position = position
                };

            if (definition == null)
            {
                return entry;
            }

            string path =
                $"{IngredientFolder}/{definition.IngredientId}.prefab";
            IngredientPickup prefab =
                AssetDatabase.LoadAssetAtPath<IngredientPickup>(path);

            if (prefab == null)
            {
                GameObject ingredient =
                    GameObject.CreatePrimitive(primitive);
                ingredient.name = definition.DisplayName;
                ingredient.transform.localScale =
                    Vector3.one * 0.55f;

                Renderer renderer =
                    ingredient.GetComponent<Renderer>();
                renderer.sharedMaterial =
                    CreateIngredientMaterial(definition);

                IngredientIdentity identity =
                    ingredient.AddComponent<IngredientIdentity>();
                identity.Configure(definition);
                ingredient.AddComponent<IngredientPickup>();

                prefab =
                    PrefabUtility.SaveAsPrefabAsset(
                        ingredient,
                        path)
                        ?.GetComponent<IngredientPickup>();
                Object.DestroyImmediate(ingredient);
            }

            entry.Prefab = prefab;
            return entry;
        }

        private static Material CreateIngredientMaterial(
            IngredientDefinition definition)
        {
            string path =
                $"{IngredientFolder}/{definition.IngredientId}.mat";
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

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
                name = definition.DisplayName
            };
            material.SetColor("_BaseColor", definition.Color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static ProjectileController CreateProjectilePrefab()
        {
            const string path =
                "Assets/Prefabs/Projectile.prefab";
            ProjectileController existing =
                AssetDatabase.LoadAssetAtPath<ProjectileController>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder("Assets", "Prefabs");

            GameObject projectile =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "Projectile";
            projectile.transform.localScale =
                Vector3.one * 0.25f;

            Renderer renderer =
                projectile.GetComponent<Renderer>();
            renderer.sharedMaterial =
                CreateProjectileMaterial();

            Rigidbody rigidbody =
                projectile.AddComponent<Rigidbody>();
            rigidbody.useGravity = false;
            rigidbody.isKinematic = false;

            SphereCollider collider =
                projectile.GetComponent<SphereCollider>();
            collider.isTrigger = true;

            projectile.AddComponent<ProjectileController>();

            ProjectileController prefab =
                PrefabUtility.SaveAsPrefabAsset(
                    projectile,
                    path)
                    ?.GetComponent<ProjectileController>();
            Object.DestroyImmediate(projectile);
            return prefab;
        }

        private static Material CreateProjectileMaterial()
        {
            const string path =
                "Assets/Prefabs/Projectile.mat";
            Material existing =
                AssetDatabase.LoadAssetAtPath<Material>(path);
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
                name = "Projectile"
            };
            material.SetColor("_BaseColor", Color.yellow);
            AssetDatabase.CreateAsset(material, path);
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
