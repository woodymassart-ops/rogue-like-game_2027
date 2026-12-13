using System;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;
using UnityEditor;
using UnityEngine;

namespace RogueLikeGame.EditorTools
{
    public sealed class BalanceWindow : EditorWindow
    {
        private static readonly string[] Stars = { "★", "★★", "★★★" };
        private GameDatabase _database;
        private readonly System.Collections.Generic.List<ScriptableObject> _temporaryData = new();
        private BalanceTeam _team = new BalanceTeam();
        private int _round = 1;
        private int _count = 100;
        private int _seed = 22;
        private Vector2 _scroll;
        private string _error;
        private BalanceStats _stats;
        private string[] _log;

        [MenuItem(BalanceReport.Menu + "Simulateur")]
        public static void Open() => GetWindow<BalanceWindow>("Équilibrage");

        private void OnEnable()
        {
            minSize = new Vector2(560, 420);
            var prototype = AssetDatabase.LoadAssetAtPath<GameDatabase>(BalanceReport.Prototype);
            _database = prototype == null ? null : PrototypeManor.WithLongEntries(prototype, _temporaryData);
        }

        private void OnDisable()
        {
            foreach (var asset in _temporaryData) DestroyImmediate(asset);
            _temporaryData.Clear();
        }

        private void ClearResults()
        {
            _error = null;
            _stats = null;
            _log = null;
        }

        private void OnGUI()
        {
            var database = (GameDatabase)EditorGUILayout.ObjectField("Base de jeu", _database, typeof(GameDatabase), false);
            if (database != _database)
            {
                _database = database;
                _team = new BalanceTeam();
                ClearResults();
            }
            if (!_database || !_database.Settings)
            {
                EditorGUILayout.HelpBox("Choisissez une base avec ses réglages de combat.", MessageType.Info);
                return;
            }

            var units = _database.Entries.OfType<UnitData>().Where(u => u).OrderBy(u => u.DisplayName).ToArray();
            var names = new[] { "— Vide —" }.Concat(units.Select(u => u.DisplayName)).ToArray();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (new EditorGUILayout.HorizontalScope())
            {
                _round = EditorGUILayout.IntSlider("Manoir · round", _round, 1, 22);
                using (new EditorGUI.DisabledScope(_database.Settings.Columns < 4))
                    if (GUILayout.Button("Charger les deux camps"))
                    {
                        _team = BalanceTeam.Manor(_round);
                        ClearResults();
                    }
                if (GUILayout.Button("Vider"))
                {
                    _team = new BalanceTeam();
                    ClearResults();
                }
            }

            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawSide(CombatSide.Player, "Joueur", units, names);
                DrawSide(CombatSide.Enemy, "Ennemi", units, names);
            }
            if (EditorGUI.EndChangeCheck()) ClearResults();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Graine");
                _seed = Math.Max(0, EditorGUILayout.IntField(_seed, GUILayout.Width(75)));
                if (GUILayout.Button("1 combat")) Simulate(false);
                GUILayout.Label("N");
                _count = Math.Max(1, EditorGUILayout.IntField(_count, GUILayout.Width(75)));
                if (GUILayout.Button("Série de 1 à N")) Simulate(true);
            }

            if (_error != null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_log != null)
                foreach (string line in _log)
                    EditorGUILayout.LabelField(line, line.StartsWith("Tour ") ? EditorStyles.boldLabel : EditorStyles.wordWrappedLabel);
            if (_stats != null)
            {
                EditorGUILayout.LabelField($"Graines 1 à {_stats.Count} · " + BalanceReport.Summary(_stats), EditorStyles.wordWrappedLabel);
                Row("Totaux par unité", "Dégâts", "Soins", "Morts");
                foreach (var u in _stats.Units)
                    Row(u.Label, u.Damage.ToString(), u.Healing.ToString(), u.Deaths.ToString());
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawSide(CombatSide side, string title, UnitData[] units, string[] names)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(title + " · A avant / R arrière", EditorStyles.boldLabel);
                foreach (var row in new[] { BoardRow.Front, BoardRow.Back })
                for (int i = 0; i < _database.Settings.Columns; i++)
                {
                    var cell = _team.At(side, row, i);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"{(row == BoardRow.Front ? "A" : "R")}{i + 1}", GUILayout.Width(26));
                        int index = Array.FindIndex(units, u => u.Id == cell.Id) + 1;
                        if (index == 0 && cell.Id != null)
                        {
                            if (GUILayout.Button($"Retirer « {cell.Id} » (absente)"))
                            {
                                cell.Id = null;
                                ClearResults();
                            }
                            continue;
                        }
                        int next = EditorGUILayout.Popup(index, names, GUILayout.MinWidth(110));
                        if (next != index)
                        {
                            cell.Id = next == 0 ? null : units[next - 1].Id;
                            cell.Stars = 1;
                        }
                        using (new EditorGUI.DisabledScope(next == 0))
                            cell.Stars = EditorGUILayout.Popup(cell.Stars - 1, Stars, GUILayout.Width(64)) + 1;
                    }
                }
            }
        }

        private static void Row(string label, string damage, string healing, string deaths)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(label, EditorStyles.wordWrappedLabel);
                foreach (string value in new[] { damage, healing, deaths })
                    GUILayout.Label(value, GUILayout.Width(85));
            }
        }

        private void Simulate(bool series)
        {
            ClearResults();
            try
            {
                var placements = _team.Build(_database);
                var settings = _database.Settings.ToDefinition();
                if (series) _stats = BalanceStats.Run(placements, settings, _count, ShowProgress);
                else
                {
                    var result = CombatSimulator.Run(new CombatSetup(placements, (ulong)_seed, settings));
                    _log = ($"Graine {_seed} · " + BalanceReport.Journal(result)).Split('\n');
                }
            }
            catch (Exception ex)
            {
                _error = ex.Message;
            }
            finally
            {
                if (series && _count > 100) EditorUtility.ClearProgressBar();
            }
        }

        private void ShowProgress(int completed)
        {
            if (_count > 100 && completed % 50 == 0 &&
                EditorUtility.DisplayCancelableProgressBar("Équilibrage", $"{completed} / {_count}", (float)completed / _count))
                throw new OperationCanceledException("Série annulée.");
        }
    }
}
