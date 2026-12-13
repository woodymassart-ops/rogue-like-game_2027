using RogueLikeGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.HudControls;

namespace RogueLikeGame.EditorTools
{
    public static class HudSample
    {
        private const string Menu = "Rogue Like Game/UI/Essai/";
        private const string Folder = "Assets/_Project/UI/";
        private static Scene _scene;
        private static PanelSettings _settings;

        [MenuItem(Menu + "PC")]
        private static void Desktop() => Show(false);
        [MenuItem(Menu + "Mobile")]
        private static void Mobile() => Show(true);
        [MenuItem(Menu + "PC", true), MenuItem(Menu + "Mobile", true)]
        private static bool CanShow() => Application.isPlaying;

        [MenuItem(Menu + "Fermer")]
        private static void Close()
        {
            if (_scene.IsValid() && _scene.isLoaded) SceneManager.UnloadSceneAsync(_scene);
            if (_settings != null) Object.Destroy(_settings);
            _scene = default;
        }

        private static void Show(bool mobile)
        {
            Close();
            _scene = SceneManager.CreateScene("Essai HUD " + System.Guid.NewGuid());
            var host = new GameObject("Essai HUD");
            SceneManager.MoveGameObjectToScene(host, _scene);
            _settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(Folder + "PrototypePanel.asset"));
            _settings.sortingOrder = 100;
            var area = new SafeAreaPanel(_settings, mobile);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = _settings;
            document.rootVisualElement.Add(area);
            area.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(Folder + "Prototype.uss"));
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "HudSample.uxml").CloneTree(area);

            var inventory = area.Q("inventory");
            ScrollView card = null;
            Button badge = null;
            void Inspect()
            {
                if (card != null)
                {
                    card.RemoveFromHierarchy();
                    card = null;
                    return;
                }
                card = Card(area, badge, new Vector2(280, 160));
                card.Add(new Label("Terre · 2/4"));
                card.Add(new Label("Chaque combattant compte une fois."));
                card.Add(ActionButton("Fermer", Inspect));
            }
            badge = Synergy("▲", 2, 4, 1, Inspect);
            inventory.Add(badge);
            inventory.Add(Reserve(null, "Banc libre", Inspect));
            inventory.Add(Resource("★", 6));
            var digits = area.Q("digits");
            foreach (var size in new[] { "hudBody", "hudValue", "hudTitle" })
                digits.Add(Number("0123456789 / 2 5 8", size));

            var doors = area.Q("doors");
            area.Q("rival").Insert(0, Drawer("Rival", doors));
            var choices = new Button[2];
            void Select(int selected)
            {
                for (int i = 0; i < choices.Length; i++)
                {
                    choices[i].text = (i == selected ? "● " : "○ ") + "Porte " + (i + 1);
                    choices[i].EnableInClassList("selected", i == selected);
                }
            }
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                choices[i] = ActionButton("", () => Select(index));
                doors.Add(choices[i]);
            }
            Select(0);
            var actions = area.Q("actions");
            actions.Add(ActionButton(mobile ? "PC" : "Mobile", () => Show(!mobile)));
            actions.Add(ActionButton("Prêt", Close, true));
            badge.Focus();
        }
    }
}
