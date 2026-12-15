using System;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    // Circuit horaire depuis la grille.
    public enum CampPlace { Gate, Chapel, Tent, Fire, Workshop }

    public static class CampHub
    {
        public static CampPlace Step(CampPlace place, bool forward)
        {
            const int count = (int)CampPlace.Workshop + 1;
            return (CampPlace)(((int)place + (forward ? 1 : count - 1)) % count);
        }

        public static int Version(CampProfile profile, CampPlace place)
        {
            // Le feu est commun à tout le camp, sans achat propre.
            bool upgraded = place switch
            {
                CampPlace.Workshop => profile.Owns(CampChoice.Spur) || profile.Owns(CampChoice.Incense) || profile.Owns(CampChoice.Hourglass),
                CampPlace.Tent => profile.Tree.Refund > 0 || profile.Owns(CampChoice.Front) || profile.Owns(CampChoice.Back),
                CampPlace.Chapel => profile.Owns(CampChoice.Guard) || profile.Owns(CampChoice.Assault),
                CampPlace.Fire => profile.Tree.Refund > 0 || profile.Unlocked.Count > 0,
                _ => false
            };
            return upgraded ? 2 : 1;
        }
    }

    public enum CampChoice { None, Front, Back, Guard, Assault, Spur, Incense, Hourglass }

    [Serializable]
    public struct CampKit
    {
        public CampChoice Talent, Ultimate, Tool;
        public int Cost => (Talent == 0 ? 0 : 1) + (Ultimate == 0 ? 0 : 1) + (Tool == 0 ? 0 : 2);
        public const int Capacity = 3;
        public bool Valid => Cost <= Capacity &&
            Talent is 0 or CampChoice.Front or CampChoice.Back &&
            Ultimate is 0 or CampChoice.Guard or CampChoice.Assault &&
            Tool is 0 or CampChoice.Spur or CampChoice.Incense or CampChoice.Hourglass;

        internal UnitDefinition Customize(UnitDefinition hero)
        {
            if (Talent == 0 && Ultimate == 0) return hero;
            int hp = Ultimate == CampChoice.Guard ? 22 : Ultimate == CampChoice.Assault ? 16 : 20;
            int attack = Ultimate == CampChoice.Guard ? 3 : Ultimate == CampChoice.Assault ? 6 : 5;
            BoardRow? row = Talent == CampChoice.Front ? BoardRow.Front :
                Talent == CampChoice.Back ? BoardRow.Back : (BoardRow?)null;
            var spirit = new UnitDefinition("objet-anime", "Objet animé", Race.None, Element.None,
                row.HasValue ? hp * 9 / 10 : hp, attack, 4, preferredRow: row);
            var link = new SkillDefinition("Lien d’essence", hero.Ultimate.Trigger, hero.Ultimate.Targeting,
                new[] { SkillEffect.Summon(spirit) }, hero.Ultimate.ManaCost);
            return new UnitDefinition(hero.Id, hero.Name, hero.Race, hero.Element, hero.MaxHealth, hero.Attack,
                hero.Speed, hero.Armor, hero.MaxMana, hero.StartingMana, hero.CritChancePercent,
                hero.Offensive, hero.Defensive, link, hero.ManaPerAttack, hero.ManaPerHitTaken,
                hero.PreferredRow, hero.Periodic, hero.OnDeath, hero.Stars, hero.Awakening);
        }
    }

    public readonly struct HeroTreeOption
    {
        public readonly int Option;
        public readonly string Name;
        public readonly string Description;

        public HeroTreeOption(int option, string name, string description)
        {
            Option = option;
            Name = name;
            Description = description;
        }
    }

    public readonly struct HeroTreeTier
    {
        public readonly int Tier;
        public readonly string Title;
        public readonly string BaseSummary;
        public readonly HeroTreeOption First;
        public readonly HeroTreeOption Second;
        public int Cost => HeroTree.Cost(Tier);

        public HeroTreeTier(int tier, string title, string baseSummary, HeroTreeOption first, HeroTreeOption second)
        {
            Tier = tier;
            Title = title;
            BaseSummary = baseSummary;
            First = first;
            Second = second;
        }

        public HeroTreeOption GetOption(int option) => option == 1 ? First : Second;
    }

    /// <summary>Catalogue des 4 paliers de choix exclusifs d'Auron (#130), partagé par le moteur, l'UI et les tests.</summary>
    public static class HeroTreeCatalog
    {
        public static readonly HeroTreeTier[] Tiers =
        {
            new HeroTreeTier(
                1, "Élément", "Céleste",
                new HeroTreeOption(1, "Flamme", "Auron devient Flamme (Aurore, Brasier, Vapeurs, Fonte) et démarre avec +25 mana."),
                new HeroTreeOption(2, "Néant", "Auron devient Néant (Éclipse, Gouffre, Corruption) et compte pour la famille Néant.")),
            new HeroTreeTier(
                2, "Lances", "Mêlée (6 ATQ)",
                new HeroTreeOption(1, "Lances de portée", "Rang arrière · vise l’arrière en priorité (+4 dégâts, +2 avec Néant)."),
                new HeroTreeOption(2, "Lances de braise", "Ses lances posent Brûlure 1 pendant 2 actions en mêlée (−1 ATQ).")),
            new HeroTreeTier(
                3, "Garde", "Garde du Faucon",
                new HeroTreeOption(1, "Rempart du Domaine", "Son Défensif protège ses voisins (14 bouclier) et provoque 20 tics."),
                new HeroTreeOption(2, "Élan tactique", "Démarre chaque combat à +15 mana, mais son Défensif tombe à 10 bouclier.")),
            new HeroTreeTier(
                4, "Ultime", "Essence partagée",
                new HeroTreeOption(1, "Jugement en ligne", "Ultime sur une colonne : 14 dégâts et Marque (2 actions), sans soin."),
                new HeroTreeOption(2, "Lien d’essence", "Ultime : 6 dégâts en mêlée et invoque un Objet animé (18 PV, 4 ATQ)."))
        };

        public static string Summary(HeroTree tree)
        {
            if (tree.Unlocked == 0) return "0/4 paliers";
            var active = new System.Collections.Generic.List<string>(HeroTree.TierCount);
            foreach (var tier in Tiers)
            {
                int choice = tree.Choice(tier.Tier);
                if (choice is 1 or 2) active.Add(tier.GetOption(choice).Name);
            }
            string detail = active.Count > 0 ? string.Join(" · ", active) : "Base";
            return $"{tree.Unlocked}/4 paliers · {detail}";
        }
    }

    public sealed partial class RunEngine
    {
        // Les données et les textes conservent la race. Seule la copie de combat est neutre.
        // Un choix par palier. Les apports de mana de Flamme et d’Élan se cumulent.
        private static UnitDefinition HeroDefinition(UnitDefinition u, HeroTree tree)
        {
            if (u == null || u.Race == Race.None && tree.ActiveCount == 0) return u;

            var element = tree.Choice1 switch
            {
                1 => Element.Flame,
                2 => Element.Void,
                _ => u.Element
            };

            int attack = u.Attack;
            var preferredRow = u.PreferredRow;
            var offensive = u.Offensive;
            if (tree.Choice2 == 1)
            {
                preferredRow = BoardRow.Back;
                // Le bonus réduit avec Néant compense la synergie observée sur les builds complets (#131).
                offensive = new SkillDefinition("Lances de portée", SkillTrigger.EveryTurn,
                    TargetRule.EnemyBackRowFirst, new[] { SkillEffect.Damage(100, tree.Choice1 == 2 ? 2 : 4) });
            }
            else if (tree.Choice2 == 2)
            {
                attack = Math.Max(1, u.Attack - 1);
                offensive = new SkillDefinition("Lances de braise", SkillTrigger.EveryTurn,
                    TargetRule.EnemyMelee, new[] { SkillEffect.Damage(100), SkillEffect.Lasting(EffectKind.Burn, 1, 2) });
            }

            int startingMana = Math.Min(u.MaxMana, u.StartingMana + (tree.Choice1 == 1 ? 25 : 0));
            var defensive = u.Defensive;
            if (tree.Choice3 == 1)
            {
                defensive = new SkillDefinition("Rempart du Domaine", SkillTrigger.SelfHealthAtOrBelow,
                    TargetRule.SelfAndAdjacentAllies,
                    new[] { SkillEffect.Shield(0, 14), SkillEffect.Taunt(20, EffectScope.Self) },
                    manaCost: 20, thresholdNumerator: 1, thresholdDenominator: 2);
            }
            else if (tree.Choice3 == 2)
            {
                startingMana = Math.Min(u.MaxMana, startingMana + 15);
                defensive = new SkillDefinition("Garde légère", SkillTrigger.SelfHealthAtOrBelow,
                    TargetRule.Self, new[] { SkillEffect.Shield(0, 10) },
                    manaCost: 20, thresholdNumerator: 1, thresholdDenominator: 2);
            }

            var ultimate = u.Ultimate;
            if (tree.Choice4 == 1)
            {
                ultimate = new SkillDefinition("Jugement en ligne", SkillTrigger.ManaFull,
                    TargetRule.EnemyColumn,
                    new[] { SkillEffect.Damage(0, 14), SkillEffect.Lasting(EffectKind.Mark, 25, 2) });
            }
            else if (tree.Choice4 == 2)
            {
                var construct = new UnitDefinition("objet-anime", "Objet animé", Race.None, Element.None,
                    18, 4, 4, armor: 1, preferredRow: BoardRow.Front);
                ultimate = new SkillDefinition("Lien d’essence", SkillTrigger.ManaFull,
                    TargetRule.EnemyMelee,
                    new[] { SkillEffect.Damage(0, 6), SkillEffect.Summon(construct) });
            }

            return new UnitDefinition(u.Id, u.Name, Race.None, element,
                u.MaxHealth, attack, u.Speed, u.Armor, u.MaxMana, startingMana,
                u.CritChancePercent, offensive, defensive, ultimate, u.ManaPerAttack, u.ManaPerHitTaken,
                preferredRow, u.Periodic, u.OnDeath, u.Stars, u.Awakening, u.PhaseTwo, u.PhaseThreshold);
        }

        public static void ApplyTree(RunState state, int seat, HeroTree tree)
        {
            var player = state.Players[seat];
            if (!tree.Valid || state.Round != 1 || player.Tree.HealthBonus != 0 || player.Ready)
                throw new InvalidOperationException("Préparation invalide.");
            player.Tree = tree;
            if (tree.Choice2 == 1)
            {
                var hero = player.Units.Find(u => u.Hero && u.Id == "auron");
                if (hero != null && !hero.OnBench && hero.Row == BoardRow.Front &&
                    !player.Units.Any(u => !u.OnBench && u.Row == BoardRow.Back && u.Column == hero.Column))
                    hero.Row = BoardRow.Back;
            }
        }

        public bool PrepareCamp(RunState state, CampKit kit, int index = 0)
        {
            if (!kit.Valid || state.Round != 1 || state.Phase != RunPhase.Preparation ||
                index < 0 || index >= state.Players.Length) return false;
            var player = state.Players[index];
            var hero = player.Units.Find(u => u.Hero && u.Id == "auron");
            if (hero == null || player.Camp.Cost != 0 || player.Ready) return false;
            if (kit.Tool != 0)
            {
                if (player.Lueurs < 1 || hero.Items.Exists(x => x.Definition.Slot == ItemSlot.Weapon)) return false;
                string id = kit.Tool == CampChoice.Spur ? "eperon" : kit.Tool == CampChoice.Incense ? "encensoir" : "sablier";
                hero.Items.Add(NewItem(state, id));
                player.Lueurs -= 1;
            }
            player.Camp = kit;
            return true;
        }
    }
}
