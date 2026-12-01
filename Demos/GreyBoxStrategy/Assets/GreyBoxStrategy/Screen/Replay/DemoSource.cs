using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GreyBoxStrategy.Replay
{
    /// <summary>
    /// What a demo timeline's <c>load</c> step plays: a recording, and for a writs game the setup it was played under.
    /// It reads either a bare recording (<c>export_recording.py</c>, the dev menu's <c>save-recording</c>) or a game the
    /// library kept (<see cref="SavedReplay"/>: Load a replay's file, its setup and army switches beside the recording).
    /// </summary>
    /// <remarks>
    /// A bare recording of a writs game carries no setup, so it plays on the Classic board under the writs turn's own
    /// rules with the army switches on, as the game's defaults have them; only the Classic board loads without a scene
    /// reload, so a generated world's game is refused with the reason.
    /// </remarks>
    public sealed class DemoSource
    {
        public Recording Recording;
        /// <summary>The setup a writs game was played under, or null for the one-move game.</summary>
        public GameSetup Setup;
        public bool UnitTypes = true, Generals = true, Sieges = true, Supply = true;

        public bool Writs => Setup != null;

        public static DemoSource Read(string json)
        {
            var root = JObject.Parse(json);
            // The library writes its fields as SavedReplay names them ("Recording"); a recording has no such field.
            if (root.GetValue("recording", StringComparison.OrdinalIgnoreCase) is JValue v && v.Type == JTokenType.String)
            {
                var saved = JsonConvert.DeserializeObject<SavedReplay>(json);
                var source = new DemoSource
                {
                    Recording = Recording.Parse(saved.Recording),
                    Setup = string.IsNullOrEmpty(saved.Setup) ? null : GameSetup.FromJson(saved.Setup),
                    UnitTypes = saved.UnitTypes, Generals = saved.Generals, Sieges = saved.Sieges, Supply = saved.Supply,
                };
                if (source.Setup != null && source.Setup.Map != GameSetup.ClassicMapId)
                    throw new FormatException($"This game was played on a generated world ({saved.World}); a demo plays the Classic board only. Load it from the start menu's Load a replay instead.");
                return source;
            }
            var rec = Recording.Parse(json);
            return new DemoSource
            {
                Recording = rec,
                Setup = IsWrits(rec) ? GameSetup.Writs(rec.Seed, GameSetup.ClassicMapId) : null,
            };
        }

        /// <summary>
        /// True for a writs-turn recording: an army's order, a free-orders game, or a decision of the writs turn's
        /// chain ids; the one-move game has none of them.
        /// </summary>
        public static bool IsWrits(Recording rec) =>
            rec.FreeOrders || rec.ArmyOrders.Count > 0 || rec.Decisions.Any(d => d.Moment == RecordedDecision.ArmyMoment || d.ArmyId != null);
    }
}
