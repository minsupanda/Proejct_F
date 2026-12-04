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
    public static class LaborSetup
    {
        [MenuItem("Project F/Setup/Add Production Labor")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != CombatSceneSetup.ScenePath)
                throw new InvalidOperationException("Open and save BasicCombat and stop Play before adding labor.");
            if (Object.FindAnyObjectByType<LaborHUD>(FindObjectsInactive.Include) != null) return;
            var population = Object.FindAnyObjectByType<EstatePopulation>();
            var construction = Object.FindAnyObjectByType<WallConstruction>();
            var farmHUD = Object.FindAnyObjectByType<FarmHUD>(FindObjectsInactive.Include);
            var tabs = Object.FindAnyObjectByType<EconomyPanelTabs>();
            var canvas = GameObject.Find("Command HUD");
            if (population == null || construction == null || farmHUD == null || tabs == null || canvas == null)
                throw new InvalidOperationException("Existing population, construction and economy tabs are required.");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add production labor");
            var labor = population.GetComponent<EstateLabor>();
            if (labor == null) labor = Undo.AddComponent<EstateLabor>(population.gameObject);
            Ref(labor, "population", population); Ref(construction, "labor", labor); Ref(farmHUD, "labor", labor);
            var prefab = PrefabUtility.LoadPrefabContents(FarmSetup.PrefabPath);
            try
            {
                if (prefab.GetComponent<ProductionWorkplace>() == null) prefab.AddComponent<ProductionWorkplace>();
                PrefabUtility.SaveAsPrefabAsset(prefab, FarmSetup.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            var panel = Rect("Production Labor", canvas.transform, new Vector2(-18, -294), new Vector2(260, 128));
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1);
            Undo.RegisterCreatedObjectUndo(panel.gameObject, "Add labor panel");
            panel.gameObject.AddComponent<Image>().color = new Color(.12f, .17f, .14f, .96f);
            var status = Label("Status", panel, new Vector2(12, -8), new Vector2(236, 74));
            status.text = "FARM STAFF 0 / 0\nIDLE CIVILIANS 8\n1 worker per farm\nBuild a farm to assign workers";
            var assign = Button("Assign", panel, new Vector2(12, -82), new Vector2(114, 34), "ASSIGN +1");
            var release = Button("Release", panel, new Vector2(134, -82), new Vector2(114, 34), "RELEASE -1");
            var hud = panel.gameObject.AddComponent<LaborHUD>();
            Ref(hud, "labor", labor); Ref(hud, "status", status); Ref(hud, "assignButton", assign); Ref(hud, "releaseButton", release);
            var food = (RectTransform)tabs.transform.Find("Food"); var housing = (RectTransform)tabs.transform.Find("Housing");
            ResizeTab(food, 0); ResizeTab(housing, 89);
            var workButton = Button("Workers", tabs.transform, new Vector2(178, 0), new Vector2(82, 28), "WORKERS");
            Ref(tabs, "laborPanel", panel.gameObject); Ref(tabs, "laborButton", workButton);
            panel.gameObject.SetActive(false);
            var pause = canvas.transform.Find("Pause HUD"); if (pause != null) panel.SetSiblingIndex(pause.GetSiblingIndex());
            Undo.CollapseUndoOperations(group); Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        private static void ResizeTab(RectTransform rect, float x)
        {
            Undo.RecordObject(rect, "Resize economy tab"); rect.anchoredPosition = new Vector2(x, 0); rect.sizeDelta = new Vector2(82, 28);
            var caption = (RectTransform)rect.Find("Label"); Undo.RecordObject(caption, "Resize tab caption"); caption.sizeDelta = new Vector2(82, 28);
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
            text.color = new Color(.9f, 1, .92f); text.raycastTarget = false; return text;
        }
        private static Button Button(string name, Transform parent, Vector2 position, Vector2 size, string title)
        {
            var rect = Rect(name, parent, position, size);
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.22f, .34f, .25f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Label("Label", rect, Vector2.zero, size); label.text = title; label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        private static void Ref(Object target, string field, Object value)
        {
            var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties();
        }
    }
}
