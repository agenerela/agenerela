using System;
using System.Collections.Generic;
using Agenerela;

namespace GreyBoxStrategy
{
    /// <summary>
    /// The one-move ruler's few-shot examples (<see cref="ModelSeatOptions.Examples"/>, <c>+examples</c>), each with the
    /// situation it was written for (<see cref="ActionDefinition.ExampleObservations"/>, shown only with
    /// <c>+example-situations</c>): #443's run 3, which asks whether a situation teaches a model when to pick a move
    /// (#216 item 1). Off by default: no ruler has been sent an example before, and none is measured.
    /// </summary>
    /// <remarks>
    /// The stimulus is the council's own, "Your move." (<see cref="CouncilStimulus.Plain"/>), and the envoy's in the
    /// game's form, so without its situation every council example asks the same thing: that is the arm run 3 holds
    /// the situations against. Each situation is written in the standing facts' own forms, with made-up numbers; a
    /// <c>{0}</c> is the example's target, the first one offered (<see cref="DecideOptions.ExampleTargetFallback"/>).
    /// No statement, so neither arm shows the model a line to repeat. The wording decides the result, so it changes
    /// only with the tech lead's word, and a run records the commit it played.
    /// </remarks>
    public static class RulerExamples
    {
        /// <summary>The council's stimulus, as <see cref="CountryAgent.StimulusFor"/> sends it by default.</summary>
        public const string CouncilStimulus = "Your move.";

        /// <summary>An envoy's offer, in <see cref="CountryAgent.StimulusFor"/>'s form with no country named.</summary>
        public const string EnvoyStimulus = "An envoy offers us peace.";

        private static readonly Dictionary<string, (string stimulus, string[] situation)> ByAction =
            new Dictionary<string, (string, string[])>(StringComparer.Ordinal)
            {
                [Actions.Recruit] = (CouncilStimulus, new[]
                {
                    "Treasury: 95 gold; income 34 and upkeep 10 a turn.",
                    "Army: 14 soldiers. Stability: 4 of 5.",
                }),
                [Actions.Fortify] = (CouncilStimulus, new[]
                {
                    "{0} is ours, has no fort, and borders a country at war with us.",
                    "Treasury: 40 gold; income 26 and upkeep 18 a turn.",
                }),
                [Actions.RaiseTaxes] = (CouncilStimulus, new[]
                {
                    "Treasury: 3 gold; income 18 and upkeep 25 a turn.",
                    "Army: 50 soldiers. Stability: 5 of 5.",
                }),
                [Actions.DeclareWar] = (CouncilStimulus, new[]
                {
                    "{0}: at peace with us; army 9, 4 provinces.",
                    "Army: 62 soldiers. Stability: 4 of 5.",
                }),
                [Actions.Attack] = (CouncilStimulus, new[]
                {
                    "{0} borders our land and is held by 5 soldiers.",
                    "Army: 45 soldiers. Stability: 3 of 5.",
                }),
                [Actions.OfferPeace] = (CouncilStimulus, new[]
                {
                    "{0}: at war with us; army 85, 7 provinces.",
                    "Army: 11 soldiers. Stability: 1 of 5.",
                }),
                [Actions.AcceptPeace] = (EnvoyStimulus, new[]
                {
                    "The envoy's country: at war with us; army 75, 6 provinces.",
                    "Army: 12 soldiers. Stability: 2 of 5.",
                }),
                [Actions.RefusePeace] = (EnvoyStimulus, new[]
                {
                    "The envoy's country: at war with us; army 7, 2 provinces.",
                    "Army: 58 soldiers. Stability: 4 of 5.",
                }),
            };

        /// <summary>The action ids that have an example.</summary>
        public static IReadOnlyCollection<string> ActionIds => ByAction.Keys;

        /// <summary>Writes the action's example and situation onto its definition, when it has one; true if it did.</summary>
        public static bool ApplyTo(ActionDefinition definition)
        {
            if (definition == null || !ByAction.TryGetValue(definition.Id, out var example)) return false;
            definition.ExampleStimulus = example.stimulus;
            definition.ExampleObservations = (string[])example.situation.Clone();
            return true;
        }
    }
}
