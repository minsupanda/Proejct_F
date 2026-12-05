using System;
using ProjectF.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjectF.Editor
{
    public static class LaborFilterSetup
    {
        [MenuItem("Project F/Setup/Add Workplace Filter")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != CombatSceneSetup.ScenePath)
                throw new InvalidOperationException("Open and save BasicCombat and stop Play before adding a workplace filter.");
            var hud = Object.FindAnyObjectByType<LaborHUD>(FindObjectsInactive.Include);
            if (hud == null) throw new InvalidOperationException("The production labor panel is required.");
            var bindings = new SerializedObject(hud);
            if (bindings.FindProperty("filterButton").objectReferenceValue != null) return;
            var status = hud.transform.Find("Status").GetComponent<Text>();
            var button = Object.Instantiate(hud.transform.Find("Assign").GetComponent<Button>(), hud.transform);
            button.name = "Facility Filter";
            Undo.RegisterCreatedObjectUndo(button.gameObject, "Add workplace filter");
            Undo.RecordObject(status.rectTransform, "Resize labor status");
            status.rectTransform.sizeDelta = new Vector2(236, 38);
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(12, -49);
            rect.sizeDelta = new Vector2(236, 27);
            var caption = button.GetComponentInChildren<Text>(true);
            caption.rectTransform.sizeDelta = rect.sizeDelta;
            caption.text = "FACILITY: ALL  >";
            bindings.FindProperty("filterButton").objectReferenceValue = button;
            bindings.FindProperty("filterLabel").objectReferenceValue = caption;
            bindings.ApplyModifiedProperties();
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
