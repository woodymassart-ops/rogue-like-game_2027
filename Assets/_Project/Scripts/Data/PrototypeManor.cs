using System;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Data
{
    public static class PrototypeManor
    {
        /// <summary>BALANCE §4. Exemplaires de chaque unité dans la réserve commune, par coût (indice 0 inutilisé).</summary>
        public static IReadOnlyList<int> ReserveCopies { get; } = new[] { 0, 14, 12, 11, 10, 9 };

        public static RunEngine CreateEngine(GameDatabase database, int finalRound = 7, RivalSettings rival = null,
            int hero = 0, int? partner = null)
        {
            if (hero == partner) throw new ArgumentException("Deux héros distincts sont nécessaires.");
            UnitDefinition Principal(int index) => ((UnitData)database.FindById(Heroes.Id(index))).ToDefinition();
            var first = Principal(hero);
            var second = partner.HasValue ? Principal(partner.Value) : null;
            var catalog = database.Entries.OfType<UnitData>().Where(u =>
                (u.Cost > 0 || u.Id == "auron") && u.Id != first.Id && u.Id != second?.Id).Select(u =>
            {
                var set = PrototypeAwakenings.For(u.Id);
                int cost = u.Id == "auron" ? 2 : u.Cost;
                return new CatalogUnit(u.ToDefinition(), cost, ReserveCopies[cost], set?.Awakenings, set?.Transcendence);
            });
            return new RunEngine(catalog, first, second, finalRound: finalRound, rival: rival,
                items: database.Entries.OfType<ItemData>().Select(x => x.ToDefinition()));
        }

        public static void AddLongEntries(UnitData warrior, Func<string, UnitData> unit,
            Func<string, SkillData> skill, Func<string, ItemData> item)
        {
            SkillData Ability(string id, string name, SkillTrigger trigger, TargetRule target, params SkillEffectData[] effects)
            {
                var data = skill(id);
                bool defense = trigger == SkillTrigger.SelfHealthAtOrBelow;
                data.Configure(id, name, trigger, target, effects, defense ? (id == "orsolf-def" ? 30 : 20) : 0,
                    defense ? 1 : 0, defense ? 2 : 0, interval: trigger == SkillTrigger.EveryNthAction ? 4 : 0);
                return data;
            }

            SkillData Basic(string id, string name, TargetRule target) =>
                Ability(id + "-off", name, SkillTrigger.EveryTurn, target, new SkillEffectData(EffectKind.Damage, percent: 100));
            SkillData Drain(string id, string name, int damage, int drain, TargetRule target = TargetRule.EnemyHighestMana) =>
                Ability(id + "-ult", name, SkillTrigger.ManaFull, target,
                    new SkillEffectData(EffectKind.Damage, damage), new SkillEffectData(EffectKind.ManaDrain, drain));

            var book = unit("grimoire");
            book.Configure("grimoire", "Grimoire hanté", Race.None, Element.None, 0, BoardRow.Back, 28, 5, 0, 5, 60,
                Basic("grimoire", "Page tranchante", TargetRule.EnemyRanged), ultimate: Drain("grimoire", "Page noire", 6, 30));
            unit("veilleur").Configure("veilleur", "Veilleur des tombes", Race.None, Element.None, 0, BoardRow.Front,
                100, 8, 3, 3, 60, Basic("veilleur", "Hallebarde de veille", TargetRule.EnemyMelee),
                Ability("veilleur-def", "Pierre tombale", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                    new SkillEffectData(EffectKind.ArmorBuff, 2)));
            unit("orelie").Configure("orelie", "Dame Orélie, archiviste", Race.None, Element.None, 0, BoardRow.Back,
                260, 9, 1, 5, 80, Basic("orelie", "Plume acérée", TargetRule.EnemyRanged),
                Ability("orelie-def", "Les rayonnages s’ouvrent", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                    new SkillEffectData(EffectKind.Shield, 25), new SkillEffectData(EffectKind.Summon,
                        summonUnit: book, count: 2, placement: SummonPlacement.LeftmostFrontRow)),
                Drain("orelie", "Index interdit", 14, int.MaxValue), 20, manaPerHitTaken: 2,
                phaseTwo: Drain("orelie-phase2", "Index maudit", 18, int.MaxValue));
            var shadow = unit("orsolf-ombre");
            shadow.Configure("orsolf-ombre", "Orsolf, l’Ombre libérée", Race.None, Element.None, 0, BoardRow.Front,
                330, 12, 0, 6, 60, Basic("orsolf-ombre", "Griffe d’ombre", TargetRule.EnemyBackRowFirst),
                ultimate: Drain("orsolf-ombre", "Dernier Silence", 10, 40, TargetRule.EnemyAll),
                startingMana: 30, manaPerHitTaken: 2);
            unit("orsolf").Configure("orsolf", "Orsolf Haukke, le Gisant", Race.None, Element.None, 0, BoardRow.Front,
                520, 11, 3, 3, 90, Basic("orsolf", "Lame du premier duc", TargetRule.EnemyMelee),
                Ability("orsolf-def", "Le Gisant s’éveille", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                    new SkillEffectData(EffectKind.Shield, 60), new SkillEffectData(EffectKind.AttackBuff, 4, scope: EffectScope.Self)),
                Ability("orsolf-ult", "Procession des Restants", SkillTrigger.ManaFull, TargetRule.Self,
                    new SkillEffectData(EffectKind.Summon, summonUnit: warrior, count: 2, stars: 2)),
                manaPerAttack: 20, manaPerHitTaken: 2,
                periodic: Ability("orsolf-dalle", "Dalle du silence", SkillTrigger.EveryNthAction, TargetRule.EnemyFrontRow,
                    new SkillEffectData(EffectKind.Damage, 8), new SkillEffectData(EffectKind.Stun, 20)),
                onDeath: Ability("orsolf-mort", "L’Ombre libérée", SkillTrigger.OnDeath, TargetRule.Self,
                    new SkillEffectData(EffectKind.Summon, summonUnit: shadow, victory: true)));
            foreach (string id in new[] { "plume", "linceul" }.Concat(ManorItems.EngineIds)) item(id).Configure(ManorItems.Find(id));
        }

        public static GameDatabase WithLongEntries(GameDatabase database, ICollection<ScriptableObject> created)
        {
            bool hasBoss = database.FindById("orsolf") != null;
            bool hasEngines = ManorItems.EngineIds.All(id => database.FindById(id) != null);
            if (hasBoss && hasEngines) return database;
            var entries = database.Entries.ToList();
            T Entry<T>(string id) where T : GameEntry
            {
                var asset = ScriptableObject.CreateInstance<T>();
                created.Add(asset);
                entries.Add(asset);
                return asset;
            }
            if (!hasBoss)
                AddLongEntries((UnitData)database.FindById("guerrier"), Entry<UnitData>, Entry<SkillData>, Entry<ItemData>);
            else
                foreach (string id in ManorItems.EngineIds)
                    if (database.FindById(id) == null) Entry<ItemData>(id).Configure(ManorItems.Find(id));
            var copy = ScriptableObject.CreateInstance<GameDatabase>();
            created.Add(copy);
            copy.Configure(database.Settings, entries);
            return copy;
        }

        public static IEnumerable<(BoardRow row, int column, string id, int stars)> Wave(int round, int players = 1)
            => RunPlan.Long22.Wave(round, players);

        public static IEnumerable<RunEnemy> Enemies(GameDatabase database, int round, int players = 1)
            => RunPlan.Long22.Enemies(id => ((UnitData)database.FindById(id)).ToDefinition(), round, players);
    }
}
