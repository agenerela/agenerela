using System;
using System.Collections.Generic;
using UnityEngine;

namespace Agenerela
{
    /// <summary>
    /// A sample observation source, "where am I" (#190, Living Vale #15): one line naming the zone
    /// <see cref="Origin"/> stands in now, read on every decision, so an agent walking a routine is told
    /// "You are in the smithy." at one stop and "You are on the mill road." at the next. A pattern to
    /// copy and change, not a core concept: zones here are spheres listed on the source, and a game
    /// with its own regions, trigger volumes or navigation areas writes the same dozen lines against
    /// those instead.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The innermost zone wins: of the zones whose sphere holds the origin, the one with the smallest
    /// radius, and of equal radii the first listed. So a workshop inside a village says the workshop.
    /// Outside every zone, the line is <see cref="Outside"/>, and when that is empty the source says
    /// nothing.
    /// </para>
    /// <para>
    /// Each zone's line is sent verbatim, so the developer writes it whole, in the agent's terms, as
    /// with <see cref="Targetable.Description"/>. Nothing is added unless a game adds this source to an
    /// agent's <see cref="Agent.ObservationSources"/>: <see cref="AgentBehaviour"/> never does.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var whereAmI = new ZoneObservationSource { Origin = transform };
    /// whereAmI.Zones.Add(new ZoneObservationSource.Zone { Line = "You are in the smithy.", Center = smithy, Radius = 6f });
    /// whereAmI.Zones.Add(new ZoneObservationSource.Zone { Line = "You are in Briar Glen.", Center = glen, Radius = 40f });
    /// agent.ObservationSources.Add(whereAmI);
    /// </code>
    /// </example>
    [Serializable]
    public sealed class ZoneObservationSource : IObservationSource
    {
        /// <summary>One place an agent can be in: a sphere around a Transform, and the line it reads there.</summary>
        [Serializable]
        public struct Zone
        {
            [Tooltip("The whole line the agent reads while it is in this zone, such as \"You are in the smithy.\"")]
            public string Line;

            [Tooltip("The middle of the zone. A zone with no Center is skipped.")]
            public Transform Center;

            [Tooltip("How far from Center the zone reaches.")]
            [Min(0f)] public float Radius;
        }

        [Tooltip("Whose position is checked, normally the agent itself.")]
        public Transform Origin;

        [Tooltip("The zones, any order. When several hold the origin, the smallest wins.")]
        public List<Zone> Zones = new List<Zone>();

        [Tooltip("The line read outside every zone. Leave empty to say nothing there.")]
        public string Outside;

        /// <summary>
        /// The line of the innermost zone holding <see cref="Origin"/>, else <see cref="Outside"/>, else
        /// nothing. A zone with no Center or no line is skipped.
        /// </summary>
        /// <exception cref="InvalidOperationException">No <see cref="Origin"/>.</exception>
        public IEnumerable<string> Observe(AgentContext ctx)
        {
            string line = Current();
            return string.IsNullOrWhiteSpace(line) ? Array.Empty<string>() : new[] { line };
        }

        /// <summary>
        /// The line <see cref="Observe"/> would send now, or <see cref="Outside"/>, or null. A HUD can
        /// show it without asking for a decision.
        /// </summary>
        /// <exception cref="InvalidOperationException">No <see cref="Origin"/>.</exception>
        public string Current()
        {
            if (Origin == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(ZoneObservationSource)} has no Origin, so there is no position to place.");
            }

            var here = Origin.position;
            string best = null;
            float bestRadius = float.PositiveInfinity;

            if (Zones != null)
            {
                foreach (var zone in Zones)
                {
                    if (zone.Center == null || string.IsNullOrWhiteSpace(zone.Line) || zone.Radius < 0f)
                    {
                        continue;
                    }

                    // Strictly smaller, so of equal radii the first listed stays.
                    if (zone.Radius < bestRadius &&
                        (zone.Center.position - here).sqrMagnitude <= zone.Radius * zone.Radius)
                    {
                        best = zone.Line;
                        bestRadius = zone.Radius;
                    }
                }
            }

            return best ?? Outside;
        }
    }
}
