using System;
using ProjectF.Combat;
using ProjectF.Economy;
using ProjectF.Input;
using ProjectF.Invasion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjectF.Editor
{
    public static class MilitiaShieldSetup
    {
        public const string SettingsPath = "Assets/ProjectF/Data/MilitiaShieldSettings.asset";
        private const string ArtPath = "Assets/ProjectF/Art/MilitiaShield.png";

        [MenuItem("Project F/Setup/Add Militia Shields")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CombatSceneSetup.ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open and save BasicCombat and stop Play before adding equipment.");
            if (Object.FindAnyObjectByType<ShieldHUD>(FindObjectsInactive.Include) != null) return;
            var selection = Object.FindAnyObjectByType<SelectionStatusHUD>();
            var commands = Object.FindAnyObjectByType<UnitCommandController>();
            var stock = Object.FindAnyObjectByType<EstateStockpile>();
            var invasion = Object.FindAnyObjectByType<PortalInvasion>();
            if (selection == null || commands == null || stock == null || invasion == null)
                throw new InvalidOperationException("Selection, stockpile and invasion must be installed first.");
            var importer = AssetImporter.GetAtPath(ArtPath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Import MilitiaShield.png first.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
            var settings = AssetDatabase.LoadAssetAtPath<MilitiaShieldSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<MilitiaShieldSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            var armory = Undo.AddComponent<EstateArmory>(stock.gameObject);
            Bind(armory, "settings", settings);
            Bind(armory, "stockpile", stock);
            Bind(armory, "invasion", invasion);
            var buttonRect = CreateRect("Militia Shield", selection.transform, new Vector2(0, 0), new Vector2(230, 33));
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0, 0);
            Undo.RegisterCreatedObjectUndo(buttonRect.gameObject, "Add militia shield button");
            var background = buttonRect.gameObject.AddComponent<Image>();
            background.color = new Color(.18f, .29f, .26f);
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var icon = CreateRect("Shield", buttonRect, new Vector2(3, 0), new Vector2(33, 33)).gameObject.AddComponent<Image>();
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var caption = CreateRect("Label", buttonRect, new Vector2(38, 0), new Vector2(187, 33)).gameObject.AddComponent<Text>();
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.fontSize = 14;
            caption.alignment = TextAnchor.MiddleLeft;
            caption.raycastTarget = false;
            caption.text = "ISSUE SHIELD / 10 WOOD";
            var hud = Undo.AddComponent<ShieldHUD>(selection.gameObject);
            Bind(hud, "armory", armory);
            Bind(hud, "commands", commands);
            Bind(hud, "button", button);
            Bind(hud, "caption", caption);
            buttonRect.gameObject.SetActive(false);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
        private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }
        private static void Bind(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedProperties();
        }
    }
}
