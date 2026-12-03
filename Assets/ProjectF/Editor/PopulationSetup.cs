using System;
using ProjectF.Combat;
using ProjectF.Construction;
using ProjectF.Economy;
using ProjectF.Invasion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ProjectF.Editor
{
    public static class PopulationSetup
    {
        public const string SettingsPath = "Assets/ProjectF/Data/PopulationSettings.asset";
        public const string PrefabPath = "Assets/ProjectF/Prefabs/Cottage.prefab";
        public const string SpritePath = "Assets/ProjectF/Art/Cottage.png";
        [MenuItem("Project F/Select Population Settings")]
        public static void SelectSettings() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<PopulationSettings>(SettingsPath);
        [MenuItem("Project F/Setup/Add Housing And Population")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != CombatSceneSetup.ScenePath)
                throw new InvalidOperationException("Open and save BasicCombat and stop Play before adding housing.");
            if (Object.FindAnyObjectByType<PopulationHUD>(FindObjectsInactive.Include) != null) { ConfigureTabs(); return; }
            var construction = Object.FindAnyObjectByType<WallConstruction>();
            var stockpile = Object.FindAnyObjectByType<EstateStockpile>();
            var invasion = Object.FindAnyObjectByType<PortalInvasion>();
            var recruitment = Object.FindAnyObjectByType<UnitRecruitment>();
            var placement = Object.FindAnyObjectByType<WallPlacementController>();
            var canvas = GameObject.Find("Command HUD");
            if (construction == null || stockpile == null || invasion == null || recruitment == null || placement == null || canvas == null)
                throw new InvalidOperationException("Existing estate, construction, invasion, recruitment and HUD are required.");
            var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Import the cottage sprite before setup.");
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.isReadable = false; importer.maxTextureSize = 512; importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed; importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite == null) throw new InvalidOperationException("Cottage sprite import failed.");
            var settings = AssetDatabase.LoadAssetAtPath<PopulationSettings>(SettingsPath);
            if (settings == null) { settings = ScriptableObject.CreateInstance<PopulationSettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(FarmSetup.PrefabPath);
                if (source == null) throw new InvalidOperationException("Existing farm structure prefab is required.");
                var house = Object.Instantiate(source); house.name = "Cottage";
                try
                {
                    Object.DestroyImmediate(house.GetComponent<FarmProduction>());
                    house.AddComponent<HouseBuilding>();
                    var renderer = house.GetComponentInChildren<SpriteRenderer>(true);
                    renderer.name = "Cottage Sprite"; renderer.sprite = sprite;
                    renderer.transform.localScale = new Vector3(1.8f / sprite.bounds.size.x, 1.8f / sprite.bounds.size.y, 1);
                    prefab = PrefabUtility.SaveAsPrefabAsset(house, PrefabPath);
                }
                finally { Object.DestroyImmediate(house); }
            }
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add housing and population");
            var population = stockpile.GetComponent<EstatePopulation>();
            if (population == null) population = Undo.AddComponent<EstatePopulation>(stockpile.gameObject);
            Ref(population, "settings", settings); Ref(population, "stockpile", stockpile); Ref(population, "invasion", invasion);
            Ref(construction, "population", population); Ref(construction, "housePrefab", prefab.GetComponent<WallStructure>());
            Ref(recruitment, "population", population);
            var root = Rect("Population", canvas.transform, new Vector2(-18, -294), new Vector2(260, 128));
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 1);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add population HUD");
            root.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.16f, .13f, .1f, .96f);
            var status = Label("Status", root, new Vector2(12, -8), new Vector2(236, 74), 14);
            status.text = "POPULATION 12 / 12\nCIVILIANS 8 / TRAINING 0\nHOUSE +4 CAPACITY\nBuild housing for arrivals";
            var buttonRect = Rect("Build House", root, new Vector2(12, -82), new Vector2(236, 34));
            var background = buttonRect.gameObject.AddComponent<UnityEngine.UI.Image>(); background.color = new Color(.4f, .31f, .19f);
            var button = buttonRect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = background;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var caption = Label("Label", buttonRect, Vector2.zero, new Vector2(236, 34), 15);
            caption.text = "BUILD HOUSE / 35W"; caption.alignment = TextAnchor.MiddleCenter;
            var hud = root.gameObject.AddComponent<PopulationHUD>();
            Ref(hud, "population", population); Ref(hud, "stockpile", stockpile); Ref(hud, "construction", construction);
            Ref(hud, "placement", placement); Ref(hud, "status", status); Ref(hud, "button", button); Ref(hud, "buttonLabel", caption);
            var pause = canvas.transform.Find("Pause HUD"); if (pause != null) root.SetSiblingIndex(pause.GetSiblingIndex());
            Undo.CollapseUndoOperations(group);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            ConfigureTabs();
        }
        private static void ConfigureTabs()
        {
            if (Object.FindAnyObjectByType<EconomyPanelTabs>() != null) return;
            var scene = SceneManager.GetActiveScene(); var canvas = GameObject.Find("Command HUD");
            var food = Object.FindAnyObjectByType<FarmHUD>();
            var housing = Object.FindAnyObjectByType<PopulationHUD>(FindObjectsInactive.Include);
            if (food == null || housing == null || canvas == null) throw new InvalidOperationException("Both economy panels are required.");
            Undo.RecordObject(food.transform, "Arrange economy tabs"); Undo.RecordObject(housing.transform, "Arrange economy tabs");
            var foodRect = (RectTransform)food.transform; foodRect.anchoredPosition = new Vector2(-18, -294);
            var housingRect = (RectTransform)housing.transform;
            housingRect.anchorMin = housingRect.anchorMax = housingRect.pivot = new Vector2(1, 1);
            housingRect.anchoredPosition = new Vector2(-18, -294); housingRect.sizeDelta = new Vector2(260, 128);
            var status = (RectTransform)housing.transform.Find("Status");
            Undo.RecordObject(status, "Arrange population status"); status.sizeDelta = new Vector2(236, 74);
            var houseButton = (RectTransform)housing.transform.Find("Build House");
            Undo.RecordObject(houseButton, "Arrange house button"); houseButton.anchoredPosition = new Vector2(12, -82); houseButton.sizeDelta = new Vector2(236, 34);
            var houseCaption = (RectTransform)houseButton.Find("Label"); Undo.RecordObject(houseCaption, "Arrange house caption"); houseCaption.sizeDelta = new Vector2(236, 34);
            var supply = Object.FindAnyObjectByType<ArmySupplyHUD>();
            if (supply != null) { Undo.RecordObject(supply.transform, "Arrange supply HUD"); ((RectTransform)supply.transform).anchoredPosition = new Vector2(-18, -434); }
            var root = Rect("Economy Tabs", canvas.transform, new Vector2(-18, -258), new Vector2(260, 28));
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 1);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add economy tabs");
            var foodButton = Tab("Food", root, 0, "FOOD"); var housingButton = Tab("Housing", root, 134, "HOUSING");
            var tabs = root.gameObject.AddComponent<EconomyPanelTabs>();
            Ref(tabs, "foodPanel", food.gameObject); Ref(tabs, "housingPanel", housing.gameObject);
            Ref(tabs, "foodButton", foodButton); Ref(tabs, "housingButton", housingButton);
            Ref(tabs, "placement", Object.FindAnyObjectByType<WallPlacementController>());
            Undo.RecordObject(housing.gameObject, "Show food panel first"); housing.gameObject.SetActive(false);
            var pause = canvas.transform.Find("Pause HUD"); if (pause != null) root.SetSiblingIndex(pause.GetSiblingIndex());
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        private static UnityEngine.UI.Button Tab(string name, Transform parent, float x, string title)
        {
            var rect = Rect(name, parent, new Vector2(x, 0), new Vector2(126, 28));
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color(.3f, .25f, .15f);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var label = Label("Label", rect, Vector2.zero, new Vector2(126, 28), 14); label.text = title; label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private static UnityEngine.UI.Text Label(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
            text.color = new Color(1, .93f, .8f); text.raycastTarget = false; return text;
        }
        private static void Ref(Object target, string field, Object value)
        {
            var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties();
        }
    }
}
