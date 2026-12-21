using System.Linq;
using GreyBoxStrategy.Realm;
using GreyBoxStrategy.Replay;
using NUnit.Framework;

namespace GreyBoxStrategy.Screen.Tests
{
    /// <summary>
    /// The turn rework, slice 1: a game played with <see cref="GameRules.FreeOrders"/> by the scripted rulers is
    /// recorded and the replay rebuilds it, each realm's several decisions in the order the game asked them.
    /// </summary>
    public class FreeOrderReplayTests
    {
        [Test]
        public void A_free_orders_game_replays_with_every_realms_decisions_in_order()
        {
            var setup = GameSetup.Writs(3);
            var map = setup.BuildMap();
            var rules = setup.BuildRules(map);
            rules.FreeOrders = true;
            var recording = ScriptedWorldGame.Play(setup, map, rules);
            var g = ReplayBuilder.Build(recording, map, rules);
            Assert.That(g.StoppedBecause, Is.Null);
            Assert.That(g.Turns.Count, Is.GreaterThan(5));
            Assert.That(g.Turns.Sum(t => t.ArmyDrift), Is.EqualTo(0), "the replay's armies stand where the game's do");
            var courts = recording.Decisions.Where(d => d.Moment == "council").GroupBy(d => (d.Turn, d.AgentId)).ToList();
            Assert.That(courts.Any(c => c.Count() > 1), Is.True, "some realm gave more than one court order in a turn");
        }

        [TearDown] public void Reset() => ReplayDirector.NextFreeOrders = true;

        [Test]
        public void New_game_plays_free_orders_by_default_and_Off_gives_the_writs_turn()
        {
            var choice = new NewGameChoice { Rule = true };
            Assert.That((choice.FreeOrders, choice.YourFreeOrders), Is.EqualTo((true, true)), "on by default since 9 December");
            Assert.That(new NewGameChoice { Rule = false }.YourFreeOrders, Is.False, "a game watched keeps the writs turn");
            Assert.That(ReplayDirector.NextFreeOrders, Is.True, "a rule game started without New game, from the CLI");

            var setup = GameSetup.Writs(3);
            var map = setup.BuildMap();
            Assert.That(ReplayDirector.RulesFor(setup, map).FreeOrders, Is.True);
            ReplayDirector.NextFreeOrders = false;
            Assert.That(ReplayDirector.RulesFor(setup, map).FreeOrders, Is.False, "Off must turn them off, now the rules have them on");
            var classic = GameSetup.Classic(3);
            ReplayDirector.NextFreeOrders = true;
            Assert.That(ReplayDirector.RulesFor(classic, classic.BuildMap()).FreeOrders, Is.False, "the one-move game has none");
        }

        [Test]
        public void A_writs_recording_replays_as_the_writs_turn_under_the_free_orders_default()
        {
            var setup = GameSetup.Writs(3);
            var map = setup.BuildMap();
            var writs = setup.BuildRules(map);
            writs.FreeOrders = false;
            var recording = Recording.Parse(ScriptedWorldGame.Play(setup, map, writs).ToJson());
            Assert.That(recording.FreeOrders, Is.False, "a writs game says so by leaving the field out");
            var defaults = setup.BuildRules(map);
            Assert.That(defaults.FreeOrders, Is.True);
            var g = ReplayBuilder.Build(recording, map, defaults);
            Assert.That(g.Rules.FreeOrders, Is.False, "the recording decides, not the default");
            Assert.That(g.StoppedBecause, Is.Null);
            Assert.That(g.Turns.Sum(t => t.ArmyDrift), Is.EqualTo(0), "the replay's armies stand where the game's do");
            Assert.That(g.Turns.Count, Is.EqualTo(ReplayBuilder.Build(recording, map, writs).Turns.Count));

            var free = Recording.Parse(ScriptedWorldGame.Play(setup, map, defaults).ToJson());
            Assert.That(free.FreeOrders, Is.True, "a scripted game under the default records its free orders");
            Assert.That(ReplayBuilder.Build(free, map, writs).Rules.FreeOrders, Is.True);
        }
    }
}
