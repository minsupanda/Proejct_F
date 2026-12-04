using System;
using ProjectF.Construction;
using ProjectF.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjectF.Editor
{
    public static class LumberSetup
    {
        public const string SettingsPath = "Assets/ProjectF/Data/LumberSettings.asset";
        public const string PrefabPath = "Assets/ProjectF/Prefabs/LumberCamp.prefab";
        public const string SpritePath = "Assets/ProjectF/Art/LumberCamp.png";
        [MenuItem("Project F/Select Lumber Settings")]
        public static void SelectSettings() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<LumberSettings>(SettingsPath);

        [MenuItem("Project F/Setup/Add Lumber Camp")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != CombatSceneSetup.ScenePath)
                throw new InvalidOperationException("Open and save BasicCombat and stop Play before adding lumber camps.");
            if (Object.FindAnyObjectByType<LumberHUD>(FindObjectsInactive.Include) != null) return;
            var construction = Object.FindAnyObjectByType<WallConstruction>();
            var stockpile = Object.FindAnyObjectByType<EstateStockpile>();
            var labor = Object.FindAnyObjectByType<EstateLabor>();
            var placement = Object.FindAnyObjectByType<WallPlacementController>();
            var tabs = Object.FindAnyObjectByType<EconomyPanelTabs>();
            var canvas = GameObject.Find("Command HUD");
            if (construction == null || stockpile == null || labor == null || placement == null || tabs == null || canvas == null)
                throw new InvalidOperationException("Construction, population labor and economy tabs are required.");
            var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Import the lumber camp sprite before setup.");
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256; importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; importer.isReadable = false; importer.maxTextureSize = 512;
            importer.filterMode = FilterMode.Bilinear; importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite == null) throw new InvalidOperationException("Lumber sprite import failed.");
            var settings = AssetDatabase.LoadAssetAtPath<LumberSettings>(SettingsPath);
            if (settings == null) { settings = ScriptableObject.CreateInstance<LumberSettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = CreatePrefab(sprite);
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add lumber camp");
            Ref(construction, "lumberPrefab", prefab.GetComponent<WallStructure>()); Ref(construction, "lumberSettings", settings);
            var trees = Object.FindObjectsByType<WoodResourceNode>();
            // Stable coordinate order makes equal-distance choices independent of object lookup order.
            Array.Sort(trees, (a, b) => { int x = a.transform.position.x.CompareTo(b.transform.position.x); return x != 0 ? x : a.transform.position.y.CompareTo(b.transform.position.y); });
            var data = new SerializedObject(construction); var sources = data.FindProperty("lumberSources"); sources.arraySize = trees.Length;
            for (int i = 0; i < trees.Length; i++) sources.GetArrayElementAtIndex(i).objectReferenceValue = trees[i];
            data.ApplyModifiedProperties();
            var panel = Rect("Lumber Production", canvas.transform, new Vector2(-18, -294), new Vector2(260, 128));
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1);
            Undo.RegisterCreatedObjectUndo(panel.gameObject, "Add lumber panel");
            panel.gameObject.AddComponent<Image>().color = new Color(.18f, .12f, .08f, .96f);
            var status = Label("Status", panel, new Vector2(12, -8), new Vector2(236, 74));
            status.text = "LUMBER 35W / +5W / 4s\nSTAFF 0 / 0 / MAP WOOD 120\nNeeds trees within 6 units";
            var button = Button("Build Lumber", panel, new Vector2(12, -82), new Vector2(236, 34), "BUILD LUMBER CAMP");
            var hud = panel.gameObject.AddComponent<LumberHUD>();
            Ref(hud, "construction", construction); Ref(hud, "placement", placement); Ref(hud, "labor", labor);
            Ref(hud, "status", status); Ref(hud, "button", button); Ref(hud, "buttonLabel", button.transform.Find("Label").GetComponent<Text>());
            ResizeTab((RectTransform)tabs.transform.Find("Food"), 0);
            ResizeTab((RectTransform)tabs.transform.Find("Housing"), 66);
            ResizeTab((RectTransform)tabs.transform.Find("Workers"), 132);
            var tab = Button("Wood", tabs.transform, new Vector2(198, 0), new Vector2(62, 28), "WOOD");
            tab.GetComponentInChildren<Text>().fontSize = 12;
            Ref(tabs, "lumberPanel", panel.gameObject); Ref(tabs, "lumberButton", tab);
            panel.gameObject.SetActive(false);
            var pause = canvas.transform.Find("Pause HUD"); if (pause != null) panel.SetSiblingIndex(pause.GetSiblingIndex());
            Undo.CollapseUndoOperations(group); Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        private static GameObject CreatePrefab(Sprite sprite)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(FarmSetup.PrefabPath);
            if (source == null) throw new InvalidOperationException("The existing farm prefab is required.");
            var root = Object.Instantiate(source); root.name = "Lumber Camp";
            try
            {
                Object.DestroyImmediate(root.GetComponent<FarmProduction>());
                root.AddComponent<LumberProduction>();
                var data = new SerializedObject(root.GetComponent<ProductionWorkplace>());
                data.FindProperty("kind").enumValueIndex = (int)ProductionKind.Lumber; data.ApplyModifiedPropertiesWithoutUndo();
                var view = root.GetComponentInChildren<SpriteRenderer>(true); view.name = "Lumber Sprite"; view.sprite = sprite;
                view.transform.localScale = new Vector3(1.8f / sprite.bounds.size.x, 1.8f / sprite.bounds.size.y, 1);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }
        private static void ResizeTab(RectTransform rect, float x)
        {
            Undo.RecordObject(rect, "Resize economy tab"); rect.anchoredPosition = new Vector2(x, 0); rect.sizeDelta = new Vector2(62, 28);
            var label = rect.Find("Label").GetComponent<Text>(); Undo.RecordObject(label.rectTransform, "Resize tab label");
            Undo.RecordObject(label, "Resize tab font"); label.rectTransform.sizeDelta = new Vector2(62, 28); label.fontSize = 12;
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private static Text Label(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 14;
            text.color = new Color(1, .93f, .74f); text.raycastTarget = false; return text;
        }
        private static Button Button(string name, Transform parent, Vector2 position, Vector2 size, string title)
        {
            var rect = Rect(name, parent, position, size);
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.34f, .23f, .14f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Label("Label", rect, Vector2.zero, size); label.text = title; label.alignment = TextAnchor.MiddleCenter; return button;
        }
        private static void Ref(Object target, string field, Object value)
        {
            var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties();
        }
    }
}
