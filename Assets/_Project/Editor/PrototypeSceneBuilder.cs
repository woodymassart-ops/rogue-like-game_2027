using System;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.EditorTools
{
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";
        private const string PanelPath = "Assets/_Project/UI/PrototypePanel.asset";

        [MenuItem("Rogue Like Game/Prototype/Créer la scène du prototype")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var database = Require<GameDatabase>("Assets/_Project/Data/Prototype/GameDatabase.asset");
            var errors = database.Validate();
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));
            var styles = Require<StyleSheet>("Assets/_Project/UI/Prototype.uss");
            var theme = Require<ThemeStyleSheet>("Assets/_Project/UI/Prototype.tss");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            EditorUtility.SetDirty(panel);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Caméra").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(18, 18, 34, 255);
            var game = new GameObject("Manoir");
            game.AddComponent<UIDocument>().panelSettings = panel;
            game.AddComponent<PrototypeGameController>().Configure(database, styles);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Impossible de sauvegarder " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private static T Require<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Asset absent : " + path);
    }
}
