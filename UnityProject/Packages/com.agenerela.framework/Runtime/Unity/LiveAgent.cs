using System;
using System.Collections.Generic;
using UnityEngine;

namespace Agenerela
{
    /// <summary>
    /// Puts an agent's GameObject on the scene's list of live agents, <see cref="All"/>, for as long as
    /// the component is enabled (#190, Living Vale #15 and G8a). A compass, a map, name tags or an
    /// observation source asks the list where every agent is now, with no scene search and no list of
    /// its own. Opt-in: an agent without this component is on no list, and nothing about its decisions
    /// changes either way.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Which agent.</b> <see cref="Agent"/> is the one code assigns, for an agent a game's own class
    /// builds and owns, or else the one an <see cref="AgentBehaviour"/> on the same GameObject has
    /// built. So the list serves both ways of owning an agent, and an entry can be on it before its
    /// agent exists: a HUD needs the position, not the agent.
    /// </para>
    /// <para>
    /// <b>Order.</b> <see cref="All"/> is in the order the components were enabled; one disabled and
    /// enabled again goes to the end. A disabled component, an inactive GameObject and a destroyed one
    /// are never on it, because Unity calls <c>OnDisable</c> before destroying a component.
    /// </para>
    /// <para>
    /// <b>Play mode only.</b> Unity enables a component in the editor only for an
    /// <c>[ExecuteAlways]</c> type, and this is not one, so an editor tool outside Play mode finds an
    /// empty list. The list and the two events are emptied as each Play session starts, so a session
    /// with the domain reload off never sees the last one's agents or subscribers (#190, G8).
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class LiveAgent : MonoBehaviour
    {
        [Tooltip("A stable id a HUD or tool can look this agent up by, such as npc_mara. The model never " +
                 "sees it. Leave empty to use the agent's own Id, set in code.")]
        public string Id;

        private static readonly List<LiveAgent> live = new List<LiveAgent>();

        private Agent assigned;

        /// <summary>Every enabled <see cref="LiveAgent"/>, in the order they were enabled.</summary>
        public static IReadOnlyList<LiveAgent> All => live;

        /// <summary>A component was enabled and joined <see cref="All"/>. Raised after it joined.</summary>
        public static event Action<LiveAgent> Joined;

        /// <summary>
        /// A component was disabled or destroyed and left <see cref="All"/>. Raised after it left, while
        /// its GameObject and Transform can still be read.
        /// </summary>
        public static event Action<LiveAgent> Left;

        /// <summary>
        /// The agent this GameObject is: the one code assigned, or else the one a sibling
        /// <see cref="AgentBehaviour"/> has built, or null. Reading it never builds an agent.
        /// </summary>
        public Agent Agent
        {
            get
            {
                if (assigned != null)
                {
                    return assigned;
                }

                // Unity's null: a destroyed sibling is no answer.
                var behaviour = this != null ? GetComponent<AgentBehaviour>() : null;
                return behaviour != null && behaviour.HasAgent ? behaviour.Agent : null;
            }
            set => assigned = value;
        }

        /// <summary>
        /// <see cref="Id"/> when it is set, else the agent's own <see cref="Agenerela.Agent.Id"/>, else
        /// null. What <see cref="Find(string)"/> matches.
        /// </summary>
        public string AgentId => !string.IsNullOrWhiteSpace(Id) ? Id : Agent?.Id;

        /// <summary>
        /// The live entry for <paramref name="agent"/>, or null when no enabled component names it.
        /// Unlike <see cref="AgentBehaviour.Find"/>, which answers only for an agent that component
        /// built, this answers for an agent built in code too, once a component's <see cref="Agent"/>
        /// is set to it.
        /// </summary>
        public static LiveAgent Find(Agent agent)
        {
            if (agent == null)
            {
                return null;
            }

            foreach (var entry in live)
            {
                if (ReferenceEquals(entry.Agent, agent))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        /// The first live entry whose <see cref="AgentId"/> is <paramref name="id"/>, compared
        /// ordinally, or null. Nothing checks ids are unique, as with <see cref="Agenerela.Agent.Id"/>.
        /// </summary>
        public static LiveAgent Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (var entry in live)
            {
                if (string.Equals(entry.AgentId, id, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        private void OnEnable()
        {
            if (live.Contains(this))
            {
                return;
            }

            live.Add(this);
            Joined?.Invoke(this);
        }

        private void OnDisable()
        {
            if (live.Remove(this))
            {
                Left?.Invoke(this);
            }
        }

        // Before anything else as Play mode starts. Without a domain reload the list would still hold
        // the last session's destroyed components, and its subscribers would still be called (#190, G8).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForPlaySession()
        {
            live.Clear();
            Joined = null;
            Left = null;
        }
    }
}
