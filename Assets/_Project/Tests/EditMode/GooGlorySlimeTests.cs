using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GooGlory.Tests
{
    /// <summary>Edit-mode tests for the slime system, aim assist, and boss defiance.</summary>
    public class ReactionTests
    {
        readonly List<SlimeData> created = new List<SlimeData>();

        [TearDown]
        public void TearDown()
        {
            foreach (var s in created) Object.DestroyImmediate(s);
            created.Clear();
        }

        SlimeData Make(string name, SlimeTravel travel, SlimeImpact impact, int count = 1)
        {
            var s = ScriptableObject.CreateInstance<SlimeData>();
            s.displayName = name;
            s.travel = travel;
            s.impact = impact;
            s.projectileCount = count;
            created.Add(s);
            return s;
        }

        [Test]
        public void Mix_TakesTravelFromTheFirstSlimeAndImpactFromTheSecond()
        {
            var a = Make("A", SlimeTravel.Bolt, SlimeImpact.Burst);
            var b = Make("B", SlimeTravel.Pierce, SlimeImpact.Shock);

            var ab = Reaction.Mix(a, b);
            Assert.AreEqual(SlimeTravel.Bolt, ab.travel);
            Assert.AreEqual(SlimeImpact.Shock, ab.impact);

            var ba = Reaction.Mix(b, a);
            Assert.AreEqual(SlimeTravel.Pierce, ba.travel);
            Assert.AreEqual(SlimeImpact.Burst, ba.impact);
        }

        [Test]
        public void Mix_WithAMissingSlimeGivesNull()
        {
            var a = Make("A", SlimeTravel.Bolt, SlimeImpact.Burst);
            Assert.IsNull(Reaction.Mix(a, null));
            Assert.IsNull(Reaction.Mix(null, a));
        }

        [Test]
        public void OnlyControlImpactsAreControlReactions()
        {
            var burst = Make("Burst", SlimeTravel.Bolt, SlimeImpact.Burst);
            var mire = Make("Mire", SlimeTravel.Bolt, SlimeImpact.Mire);
            var shock = Make("Shock", SlimeTravel.Bolt, SlimeImpact.Shock);
            var vortex = Make("Vortex", SlimeTravel.Bolt, SlimeImpact.Vortex);
            var any = Make("Any", SlimeTravel.Bolt, SlimeImpact.Burst);

            Assert.IsFalse(Reaction.Mix(any, burst).IsControl);
            Assert.IsTrue(Reaction.Mix(any, mire).IsControl);
            Assert.IsTrue(Reaction.Mix(any, shock).IsControl);
            Assert.IsTrue(Reaction.Mix(any, vortex).IsControl);
        }

        [Test]
        public void Name_ShowsTheMixingOrder()
        {
            var a = Make("Ember", SlimeTravel.Bolt, SlimeImpact.Burst);
            var b = Make("Volt", SlimeTravel.Pierce, SlimeImpact.Shock);
            Assert.AreEqual("Ember > Volt", Reaction.Mix(a, b).Name);
            Assert.AreEqual("Volt > Ember", Reaction.Mix(b, a).Name);
        }

        [Test]
        public void OnlyScatterFiresMoreThanOneProjectile()
        {
            var scatter = Make("Scatter", SlimeTravel.Scatter, SlimeImpact.Burst, 3);
            var bolt = Make("Bolt", SlimeTravel.Bolt, SlimeImpact.Burst, 3);
            var any = Make("Any", SlimeTravel.Bolt, SlimeImpact.Burst);

            Assert.AreEqual(3, Reaction.Mix(scatter, any).projectileCount);
            Assert.AreEqual(1, Reaction.Mix(bolt, any).projectileCount);
        }

        [Test]
        public void ControlSlimeCarriesItsDefianceDrain()
        {
            var any = Make("Any", SlimeTravel.Bolt, SlimeImpact.Burst);
            var shock = Make("Shock", SlimeTravel.Bolt, SlimeImpact.Shock);
            shock.defianceDrain = 35f;
            Assert.AreEqual(35f, Reaction.Mix(any, shock).defianceDrain);
        }
    }

    public class AimMathTests
    {
        static readonly Vector3 Forward = Vector3.forward;

        static bool Pick(Vector3[] targets, float cone, float range, out Vector3 dir, out float dist) =>
            AimMath.TryPickTarget(Vector3.zero, Forward, targets, cone, range, out dir, out dist);

        [Test]
        public void FindsATargetStraightAhead()
        {
            Assert.IsTrue(Pick(new[] { new Vector3(0f, 0f, 5f) }, 40f, 10f, out var dir, out float dist));
            Assert.AreEqual(5f, dist, 0.0001f);
            Assert.AreEqual(1f, dir.z, 0.0001f);
        }

        [Test]
        public void IgnoresTargetsBehindOutsideTheConeOrOutOfRange()
        {
            Assert.IsFalse(Pick(new[] { new Vector3(0f, 0f, -5f) }, 40f, 10f, out _, out _));      // behind
            Assert.IsFalse(Pick(new[] { new Vector3(5f, 0f, 5f) }, 40f, 10f, out _, out _));       // 45 degrees, cone half is 20
            Assert.IsFalse(Pick(new[] { new Vector3(0f, 0f, 20f) }, 40f, 10f, out _, out _));      // too far
        }

        [Test]
        public void PicksTheTargetClosestToTheAimLine()
        {
            var targets = new[] { new Vector3(3f, 0f, 5f), new Vector3(1f, 0f, 5f) };
            Assert.IsTrue(Pick(targets, 90f, 10f, out var dir, out _));
            Assert.AreEqual(Mathf.Atan2(1f, 5f), Mathf.Atan2(dir.x, dir.z), 0.0001f);
        }

        [Test]
        public void IgnoresHeightDifferences()
        {
            Assert.IsTrue(Pick(new[] { new Vector3(0f, 8f, 5f) }, 40f, 10f, out var dir, out float dist));
            Assert.AreEqual(5f, dist, 0.0001f);
            Assert.AreEqual(0f, dir.y, 0.0001f);
        }

        [Test]
        public void EmptyListOrZeroForwardFindsNothing()
        {
            Assert.IsFalse(Pick(new Vector3[0], 40f, 10f, out _, out _));
            Assert.IsFalse(AimMath.TryPickTarget(Vector3.zero, Vector3.zero,
                new[] { Vector3.forward }, 40f, 10f, out _, out _));
        }
    }

    public class DefianceMeterTests
    {
        [Test]
        public void DrainReducesTheBarAndReportsTheBreak()
        {
            var m = new DefianceMeter(100f);
            Assert.IsFalse(m.Drain(40f, 0f));
            Assert.AreEqual(60f, m.Value, 0.0001f);
            Assert.IsTrue(m.Drain(60f, 0.1f));          // this drain broke it
            Assert.AreEqual(0f, m.Value, 0.0001f);
            Assert.IsFalse(m.Drain(10f, 0.2f));         // already broken
        }

        [Test]
        public void RegeneratesOnlyAfterTheDelay()
        {
            var m = new DefianceMeter(100f);
            m.Drain(50f, 0f);

            m.Tick(1f, 1f, 3f, 4f);                      // only 1s since the drain
            Assert.AreEqual(50f, m.Value, 0.0001f);

            m.Tick(4f, 1f, 3f, 4f);                      // 4s since the drain
            Assert.AreEqual(54f, m.Value, 0.0001f);
        }

        [Test]
        public void RegenNeverExceedsTheMax()
        {
            var m = new DefianceMeter(100f);
            m.Drain(1f, 0f);
            m.Tick(10f, 5f, 0f, 100f);
            Assert.AreEqual(100f, m.Value, 0.0001f);
        }

        [Test]
        public void RefillGivesAnImmunityWindow()
        {
            var m = new DefianceMeter(100f);
            m.Drain(100f, 0f);
            m.Refill(10f, 4f);
            Assert.AreEqual(100f, m.Value, 0.0001f);

            Assert.IsFalse(m.Drain(50f, 12f));           // still immune
            Assert.AreEqual(100f, m.Value, 0.0001f);

            m.Drain(50f, 15f);                           // immunity over
            Assert.AreEqual(50f, m.Value, 0.0001f);
        }

        [Test]
        public void DoesNotRegenerateOnceBroken()
        {
            var m = new DefianceMeter(100f);
            m.Drain(100f, 0f);
            m.Tick(50f, 10f, 0f, 10f);
            Assert.AreEqual(0f, m.Value, 0.0001f);       // only Refill brings it back
        }

        [Test]
        public void ResetClearsEverything()
        {
            var m = new DefianceMeter(100f);
            m.Drain(100f, 0f);
            m.Refill(1f, 99f);
            m.Reset();
            m.Drain(30f, 2f);                            // no immunity left, so this lands
            Assert.AreEqual(70f, m.Value, 0.0001f);
        }
    }

    public class LaunchBufferTests
    {
        [Test]
        public void LaunchPressesAreBufferedIndependently()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.LaunchA, 0f, 0.2f);
            Assert.IsTrue(b.Has(BufferedAction.LaunchA, 0.1f));
            Assert.IsFalse(b.Has(BufferedAction.LaunchB, 0.1f));
            Assert.IsTrue(b.TryConsume(BufferedAction.LaunchA, 0.1f));
            Assert.IsFalse(b.TryConsume(BufferedAction.LaunchA, 0.1f));
        }

        [Test]
        public void ClearForgetsEveryAction()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.LaunchB, 0f, 1f);
            b.Press(BufferedAction.Dodge, 0f, 1f);
            b.Clear();
            Assert.IsFalse(b.Has(BufferedAction.LaunchB, 0.1f));
            Assert.IsFalse(b.Has(BufferedAction.Dodge, 0.1f));
        }
    }
}
