using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.UI
{
    public sealed class SoloRun
    {
        private readonly RunEngine _engine;
        private readonly Func<int, IEnumerable<RunEnemy>> _wave;
        public RunState State { get; }
        public PlayerState Player => State.Players[0];
        public CombatResult Combat { get; private set; }
        public int VeilLost { get; private set; }
        public int Income { get; private set; }

        public SoloRun(RunEngine engine, ulong seed, Func<int, IEnumerable<RunEnemy>> wave)
        {
            _engine = engine;
            _wave = wave;
            State = engine.Create(seed);
        }

        public int Sale(RunUnit unit) => _engine.SellValue(unit);
        public CommandResult Send(Command command)
        {
            var result = _engine.Apply(State, command);
            if (result.Success && State.Phase == RunPhase.Combat)
                Combat = CombatSimulator.Run(_engine.BuildCombatSetup(State, _wave(State.Round)));
            return result;
        }

        public CommandResult Finish()
        {
            int before = Player.Lueurs, veil = State.Veil;
            var result = _engine.ApplyCombatResult(State, Combat);
            if (result.Success)
            {
                Income = Player.Lueurs - before;
                VeilLost = veil - State.Veil;
            }
            return result;
        }
    }

    public static class PrototypeText
    {
        public static string Initials(string name)
        {
            var words = name.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            return words.Length > 1 ? $"{words[0][0]}{words[1][0]}".ToUpperInvariant()
                : name.Substring(0, Math.Min(2, name.Length)).ToUpperInvariant();
        }

        public static string ElementName(Element element) => element switch
        {
            Element.Earth => "Terre", Element.Void => "Néant", Element.Celestial => "Céleste",
            Element.Abyssal => "Abyssal", Element.Flame => "Flamme", Element.Nature => "Nature", _ => "Neutre"
        };

        public static string Offer(Race race, Element element, int cost)
        {
            string people = race switch
            {
                Race.Dwarf => "Nain", Race.Human => "Humain", Race.Giant => "Géant",
                Race.Goblin => "Gobelin", Race.Hobgoblin => "Hobgobelin", _ => race.ToString()
            };
            string rarity = cost switch { 1 => "Commune", 2 => "Peu commune", _ => "Rare" };
            return $"{people} · {ElementName(element)}\n{rarity}";
        }
    }
}
