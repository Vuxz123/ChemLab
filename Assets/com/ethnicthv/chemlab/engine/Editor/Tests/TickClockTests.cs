using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class TickClockTests
    {
        private static int Count(TickClock clock, int framesPerSecond, int seconds)
        {
            var ticks = 0;
            for (var i = 0; i < framesPerSecond * seconds; i++) ticks += clock.Advance(1f / framesPerSecond);
            return ticks;
        }

        [TestCase(10)]
        [TestCase(30)]
        [TestCase(50)]
        [TestCase(60)]
        [TestCase(144)]
        public void Advance_AnyFrameRate_GivesTwentyTicksASecond(int framesPerSecond)
        {
            Assert.AreEqual(1200, Count(new TickClock(), framesPerSecond, 60), 1);
        }

        [Test]
        public void Advance_VeryLongFrame_DoesOnlyAFewTicks()
        {
            var clock = new TickClock();

            Assert.AreEqual(TickClock.MaxTicksPerFrame, clock.Advance(5));
            Assert.AreEqual(0, clock.Advance(0.01f), "the rest of the long frame is not made up for later");
        }

        [TearDown]
        public void TearDown()
        {
            TickClock.Reset();
        }

        [TestCase(1, 1)]
        [TestCase(60, 1)]
        [TestCase(3600, 18)]
        public void FasterTime_IsDoneInSteps(float speed, int expected)
        {
            TickClock.Speed = speed;
            Assert.AreEqual(expected, TickClock.GetSteps(out var seconds));
            Assert.AreEqual(speed * TickClock.SecondsPerTick, expected * seconds, 0.001f);

            TickClock.CountTick();
            Assert.AreEqual(speed * TickClock.SecondsPerTick, TickClock.LabTime, 0.001);
        }

        [Test]
        public void Speed_StaysInItsLimits()
        {
            TickClock.Speed = 0;
            Assert.AreEqual(1, TickClock.Speed);
            TickClock.Speed = 1E6f;
            Assert.AreEqual(TickClock.FastestSpeed, TickClock.Speed);
        }

        [Test]
        public void Advance_NoTime_DoesNotTick()
        {
            Assert.AreEqual(0, new TickClock().Advance(0));
        }
    }
}
