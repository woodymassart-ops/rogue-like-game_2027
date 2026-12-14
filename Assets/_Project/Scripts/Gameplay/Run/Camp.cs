using System;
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
                CampPlace.Tent => profile.Owns(CampChoice.Front) || profile.Owns(CampChoice.Back),
                CampPlace.Chapel => profile.Owns(CampChoice.Guard) || profile.Owns(CampChoice.Assault),
                CampPlace.Fire => profile.Unlocked.Count > 0,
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
