using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Agenerela.Tests
{
    /// <summary>
    /// The scene's list of live agents (#190, Living Vale #15 and G8a). Unity calls <c>OnEnable</c>
    /// and <c>OnDisable</c> only in Play mode for a component without <c>[ExecuteAlways]</c>, so these
    /// call them as <see cref="AgentBehaviourTests"/> calls <c>Awake</c>.
    /// </summary>
    public sealed class LiveAgentTests
    {
        private static readonly Vector3 Here = new Vector3(14000f, 0f, -14000f);

        private readonly List<Object> created = new List<Object>();
        private readonly List<LiveAgent> joined = new List<LiveAgent>();
        private readonly List<LiveAgent> left = new List<LiveAgent>();

        [SetUp]
        public void SetUp()
        {
            // NUnit keeps one fixture instance for every test, so its lists start empty only if emptied here.
            joined.Clear();
            left.Clear();
            LiveAgent.ResetForPlaySession();
            LiveAgent.Joined += joined.Add;
            LiveAgent.Left += left.Add;
        }

        [TearDown]
        public void TearDown()
        {
            LiveAgent.ResetForPlaySession();

            foreach (var obj in created)
            {
                Object.DestroyImmediate(obj);
            }

            created.Clear();
            Fixtures.DestroyCreated();
        }

        [Test]
        public void EnablingJoinsTheListAndDisablingLeavesIt()
        {
            var mara = Live("Mara", Here);

            Enable(mara);
            Assert.That(LiveAgent.All, Is.EqualTo(new[] { mara }));
            Assert.That(joined, Is.EqualTo(new[] { mara }));
            Assert.That(LiveAgent.All[0].transform, Is.SameAs(mara.transform), "A HUD reads where the agent is now.");

            Disable(mara);
            Assert.That(LiveAgent.All, Is.Empty);
            Assert.That(left, Is.EqualTo(new[] { mara }));
        }

        [Test]
        public void ARepeatedEnableOrDisableChangesNothing()
        {
            var mara = Live("Mara", Here);

            Enable(mara);
            Enable(mara);
            Assert.That(LiveAgent.All, Has.Count.EqualTo(1));
            Assert.That(joined, Has.Count.EqualTo(1));

            Disable(mara);
            Disable(mara);
            Assert.That(left, Has.Count.EqualTo(1), "Leaving twice is not news.");
        }

        [Test]
        public void TheListIsInEnableOrderAndAReturningAgentGoesLast()
        {
            var mara = Live("Mara", Here);
            var iven = Live("Iven", Here);
            var kest = Live("Kest", Here);
            Enable(mara);
            Enable(iven);
            Enable(kest);

            Disable(mara);
            Enable(mara);

            Assert.That(LiveAgent.All, Is.EqualTo(new[] { iven, kest, mara }));
        }

        [Test]
        public void TheAgentIsTheAssignedOneElseTheSiblingBehavioursAndReadingNeverBuildsOne()
        {
            var guard = Live("Guard", Here);
            var behaviour = guard.gameObject.AddComponent<AgentBehaviour>();
            var config = ScriptableObject.CreateInstance<FakeProviderConfig>();
            created.Add(config);
            behaviour.Profile = Fixtures.VillageGuardProfile();
            behaviour.Provider = config;

            Assert.That(guard.Agent, Is.Null);
            Assert.That(behaviour.HasAgent, Is.False, "Reading LiveAgent.Agent did not build the agent.");

            var built = behaviour.Agent;
            Assert.That(guard.Agent, Is.SameAs(built));

            var own = Fixtures.VillageGuard(new FakeProvider());
            guard.Agent = own;
            Assert.That(guard.Agent, Is.SameAs(own), "An agent assigned in code wins.");
        }

        [Test]
        public void FindByAgentAnswersForAnAgentBuiltInCode()
        {
            var mara = Live("Mara", Here);
            var agent = Fixtures.VillageGuard(new FakeProvider());
            mara.Agent = agent;

            Assert.That(LiveAgent.Find(agent), Is.Null, "Not live until enabled.");

            Enable(mara);
            Assert.That(LiveAgent.Find(agent), Is.SameAs(mara));
            Assert.That(LiveAgent.Find((Agent)null), Is.Null);
            Assert.That(AgentBehaviour.Find(agent), Is.Null, "AgentBehaviour.Find knows only agents it built.");
        }

        [Test]
        public void FindByIdUsesTheComponentsIdElseTheAgentsOwn()
        {
            var mara = Live("Mara", Here);
            mara.Agent = Fixtures.VillageGuard(new FakeProvider());
            mara.Agent.Id = "npc_mara";
            var iven = Live("Iven", Here);
            iven.Id = "npc_iven";
            iven.Agent = Fixtures.VillageGuard(new FakeProvider());
            iven.Agent.Id = "ignored";
            Enable(mara);
            Enable(iven);

            Assert.That(LiveAgent.Find("npc_mara"), Is.SameAs(mara));
            Assert.That(LiveAgent.Find("npc_iven"), Is.SameAs(iven));
            Assert.That(LiveAgent.Find("ignored"), Is.Null, "The component's Id wins over the agent's.");
            Assert.That(LiveAgent.Find("NPC_MARA"), Is.Null, "Ids compare ordinally.");
            Assert.That(LiveAgent.Find(""), Is.Null);
        }

        [Test]
        public void APlaySessionStartsWithNoAgentsAndNoSubscribers()
        {
            Enable(Live("Mara", Here));

            LiveAgent.ResetForPlaySession();
            Enable(Live("Iven", Here));

            Assert.That(LiveAgent.All, Has.Count.EqualTo(1));
            Assert.That(joined, Has.Count.EqualTo(1), "The last session's subscriber is not called.");
        }

        private LiveAgent Live(string objectName, Vector3 at)
        {
            var obj = new GameObject(objectName);
            created.Add(obj);
            obj.transform.position = at;
            return obj.AddComponent<LiveAgent>();
        }

        private static void Enable(LiveAgent live) => Invoke(live, "OnEnable");

        private static void Disable(LiveAgent live) => Invoke(live, "OnDisable");

        private static void Invoke(LiveAgent live, string method)
        {
            typeof(LiveAgent).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(live, null);
        }
    }
}
