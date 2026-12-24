using NUnit.Framework;
using UnityEngine;

namespace GooGlory.Tests
{
    /// <summary>Edit-mode tests for the pure game logic. Run via Window > General > Test Runner > EditMode.</summary>
    public class PlayerTuningTests
    {
        PlayerTuning t;

        [SetUp] public void SetUp() => t = ScriptableObject.CreateInstance<PlayerTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(t);

        [Test]
        public void IFrames_StartAfterStartupDelay()
        {
            Assert.IsFalse(t.IsInvulnerableAt(0f));
            Assert.IsFalse(t.IsInvulnerableAt(0.03f));
            Assert.IsTrue(t.IsInvulnerableAt(0.05f));
        }

        [Test]
        public void IFrames_EndAfterTheWindow()
        {
            Assert.IsTrue(t.IsInvulnerableAt(0.25f));
            Assert.IsFalse(t.IsInvulnerableAt(0.27f));
            Assert.IsFalse(t.IsInvulnerableAt(t.dodgeDuration + 0.1f));
        }

        [Test]
        public void IFrames_NeverOutlastTheDodge()
        {
            t.dodgeDuration = 0.2f;
            t.iFrameStart = 0.05f;
            t.iFrameDuration = 0.5f;
            Assert.IsTrue(t.IsInvulnerableAt(0.19f));
            Assert.IsFalse(t.IsInvulnerableAt(0.2f));
        }

        [Test]
        public void Validate_ClampsIFrameWindowInsideTheDodge()
        {
            t.dodgeDuration = 0.35f;
            t.iFrameStart = 0.04f;
            t.iFrameDuration = 1f;
            t.Validate();
            Assert.AreEqual(0.31f, t.iFrameDuration, 0.0001f);

            t.iFrameStart = 5f;
            t.Validate();
            Assert.AreEqual(t.dodgeDuration, t.iFrameStart, 0.0001f);
            Assert.AreEqual(0f, t.iFrameDuration, 0.0001f);
        }

        [Test]
        public void DodgeSpeed_BlendsFromStartToEndMultiplier()
        {
            t.dodgeSpeed = 10f;
            t.startSpeedMultiplier = 2f;
            t.endSpeedMultiplier = 1f;
            Assert.AreEqual(20f, t.DodgeSpeedAt(0f), 0.0001f);
            Assert.AreEqual(15f, t.DodgeSpeedAt(0.5f), 0.0001f);
            Assert.AreEqual(10f, t.DodgeSpeedAt(1f), 0.0001f);
            Assert.AreEqual(10f, t.DodgeSpeedAt(5f), 0.0001f);   // clamped
        }

        [Test]
        public void Timings_AddUp()
        {
            Assert.AreEqual(0.09f, t.RecoveryTime, 0.0001f);
            Assert.AreEqual(0.36f, t.AttackTotalTime, 0.0001f);
        }

        [Test]
        public void Validate_KeepsDodgeCancelInsideTheAttack()
        {
            t.attackDodgeCancelFrom = 99f;
            t.Validate();
            Assert.AreEqual(t.AttackTotalTime, t.attackDodgeCancelFrom, 0.0001f);
        }

        [Test]
        public void Validate_ClampsChainCount()
        {
            t.dodgeChainCount = 0;
            t.Validate();
            Assert.AreEqual(1, t.dodgeChainCount);
            t.dodgeChainCount = 99;
            t.Validate();
            Assert.AreEqual(5, t.dodgeChainCount);
        }
    }

    public class DodgeChainTests
    {
        const float Gap = 0.08f, Window = 0.4f, Cooldown = 0.35f;

        [Test]
        public void NoChaining_AlwaysAppliesFullCooldown()
        {
            var c = new DodgeChain();
            c.OnDodgeStart(0f);
            Assert.IsFalse(c.CanChainAgain(1));
            Assert.AreEqual(1.35f, c.OnDodgeEnd(1f, 1, Gap, Window, Cooldown), 0.0001f);
            Assert.AreEqual(0, c.Counter);
        }

