using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.UI
{
    public enum Step { Buy, Place, Ready }
    public enum Lesson { Off, Buy, Place, Ranks, Preview, Ready, Timeline, Result }

    public static class Preparation
    {
        public static Step Guide(int bench, int deployed, bool selectedBench, int capacity) =>
            bench > 0 && deployed < capacity && (selectedBench || deployed == 0) ? Step.Place :
            deployed > 0 ? Step.Ready : Step.Buy;

        public static CommandError Purchase(int funds, int cost, int bench, int copies) =>
            funds < cost ? CommandError.Funds :
            bench >= RunEngine.BenchSize && copies < 2 ? CommandError.BenchFull : CommandError.None;

        public static CommandError Refresh(int funds, bool locked) =>
            funds < 1 ? CommandError.Funds : locked ? CommandError.AllLocked : CommandError.None;

        public static CommandError Upgrade(int funds, int cost, int rank, int maxRank = 5) =>
            rank >= maxRank ? CommandError.MaxRank : funds < cost ? CommandError.Funds : CommandError.None;

        public static Lesson Advance(Lesson current, Step step, bool inspectAlly = false, bool inspectEnemy = false)
        {
            if (current == Lesson.Off) return current;
            if (step == Step.Buy) return Lesson.Buy;
            if (step == Step.Place) return Lesson.Place;
            if (current == Lesson.Preview) return inspectEnemy ? Lesson.Ready : current;
            if (current == Lesson.Ranks) return inspectAlly ? Lesson.Preview : current;
            return current == Lesson.Ready ? current : Lesson.Ranks;
        }

        public static Lesson CombatLesson(Lesson current) => current == Lesson.Off ? Lesson.Off : Lesson.Timeline;
        public static Lesson ResultLesson(Lesson current) => current == Lesson.Timeline ? Lesson.Result : Lesson.Off;

        public static IEnumerable<(int actor, int distance, SkillSlot? slot)> Queue(
            IReadOnlyList<CombatEvent> events, int cursor) =>
            CombatReplay.Upcoming(events, cursor, 1).Select((turn, i) => (turn.actor, i + 1, turn.slot));

        public static string Error(CommandError code) => UiText.T(code switch
        {
            CommandError.Funds => "error.funds", CommandError.BenchFull => "error.bench_full",
            CommandError.AllLocked => "error.all_locked", CommandError.MaxRank => "error.rank_max",
            CommandError.Capacity => "error.board_full", CommandError.Bench => "error.hero_stays",
            CommandError.Sale => "error.sell_impossible", CommandError.PendingRelic => "error.relic_pending",
            CommandError.PendingAwakening => "error.awakening_pending", CommandError.Awakening => "error.awakening",
            CommandError.Offer => "error.offer_gone", CommandError.OfferChanged => "error.offer_changed",
            CommandError.EmptyBoard => "error.empty_board", CommandError.Relic => "error.relic_unavailable",
            CommandError.Board => "error.cell_invalid", CommandError.Phase => "error.phase_closed",
            CommandError.Round => "error.round_stale", CommandError.AlreadyReady => "error.already_ready",
            CommandError.Version or CommandError.Catalog => "error.save_incompatible",
            _ => "error.generic"
        });
    }
}
