using NUnit.Framework;
using TheMole.Guards;

namespace TheMole.Editor
{
    public class SuspicionMeterTests
    {
        private const float FillTime = 1.2f;
        private const float DecayRate = 0.5f;
        private const float Dt = 0.02f; // FixedUpdate timestep

        [Test]
        public void Tick_WithVisibleThief_FillsAtFillTime()
        {
            var meter = new SuspicionMeter(FillTime, DecayRate);
            int ticks = MathfRoundToTicks(FillTime);
            for (int i = 0; i < ticks; i++)
                meter.Tick(Dt, thiefVisible: true);
            Assert.That(meter.Value, Is.EqualTo(1f).Within(0.02f));
            Assert.That(meter.IsFull, Is.True);
        }

        [Test]
        public void Tick_WithoutThief_Decays()
        {
            var meter = new SuspicionMeter(FillTime, DecayRate);
            for (int i = 0; i < 30; i++) // 0.6s visible -> 0.5
                meter.Tick(Dt, thiefVisible: true);
            Assert.That(meter.Value, Is.EqualTo(0.5f).Within(0.02f));
            for (int i = 0; i < 10; i++) // 0.2s hidden -> -0.1
                meter.Tick(Dt, thiefVisible: false);
            Assert.That(meter.Value, Is.EqualTo(0.4f).Within(0.02f));
        }

        [Test]
        public void IsFull_TriggersOncePerFill()
        {
            var meter = new SuspicionMeter(FillTime, DecayRate);
            for (int i = 0; i < MathfRoundToTicks(FillTime) + 10; i++)
                meter.Tick(Dt, thiefVisible: true);
            Assert.That(meter.Value, Is.EqualTo(1f)); // clamped, not overflowing
            meter.Reset();
            Assert.That(meter.IsFull, Is.False);
        }

        [Test]
        public void CrossedInvestigateThreshold_FiresOncePerCrossing()
        {
            var meter = new SuspicionMeter(FillTime, DecayRate);
            bool fired = false;
            for (int i = 0; i < MathfRoundToTicks(FillTime * 0.6f); i++)
            {
                meter.Tick(Dt, thiefVisible: true);
                fired |= meter.CrossedInvestigateThreshold;
            }
            Assert.That(fired, Is.True, "threshold crossing should fire while filling past 0.5");

            // stays above threshold -> should not fire again
            bool firedAgain = false;
            for (int i = 0; i < 5; i++)
            {
                meter.Tick(Dt, thiefVisible: true);
                firedAgain |= meter.CrossedInvestigateThreshold;
            }
            Assert.That(firedAgain, Is.False);

            // decay below threshold then cross again -> fires again
            for (int i = 0; i < 40; i++)
                meter.Tick(Dt, thiefVisible: false);
            bool firedSecond = false;
            for (int i = 0; i < MathfRoundToTicks(FillTime * 0.6f); i++)
            {
                meter.Tick(Dt, thiefVisible: true);
                firedSecond |= meter.CrossedInvestigateThreshold;
            }
            Assert.That(firedSecond, Is.True);
        }

        [Test]
        public void Reset_ReturnsToZero()
        {
            var meter = new SuspicionMeter(FillTime, DecayRate);
            meter.Tick(0.5f, thiefVisible: true);
            meter.Reset();
            Assert.That(meter.Value, Is.EqualTo(0f));
            Assert.That(meter.CrossedInvestigateThreshold, Is.False);
        }

        private static int MathfRoundToTicks(float seconds) => (int)System.Math.Round(seconds / Dt);
    }
}
