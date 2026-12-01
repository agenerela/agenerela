using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Agenerela.Tests
{
    // The "where am I" sample source (#190, Living Vale #15) against real Transforms, then an agent
    // that carries one.
    public class ZoneObservationSourceTests
    {
        private static readonly Vector3 Here = new Vector3(-12000f, 0f, -12000f);

        private const string Smithy = "You are in the smithy.";
        private const string Glen = "You are in Briar Glen.";
        private const string Road = "You are on the mill road.";

        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            foreach (var obj in created)
            {
                Object.DestroyImmediate(obj);
            }

            created.Clear();
            Fixtures.DestroyCreated();
        }

        [Test]
        public void NamesTheZoneTheOriginStandsInAndFollowsItWhenItMoves()
        {
            var source = Source(Here);
            source.Zones.Add(Zone(Smithy, Here, 5f));
            source.Zones.Add(Zone(Road, Here + new Vector3(30f, 0f, 0f), 5f));

            Assert.That(source.Observe(null), Is.EqualTo(new[] { Smithy }));

            source.Origin.position = Here + new Vector3(32f, 0f, 0f);
            Assert.That(source.Observe(null), Is.EqualTo(new[] { Road }), "At the next stop, the next zone.");
        }

        [Test]
        public void TheInnermostZoneWinsWhateverTheOrder()
        {
            var source = Source(Here + new Vector3(1f, 0f, 0f));
            source.Zones.Add(Zone(Glen, Here, 40f));
            source.Zones.Add(Zone(Smithy, Here, 5f));

            Assert.That(source.Observe(null), Is.EqualTo(new[] { Smithy }));

            source.Origin.position = Here + new Vector3(20f, 0f, 0f);
            Assert.That(source.Observe(null), Is.EqualTo(new[] { Glen }), "Out of the smithy, still in the glen.");
        }

        [Test]
        public void OfEqualZonesTheFirstListedWins()
        {
            var source = Source(Here);
            source.Zones.Add(Zone(Road, Here, 5f));
            source.Zones.Add(Zone(Smithy, Here, 5f));

            Assert.That(source.Observe(null), Is.EqualTo(new[] { Road }));
        }

        [Test]
        public void OutsideEveryZoneItSaysTheOutsideLineOrNothing()
        {
            var source = Source(Here + new Vector3(100f, 0f, 0f));
            source.Zones.Add(Zone(Smithy, Here, 5f));

            Assert.That(source.Observe(null), Is.Empty);
            Assert.That(source.Current(), Is.Null);

            source.Outside = "You are out in the wilds.";
            Assert.That(source.Observe(null), Is.EqualTo(new[] { "You are out in the wilds." }));
        }

        [Test]
        public void AZoneWithNoCenterOrNoLineIsSkipped()
        {
            var source = Source(Here);
            source.Zones.Add(new ZoneObservationSource.Zone { Line = Smithy, Center = null, Radius = 100f });
            source.Zones.Add(Zone(" ", Here, 1f));
            source.Zones.Add(Zone(Glen, Here, 40f));

            Assert.That(source.Observe(null), Is.EqualTo(new[] { Glen }));
        }

        [Test]
        public void NoOriginSaysWhatIsMissing()
        {
            var source = new ZoneObservationSource();

            var thrown = Assert.Throws<InvalidOperationException>(() => source.Observe(null));
            Assert.That(thrown.Message, Does.Contain("Origin"));
        }

        [Test]
        public async Task AnAgentWalkingItsRoutineIsToldWhereItIsAtEachStop()
        {
            var fake = new FakeProvider("{\"action\":\"none\",\"target\":\"no_target\",\"statement\":\"\"}");
            var agent = Fixtures.VillageGuard(fake);
            var source = Source(Here);
            source.Zones.Add(Zone(Smithy, Here, 5f));
            source.Zones.Add(Zone(Road, Here + new Vector3(30f, 0f, 0f), 5f));
            agent.ObservationSources.Add(source);

            await Fixtures.NotCancelled(agent.DecideAsync("Anything to report?"));
            source.Origin.position = Here + new Vector3(30f, 0f, 0f);
            await Fixtures.NotCancelled(agent.DecideAsync("Anything to report?"));

            Assert.That(fake.Requests[0].Observations, Is.EqualTo("What you know right now:\n- " + Smithy));
            Assert.That(fake.Requests[1].Observations, Is.EqualTo("What you know right now:\n- " + Road));
        }

        private ZoneObservationSource Source(Vector3 at)
        {
            return new ZoneObservationSource { Origin = Point("Origin", at) };
        }

        private ZoneObservationSource.Zone Zone(string line, Vector3 center, float radius)
        {
            return new ZoneObservationSource.Zone { Line = line, Center = Point(line, center), Radius = radius };
        }

        private Transform Point(string objectName, Vector3 at)
        {
            var obj = new GameObject(objectName);
            created.Add(obj);
            obj.transform.position = at;
            return obj.transform;
        }
    }
}