        [Test]
        public void ChainOfTwo_SecondDodgeComesAfterShortGap_ThenCooldown()
        {
            var c = new DodgeChain();
            c.OnDodgeStart(0f);
            Assert.IsTrue(c.CanChainAgain(2));
            Assert.AreEqual(0.43f, c.OnDodgeEnd(0.35f, 2, Gap, Window, Cooldown), 0.0001f);

            c.OnDodgeStart(0.5f);                       // inside the chain window
            Assert.IsFalse(c.CanChainAgain(2));         // this was the last dodge in the chain
            Assert.AreEqual(1.2f, c.OnDodgeEnd(0.85f, 2, Gap, Window, Cooldown), 0.0001f);
            Assert.AreEqual(0, c.Counter);
        }

        [Test]
        public void ChainWindowLapse_StartsAFreshChain()
        {
            var c = new DodgeChain();
            c.OnDodgeStart(0f);
            c.OnDodgeEnd(0.35f, 2, Gap, Window, Cooldown);
            Assert.AreEqual(1, c.Counter);

            c.OnDodgeStart(2f);                         // well past the window
            Assert.AreEqual(0, c.Counter);
            Assert.IsTrue(c.CanChainAgain(2));
        }
    }

    public class ActionBufferTests
    {
        [Test]
        public void PressStaysBufferedForTheWindowOnly()
        {
            var b = new ActionBuffer();
            Assert.IsFalse(b.Has(BufferedAction.Dodge, 1f));
            b.Press(BufferedAction.Dodge, 1f, 0.12f);
            Assert.IsTrue(b.Has(BufferedAction.Dodge, 1.1f));
            Assert.IsFalse(b.Has(BufferedAction.Dodge, 1.2f));
        }

        [Test]
        public void TryConsume_WorksOnce()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Attack, 0f, 0.5f);
            Assert.IsTrue(b.TryConsume(BufferedAction.Attack, 0.1f));
            Assert.IsFalse(b.TryConsume(BufferedAction.Attack, 0.1f));
        }

        [Test]
        public void ActionsAreBufferedIndependently_AndClearWorks()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Dodge, 0f, 1f);
            Assert.IsFalse(b.Has(BufferedAction.Attack, 0.1f));
            b.Press(BufferedAction.Attack, 0f, 1f);
            b.Clear();
            Assert.IsFalse(b.Has(BufferedAction.Dodge, 0.1f));
            Assert.IsFalse(b.Has(BufferedAction.Attack, 0.1f));
        }
    }

    public class DamageRulesTests
    {
        [Test]
        public void NoFriendlyFire()
        {
            Assert.IsFalse(Hitbox.CanDamage(Team.Player, Team.Player));
            Assert.IsFalse(Hitbox.CanDamage(Team.Enemy, Team.Enemy));
        }

        [Test]
        public void OpposingTeamsCanDamageEachOther()
        {
            Assert.IsTrue(Hitbox.CanDamage(Team.Player, Team.Enemy));
            Assert.IsTrue(Hitbox.CanDamage(Team.Enemy, Team.Player));
        }

        [Test]
        public void NeutralHazardsHitEveryone()
        {
            Assert.IsTrue(Hitbox.CanDamage(Team.Neutral, Team.Player));
            Assert.IsTrue(Hitbox.CanDamage(Team.Neutral, Team.Enemy));
            Assert.IsTrue(Hitbox.CanDamage(Team.Neutral, Team.Neutral));
        }

        [Test]
        public void Create_SetsFeedbackMultipliersToOne()
        {
            var info = DamageInfo.Create(10f, Team.Enemy, null, Vector3.zero, 5f);
            Assert.AreEqual(1f, info.hitStopMultiplier);
            Assert.AreEqual(1f, info.shakeMultiplier);
            Assert.AreEqual(5f, info.knockback);
        }

        [Test]
        public void KnockbackDirection_IsFlatAndNormalized()
        {
            var info = DamageInfo.Create(1f, Team.Enemy, null, Vector3.zero);
            Vector3 dir = info.KnockbackDirection(new Vector3(3f, 5f, 0f));
            Assert.AreEqual(1f, dir.x, 0.0001f);
            Assert.AreEqual(0f, dir.y, 0.0001f);
            Assert.AreEqual(0f, dir.z, 0.0001f);
        }

        [Test]
        public void KnockbackDirection_IsZeroWhenOverlapping()
        {
            var info = DamageInfo.Create(1f, Team.Enemy, null, new Vector3(2f, 0f, 2f));
            Assert.AreEqual(Vector3.zero, info.KnockbackDirection(new Vector3(2f, 3f, 2f)));
        }
    }
}
