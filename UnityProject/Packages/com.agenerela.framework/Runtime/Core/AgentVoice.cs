using UnityEngine;

namespace Agenerela
{
    /// <summary>Optional voice for an agent. An open string id, not an enum.</summary>
    [System.Serializable]
    public sealed class AgentVoice
    {
        /// <summary>Voice id the speech provider understands, for example "northern-low".</summary>
        public string Id;

        /// <summary>Playback rate. 1 is normal.</summary>
        public float Rate = 1f;

        /// <summary>Playback pitch. 1 is normal.</summary>
        public float Pitch = 1f;

        public AgentVoice() { }

        public AgentVoice(string id)
        {
            Id = id;
        }
    }
}
