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

    public sealed partial class RunEngine
    {
        // Les données et les textes conservent la race. Seule la copie de combat est neutre.
        private static UnitDefinition HeroDefinition(UnitDefinition u, HeroTree tree)
        {
            if (u == null || u.Race == Race.None && tree.Refund == 0) return u;
            var attack = u.Offensive;
            if (tree.Blade == 4 && attack != null)
                attack = attack.With(effects: attack.Effects.Concat(new[] { SkillEffect.Lasting(EffectKind.Burn, 1, 2) }));
            return new UnitDefinition(u.Id, u.Name, Race.None, u.Element,
                u.MaxHealth + (tree.Guard >= 1 ? 5 : 0) + (tree.Guard >= 3 ? 8 : 0),
                u.Attack + (tree.Blade >= 1 ? 1 : 0) + (tree.Blade >= 3 ? 1 : 0),
                u.Speed, u.Armor + (tree.Guard >= 2 ? 1 : 0), u.MaxMana,
                Math.Min(u.MaxMana, u.StartingMana + (tree.Veil >= 2 ? 10 : 0)),
                Math.Min(100, u.CritChancePercent + (tree.Blade >= 2 ? 5 : 0)),
                attack, u.Defensive, u.Ultimate, u.ManaPerAttack, u.ManaPerHitTaken,
                u.PreferredRow, u.Periodic, u.OnDeath, u.Stars, u.Awakening, u.PhaseTwo, u.PhaseThreshold);
        }

        public static void ApplyTree(RunState state, int seat, HeroTree tree)
        {
            var player = state.Players[seat];
            if (!tree.Valid || state.Round != 1 || player.Tree.Refund != 0 || player.Ready)
                throw new InvalidOperationException("Préparation invalide.");
            player.Tree = tree;
            if (tree.Veil >= 1) player.Lueurs++;
            if (tree.Veil >= 3) player.FreeRoll = true;
            if (tree.Veil == 4) player.Lueurs += 2;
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
