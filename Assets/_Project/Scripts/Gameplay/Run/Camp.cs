using System;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.Gameplay.Run
{
    // Circuit horaire depuis la grille.
    public enum CampPlace { Gate, Chapel, Tent, Fire, Workshop, Bestiary }

    public readonly struct DomainUpgrade
    {
        public readonly CampChoice Choice;
        public readonly CampPlace Place;
        public readonly string Title;
        public readonly string Summary;

        public DomainUpgrade(CampChoice choice, CampPlace place, string title, string summary)
        {
            Choice = choice;
            Place = place;
            Title = title;
            Summary = summary;
        }
    }

    public static class CampHub
    {
        // #157 : les 7 améliorations du Domaine débloquent des options de variété (+1 % PV chacune, plafond +15 %).
        public static readonly DomainUpgrade[] Upgrades =
        {
            new DomainUpgrade(CampChoice.Front, CampPlace.Tent, "Relance d’ouverture",
                "+1 relance gratuite au round 1 (+1 % PV)."),
            new DomainUpgrade(CampChoice.Back, CampPlace.Tent, "Recrue d’avant-garde",
                "1re recrue commune (coût 1) offerte au round 1 (+1 % PV)."),
            new DomainUpgrade(CampChoice.Guard, CampPlace.Chapel, "Foyer béni",
                "+2 reliques en réserve et relance gratuite en salle Repos (+1 % PV)."),
            new DomainUpgrade(CampChoice.Assault, CampPlace.Chapel, "Souffle d’acte",
                "+1 relance gratuite au début des actes II et III (+1 % PV)."),
            new DomainUpgrade(CampChoice.Spur, CampPlace.Workshop, "Remise d’artisan",
                "+2 objets moteurs en réserve et −1 lueur sur les objets du Marchand (+1 % PV)."),
            new DomainUpgrade(CampChoice.Incense, CampPlace.Workshop, "Fil d’Ariane",
                "Relance gratuite après chaque Mystère (+1 % PV)."),
            new DomainUpgrade(CampChoice.Hourglass, CampPlace.Workshop, "Cadran d’avant-poste",
                "−1 lueur sur le premier agrandissement au round 1 (+1 % PV).")
        };

        public static DomainUpgrade[] UpgradesAt(CampPlace place) =>
            Upgrades.Where(u => u.Place == place).ToArray();

        public static int AffordableCount(CampProfile profile, CampPlace place)
        {
            if (profile == null) return 0;
            int count = 0;
            if (place == CampPlace.Tent && profile.Tree.Unlocked < HeroTree.TierCount &&
                profile.Archives >= HeroTree.Cost(profile.Tree.Unlocked + 1))
                count++;
            foreach (var upgrade in Upgrades)
            {
                if (upgrade.Place != place || profile.Owns(upgrade.Choice)) continue;
                int price = profile.Price(upgrade.Choice);
                if (price >= 0 && profile.Archives >= price) count++;
            }
            return count;
        }

        public static bool CanBuyAt(CampProfile profile, CampPlace place) => AffordableCount(profile, place) > 0;

        public static CampPlace Step(CampPlace place, bool forward)
        {
            const int count = (int)CampPlace.Bestiary + 1;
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

    /// <summary>Identifiants stables de profil et de réseau. Le zéro conserve Auron.</summary>
    public static class Heroes
    {
        public const int Count = 7;
        private static readonly string[] Ids = { "auron", "dagslys", "peikko", "dorchadas", "fab", "lysanne", "yunnah" };
        public static string Id(int index) => Ids[index];
        public static int Index(string id) => Array.IndexOf(Ids, id);
        public static string Name(int index) => index == 0 ? "Aurun" : index == 5 ? "Sœur Lysanne" : char.ToUpperInvariant(Id(index)[0]) + Id(index).Substring(1);
        public static int Runs(int index) => (index == 4 ? 0 : index > 4 ? index - 1 : index) * 2;
        public static int Archives(int index) => Runs(index) * 4;
    }

    public static class HeroTreeCatalog
    {
        public static readonly HeroTreeTier[] Tiers =
        {
            new HeroTreeTier(
                1, "Élément", "Céleste",
                new HeroTreeOption(1, "Flamme", "Aurun devient Flamme (Aurore, Brasier, Vapeurs, Fonte) et démarre avec +25 mana."),
                new HeroTreeOption(2, "Néant", "Aurun devient Néant (Éclipse, Gouffre, Corruption) et compte pour la famille Néant.")),
            new HeroTreeTier(
                2, "Lances", "Mêlée (6 ATQ)",
                new HeroTreeOption(1, "Lances de portée", "Rang arrière · vise l’arrière en priorité (+4 dégâts, +2 avec Néant)."),
                new HeroTreeOption(2, "Lances de braise", "Ses lances posent Brûlure 1 pendant 2 actions en mêlée (−1 ATQ).")),
            new HeroTreeTier(
                3, "Garde", "Garde du Faucon",
                new HeroTreeOption(1, "Rempart du Domaine", "Son Spécial protège ses voisins (14 bouclier) et provoque 20 instants."),
                new HeroTreeOption(2, "Élan tactique", "Démarre chaque combat à +15 mana, mais son Spécial tombe à 10 bouclier.")),
            new HeroTreeTier(
                4, "Ultime", "Essence partagée",
                new HeroTreeOption(1, "Jugement en ligne", "Ultime en ligne, 14 dégâts et Marque (2 actions), sans soin."),
                new HeroTreeOption(2, "Lien d’essence", "Ultime : 6 dégâts en mêlée et invoque un Objet animé (18 PV, 4 ATQ)."))
        };

        private static HeroTreeTier Tier(int rank, string title, string basis, string a, string first, string b, string second) =>
            new HeroTreeTier(rank, title, basis, new HeroTreeOption(1, a, first), new HeroTreeOption(2, b, second));

        private static readonly HeroTreeTier[][] Trees =
        {
            Tiers,
            new[]
            {
                Tier(1, "Lumière", "Marque 10 %", "Œil solaire", "Marque 25 % pendant 2 actions.", "Rayon vital", "Chaque trait rend 2 PV à Dagslys."),
                Tier(2, "Chasse", "À distance", "Arc tendu", "Chaque trait retire 3 mana et frappe à +1 ATQ.", "Traque", "Vise le plus fragile à l’arrière."),
                Tier(3, "Prière", "Soin ciblé", "Secours", "À chaque trait, soigne les voisins de 1 PV.", "Ferveur", "Chaque trait rend 5 mana à Dagslys."),
                Tier(4, "Aube", "Soin collectif", "Aube radieuse", "Rend 14 PV à chaque allié.", "Chasse solaire", "16 dégâts en ligne et 12 PV pour Dagslys.")
            },
            new[]
            {
                Tier(1, "Munitions", "Poison 1", "Venin", "La tourelle inflige Poison 2 pendant 2 actions.", "Feu liquide", "Peikko passe à Flamme. La tourelle inflige Brûlure 2 pendant 2 actions."),
                Tier(2, "Canon", "Tir à distance", "Longue portée", "La tourelle vise l’ennemi le plus fragile à l’arrière.", "Tir rapide", "La vitesse de la tourelle passe de 4 à 6."),
                Tier(3, "Châssis", "12 PV", "Blindage", "Chaque tourelle gagne 10 PV et 1 armure.", "Surcharge", "Chaque tourelle gagne 2 d’attaque."),
                Tier(4, "Ultime", "Tir de soutien", "Poste double", "Inflige 16 dégâts et déploie jusqu’à 2 tourelles au total.", "Obus explosif", "Inflige 16 dégâts à la cible et ses voisins et applique la munition de la tourelle.")
            },
            new[]
            {
                Tier(1, "Ombre", "Néant", "Lame fine", "Marque la proie pour 2 actions (10 %).", "Guet", "Chaque coup donne 2 bouclier aux voisins."),
                Tier(2, "Traque", "Cible fragile", "Frappe vive", "Chaque attaque vole 2 mana.", "Infiltration", "Vise le plus fragile à l’arrière."),
                Tier(3, "Silence", "Annule un Ultime", "Cape", "Chaque attaque donne 2 bouclier à Dorchadas.", "Entrave", "Chaque coup retire 4 mana."),
                Tier(4, "Voile", "Vide le mana", "Coup de grâce", "24 dégâts à la cible la plus faible.", "Larcin", "14 dégâts et vol de 20 mana à la cible la plus chargée.")
            },
            new[]
            {
                Tier(1, "Lion", "Griffe", "Croc", "Chaque griffe rend 2 PV à Fab.", "Crinière", "Chaque griffe protège les voisins (2 bouclier)."),
                Tier(2, "Charge", "Mêlée", "Défi", "Marque 10 % pendant 2 actions.", "Poursuite", "Vise le plus faible."),
                Tier(3, "Garde", "12 bouclier", "Égide", "Son Spécial donne 6 bouclier aux voisins.", "Défi du lion", "Son Spécial provoque pendant 20 instants."),
                Tier(4, "Cri", "10 à l’avant", "Rugissement royal", "11 bouclier à l’avant.", "Meute", "8 bouclier à tous.")
            },
            new[]
            {
                Tier(1, "Foi", "Trait sacré", "Zèle", "Chaque trait retire 3 mana.", "Vœu", "Chaque trait soigne les voisins de 1 PV."),
                Tier(2, "Rite", "À distance", "Pénitence", "Chaque trait donne 2 bouclier à Lysanne.", "Sentence", "Vise l’ennemi le plus chargé en mana."),
                Tier(3, "Ordre", "Résurrection", "Veille", "Chaque trait rend 1 PV à Lysanne.", "Prière", "Chaque trait donne 3 mana aux voisins."),
                Tier(4, "Abri", "7 à tous", "Basilique", "10 bouclier à tous.", "Procession", "16 bouclier à l’avant.")
            },
            new[]
            {
                Tier(1, "Eau", "Écume", "Lame", "Chaque coup vole 2 mana.", "Brume", "Chaque coup protège les voisins (2 bouclier)."),
                Tier(2, "Courant", "À distance", "Sillage", "Ralentit de 15 % pendant 2 actions.", "Ressac", "Vise en priorité le rang arrière."),
                Tier(3, "Port", "Brume saline", "Ancre", "Sa Brume lui rend aussi 10 PV.", "Vent", "Brume saline protège aussi les voisins."),
                Tier(4, "Marée", "Un esprit", "Déferlante", "Déplace les ennemis d’une ligne d’une case et invoque un esprit.", "Jumelles", "Déplace une cible et invoque deux esprits.")
            }
        };

        public static HeroTreeTier[] For(int hero) => Trees[hero];

        public static string TalentFamily(string id, int choice) => choice switch
        {
            1 => id switch
            {
                "peikko" => "atelier",
                "auron" or "lysanne" or "dorchadas" => "labyrinthe",
                _ => "ordre"
            },
            2 => id switch
            {
                "fab" => "labyrinthe",
                "dorchadas" => "atelier",
                "yunnah" => "chope", // #171 : base Reflets, le port en renfort
                _ => "prismatiques"
            },
            _ => null
        };

        public static string Summary(HeroTree tree)
        {
            if (tree.Unlocked == 0) return "0/4 paliers";
            var active = new System.Collections.Generic.List<string>(HeroTree.TierCount);
            foreach (var tier in For(tree.Hero))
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
        // Peikko conserve sa race pour la synergie gobeline.
        // Un choix par palier. Les apports de mana de Flamme et d’Élan se cumulent.
        public static UnitDefinition HeroDefinition(UnitDefinition u, HeroTree tree, int level = 1)
        {
            if (u == null) return null;
            if (u.Id is "fab" or "lysanne" or "yunnah") return Guardian(u, tree);
            if (u.Id == "peikko") return Engineer(u, tree);
            if (u.Id is "dagslys" or "dorchadas") return Companion(u, tree);
            if (u.Id != "auron" && u.Race == Race.None && tree.ActiveCount == 0) return u;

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
            if (level > 1 && u.Id == "auron" && tree.Choice4 == 0 && ultimate?.Effects.Count == 2 &&
                ultimate.Effects[0].Kind == EffectKind.Damage && ultimate.Effects[1].Kind == EffectKind.Heal)
            {
                int bonus = 2 * (level - 1);
                var hit = ultimate.Effects[0];
                var heal = ultimate.Effects[1];
                ultimate = ultimate.With(effects: new[] { SkillEffect.Damage(hit.Percent, hit.Flat + bonus, hit.Scope),
                    SkillEffect.Heal(heal.Percent, heal.Flat + bonus, heal.Scope) });
            }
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
                preferredRow, u.Periodic, u.OnDeath, u.Stars, u.Awakening, u.PhaseTwo, u.PhaseThreshold, principal: true,
                talentFamily: HeroTreeCatalog.TalentFamily(u.Id, tree.Choice3));
        }

        private static UnitDefinition Guardian(UnitDefinition u, HeroTree tree)
        {
            int bonus = u.Principal ? 0 : u.Id switch { "fab" => 21, "lysanne" => 36, _ => 30 };
            int hp = u.MaxHealth + bonus;
            int armor = u.Armor;
            int mana = u.StartingMana;
            var defense = u.Defensive;
            if (tree.Choice3 == 1 && u.Id != "lysanne")
                defense = defense.With(effects: defense.Effects.Concat(new[] { u.Id == "fab"
                    ? SkillEffect.Shield(0, 6, EffectScope.AdjacentAllies) : SkillEffect.Heal(0, 10, EffectScope.Self) }));
            if (tree.Choice3 == 2)
            {
                if (u.Id == "fab")
                    defense = defense.With(effects: defense.Effects.Concat(new[] { SkillEffect.Taunt(20, EffectScope.Self) }));
                else if (u.Id == "yunnah") defense = defense.With(targeting: TargetRule.SelfAndAdjacentAllies);
            }
            var attack = u.Attack + (!u.Principal && u.Id == "yunnah" ? 2 : 0);
            var basic = u.Offensive;
            if (tree.Choice1 != 0)
            {
                var effect = tree.Choice1 == 2
                    ? (u.Id == "lysanne" ? SkillEffect.Heal(0, 1, EffectScope.AdjacentAllies)
                        : SkillEffect.Shield(0, 2, EffectScope.AdjacentAllies))
                    : u.Id switch
                    {
                        "fab" => SkillEffect.Heal(0, 2, EffectScope.Self),
                        "lysanne" => SkillEffect.ManaDrain(3),
                        _ => SkillEffect.ManaSteal(2)
                    };
                basic = basic.With(effects: basic.Effects.Concat(new[] { effect }));
            }
            if (tree.Choice2 == 1)
            {
                var extra = u.Id switch
                {
                    "fab" => SkillEffect.Lasting(EffectKind.Mark, 10, 2),
                    "lysanne" => SkillEffect.Shield(0, 2, EffectScope.Self),
                    _ => SkillEffect.Lasting(EffectKind.Slow, 15, 2)
                };
                basic = basic.With(effects: basic.Effects.Concat(new[] { extra }));
            }
            if (tree.Choice2 == 2)
                basic = basic.With(targeting: u.Id switch
                {
                    "fab" => TargetRule.EnemyLowestHealth,
                    "lysanne" => TargetRule.EnemyHighestMana,
                    _ => TargetRule.EnemyBackRowFirst
                });
            if (u.Id == "lysanne" && tree.Choice3 != 0)
                basic = basic.With(effects: basic.Effects.Concat(new[] { tree.Choice3 == 1
                    ? SkillEffect.Heal(0, 1, EffectScope.Self) : SkillEffect.ManaGain(3, EffectScope.AdjacentAllies) }));
            var ult = u.Ultimate;
            if (tree.Choice4 != 0)
            {
                bool first = tree.Choice4 == 1;
                string name = HeroTreeCatalog.For(Heroes.Index(u.Id))[3].GetOption(tree.Choice4).Name;
                if (u.Id == "yunnah")
                    ult = new SkillDefinition(name, SkillTrigger.ManaFull, first ? TargetRule.EnemyColumn : TargetRule.EnemyRanged,
                        new[] { SkillEffect.SwapRows(), SkillEffect.Summon(ult.Effects.First(e => e.Kind == EffectKind.Summon).SummonUnit, first ? 1 : 2) });
                else
                {
                    bool lion = u.Id == "fab";
                    int shield = lion ? (first ? 11 : 8) : (first ? 10 : 16);
                    ult = new SkillDefinition(name, SkillTrigger.ManaFull, lion == first ? TargetRule.AllyFrontRow : TargetRule.AllyAll,
                        new[] { SkillEffect.Shield(0, shield) });
                }
            }
            return new UnitDefinition(u.Id, u.Name, Race.None, u.Element, hp, attack, u.Speed, armor,
                u.MaxMana, Math.Min(mana, u.MaxMana), u.CritChancePercent, basic, defense, ult, u.ManaPerAttack,
                u.ManaPerHitTaken, u.PreferredRow, principal: true,
                talentFamily: HeroTreeCatalog.TalentFamily(u.Id, tree.Choice3));
        }

        private static UnitDefinition Engineer(UnitDefinition u, HeroTree tree)
        {
            bool fire = tree.Choice1 == 2;
            bool armored = tree.Choice3 == 1;
            var ammo = SkillEffect.Lasting(fire ? EffectKind.Burn : EffectKind.Poison, tree.Choice1 == 0 ? 1 : 2, 2);
            var shot = new SkillDefinition(fire ? "Jet de flammes" : "Dard toxique", SkillTrigger.EveryTurn,
                tree.Choice2 == 1 ? TargetRule.EnemyBackRowLowestHealth : TargetRule.EnemyRanged,
                new[] { SkillEffect.Damage(100), ammo });
            var turret = new UnitDefinition(fire ? "tourelle-feu" : "tourelle-poison",
                fire ? "Tourelle de feu" : "Tourelle à venin", Race.None, fire ? Element.Flame : Element.Poison,
                armored ? 22 : 12, tree.Choice3 == 2 ? 4 : 2, tree.Choice2 == 2 ? 6 : 4, armored ? 1 : 0,
                offensive: shot, preferredRow: BoardRow.Back);
            var deploy = new SkillDefinition("Boulon et déploiement", SkillTrigger.EveryTurn, TargetRule.EnemyRanged,
                new[] { SkillEffect.Damage(100), SkillEffect.Summon(turret) });
            var ultimate = tree.Choice4 switch
            {
                1 => new SkillDefinition("Poste double", SkillTrigger.ManaFull, TargetRule.EnemyRanged,
                    new[] { SkillEffect.Damage(0, 16), SkillEffect.Summon(turret, 2) }),
                2 => new SkillDefinition("Obus explosif", SkillTrigger.ManaFull, TargetRule.EnemySplash,
                    new[] { SkillEffect.Damage(0, 16), ammo }),
                _ => new SkillDefinition("Tir de soutien", SkillTrigger.ManaFull, TargetRule.EnemyRanged,
                    new[] { SkillEffect.Damage(0, 16), ammo })
            };
            return new UnitDefinition(u.Id, u.Name, u.Race, fire ? Element.Flame : Element.Poison,
                u.MaxHealth + (u.Principal ? 0 : 35), u.Attack, u.Speed, u.Armor, u.MaxMana, u.StartingMana,
                u.CritChancePercent, deploy, u.Defensive, ultimate, u.ManaPerAttack, u.ManaPerHitTaken,
                BoardRow.Back, principal: true, talentFamily: HeroTreeCatalog.TalentFamily(u.Id, tree.Choice3));
        }

        private static UnitDefinition Companion(UnitDefinition u, HeroTree tree)
        {
            bool hunter = u.Id == "dagslys";
            int attack = u.Attack;
            int health = u.MaxHealth;
            if (!u.Principal)
            {
                if (hunter) attack += 2;
                health += hunter ? 24 : 30;
            }
            int mana = u.StartingMana;
            var element = u.Element;
            var ultimate = u.Ultimate;
            var target = TargetRule.EnemyRanged;
            var effects = new System.Collections.Generic.List<SkillEffect> { SkillEffect.Damage(100) };
            if (hunter)
            {
                effects.Add(SkillEffect.Lasting(EffectKind.Mark, tree.Choice1 == 1 ? 25 : 10, 2));
                if (tree.Choice1 == 2) effects.Add(SkillEffect.Heal(0, 2, EffectScope.Self));
                if (tree.Choice3 == 1) effects.Add(SkillEffect.Heal(0, 1, EffectScope.AdjacentAllies));
                if (tree.Choice3 == 2) effects.Add(SkillEffect.ManaGain(5, EffectScope.Self));
                if (tree.Choice4 == 1) ultimate = new SkillDefinition("Aube radieuse", SkillTrigger.ManaFull,
                    TargetRule.AllyAll, new[] { SkillEffect.Heal(0, 14) });
                if (tree.Choice4 == 2) ultimate = new SkillDefinition("Chasse solaire", SkillTrigger.ManaFull,
                    TargetRule.EnemyColumn, new[] { SkillEffect.Damage(0, 16), SkillEffect.Heal(0, 12, EffectScope.Self) });
            }
            else
            {
                target = TargetRule.EnemyLowestHealth;
                if (tree.Choice1 == 1) effects.Add(SkillEffect.Lasting(EffectKind.Mark, 10, 2));
                if (tree.Choice1 == 2) effects.Add(SkillEffect.Shield(0, 2, EffectScope.AdjacentAllies));
                if (tree.Choice3 == 1) effects.Add(SkillEffect.Shield(0, 2, EffectScope.Self));
                if (tree.Choice3 == 2) effects.Add(SkillEffect.ManaDrain(4));
                if (tree.Choice4 == 1) ultimate = new SkillDefinition("Coup de grâce", SkillTrigger.ManaFull,
                    TargetRule.EnemyLowestHealth, new[] { SkillEffect.Damage(0, 24) });
                if (tree.Choice4 == 2) ultimate = new SkillDefinition("Larcin", SkillTrigger.ManaFull,
                    TargetRule.EnemyHighestMana, new[] { SkillEffect.Damage(0, 14), SkillEffect.ManaSteal(20) });
            }
            if (tree.Choice2 == 1)
            {
                if (hunter) attack++;
                effects.Add(hunter ? SkillEffect.ManaDrain(3) : SkillEffect.ManaSteal(2));
            }
            if (tree.Choice2 == 2) target = TargetRule.EnemyBackRowLowestHealth;
            var offensive = new SkillDefinition(hunter ? "Trait solaire" : "Embuscade",
                SkillTrigger.EveryTurn, target, effects.ToArray());
            return new UnitDefinition(u.Id, u.Name, Race.None, element, health, attack, u.Speed, u.Armor,
                u.MaxMana, Math.Min(mana, u.MaxMana), u.CritChancePercent, offensive, u.Defensive, ultimate,
                u.ManaPerAttack, u.ManaPerHitTaken, BoardRow.Back, principal: true,
                talentFamily: HeroTreeCatalog.TalentFamily(u.Id, tree.Choice3));
        }

        public static void ApplyTree(RunState state, int seat, HeroTree tree)
        {
            var player = state.Players[seat];
            if (!tree.Valid || state.Round != 1 || player.Tree.HealthBonus != 0 || player.Tree.DomainMask != 0 || player.Ready)
                throw new InvalidOperationException("Préparation invalide.");
            var principal = player.Units.Find(u => u.Hero);
            int index = Heroes.Index(principal?.Id);
            if (index >= 0 && tree.Hero != index)
                throw new InvalidOperationException("Cet arbre appartient à un autre héros.");
            player.Tree = tree;
            if (tree.HasDomain(CampChoice.Front))
                player.FreeRoll = true;
            if (tree.HasDomain(CampChoice.Hourglass) && player.Rank == 1 && player.UpgradeCost > RunPlan.Ranks[1].floor)
                player.UpgradeCost--;
            if (tree.Hero == 0 ? tree.Choice2 == 1 : tree.Hero != 4)
            {
                var hero = principal;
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
            var hero = player.Units.Find(u => u.Hero);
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
