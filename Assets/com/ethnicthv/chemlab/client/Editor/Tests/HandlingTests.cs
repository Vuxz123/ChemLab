using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary> Pouring liquids and moving solids by hand </summary>
    public class HandlingTests
    {
        private class Glass : IMixtureContainer
        {
            private readonly float _maxVolume;
            private Mixture _mixture;
            private float _volume;

            public Glass(float maxVolume, float volume)
            {
                _maxVolume = maxVolume;
                if (volume > 0) SetMixtureAndVolume(Mixture.Pure(Molecules.Water), volume);
            }

            public float GetMaxVolume() => _maxVolume;
            public float GetVolume() => _volume;
            public void SetVolume(float volume) => _volume = volume;
            public Mixture GetMixture() => _mixture;
            public void SetMixture(Mixture mixture) => _mixture = mixture;
            public void SetMixtureAndVolume(Mixture mixture, float volume) => (_mixture, _volume) = (mixture, volume);
            public (Mixture mixture, float volume) GetMixtureAndVolume() => (_mixture, _volume);
            public bool IsEmpty() => _mixture == null || _volume <= 0;
            public void Clear() => SetMixtureAndVolume(null, 0);
        }

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        [Test]
        public void Pour_StartsWithDropsAndGetsFaster()
        {
            Assert.That(Pouring.GetRate(0), Is.InRange(0.001f, 0.01f));
            Assert.Greater(Pouring.GetRate(1), 2 * Pouring.GetRate(0));
            Assert.Greater(Pouring.GetRate(2), Pouring.GetRate(1));
            Assert.AreEqual(Pouring.GetRate(20), Pouring.GetRate(30));
        }

        [Test]
        public void Pour_MovesTheVolume()
        {
            var (from, to) = (new Glass(1, 0.5f), new Glass(1, 0));
            Assert.AreEqual(0.2f, Pouring.Pour(from, to, 0.2f), 1E-5f);
            Assert.AreEqual(0.3f, from.GetVolume(), 1E-5f);
            Assert.AreEqual(0.2f, to.GetVolume(), 1E-5f);
        }

        [Test]
        public void Pour_StopsWhenOneIsEmptyOrTheOtherIsFull()
        {
            var (from, to) = (new Glass(1, 0.1f), new Glass(1, 0));
            Assert.AreEqual(0.1f, Pouring.Pour(from, to, 0.2f), 1E-5f);
            Assert.IsTrue(from.IsEmpty());
            Assert.AreEqual(0, Pouring.Pour(from, to, 0.2f));

            var small = new Glass(0.03f, 0);
            Pouring.Pour(to, small, 0.2f);
            Assert.AreEqual(0.03f, small.GetVolume(), 1E-4f);
            Assert.IsTrue(Pouring.IsFull(small));
            Assert.AreEqual(0, Pouring.Pour(to, small, 0.2f));
        }

        [Test]
        public void Portion_HoldsOneSolid()
        {
            var portion = new SolidPortion();
            Assert.IsTrue(portion.IsEmpty);
            Assert.IsTrue(portion.CanAdd(Molecules.Sodium));
            portion.AddGrams(Molecules.Sodium, 4);
            Assert.AreEqual(4, portion.Grams, 1E-3f);
            Assert.AreEqual(4 / Molecules.Sodium.GetMass(), portion.Moles, 1E-4f);
            Assert.IsTrue(portion.CanAdd(Molecules.Sodium));
            Assert.IsFalse(portion.CanAdd(Molecules.Zinc));
        }

        [Test]
        public void Portion_IsTakenWithItsWater()
        {
            var portion = new SolidPortion();
            portion.AddGrams(Molecules.Zinc, 4, 2);
            Assert.AreEqual(6, portion.Mass, 1E-3f);
            var part = portion.Take(1);
            Assert.AreEqual(1, part.Grams, 1E-3f);
            Assert.AreEqual(0.5f, part.Water, 1E-3f);
            Assert.AreEqual(4.5f, portion.Mass, 1E-3f);
            part = portion.Take(10);
            Assert.AreEqual(3, part.Grams, 1E-3f);
            Assert.IsTrue(portion.IsEmpty);
            Assert.AreEqual(0, portion.Mass);
        }

        [Test]
        public void Portion_DriesOnlyItsWater()
        {
            var portion = new SolidPortion();
            portion.AddGrams(Molecules.Zinc, 4, 2);
            portion.Dry(1.5f);
            Assert.AreEqual(4.5f, portion.Mass, 1E-3f);
            portion.Dry(1.5f);
            Assert.AreEqual(4, portion.Mass, 1E-3f);
        }

        [Test]
        public void Mixture_KnowsItsMass()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            Assert.AreEqual(1000, mixture.GetMassPerLiter(), 5);
            mixture.AddMoles(Molecules.Zinc, 1, out _);
            Assert.AreEqual(1000 + Molecules.Zinc.GetMass(), mixture.GetMassPerLiter(), 5);
        }

        [Test]
        public void Mixture_GivesItsSolidsAway()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            Assert.IsFalse(mixture.HasSolids());
            Assert.IsNull(mixture.FindMainSolid());
            mixture.AddMoles(Molecules.Zinc, 1, out _);
            Assert.AreEqual(Molecules.Zinc, mixture.FindMainSolid());

            var clear = mixture.CopyWithoutSolids();
            Assert.IsFalse(clear.HasSolids());
            Assert.AreEqual(mixture.GetMoles(Molecules.Water), clear.GetMoles(Molecules.Water));
            Assert.IsTrue(mixture.HasSolids());

            mixture.ScaleSolids(2);
            Assert.AreEqual(2, mixture.GetMoles(Molecules.Zinc), 1E-4f);
            Assert.AreEqual(0.5f, mixture.TakeSolid(Molecules.Zinc, 0.5f), 1E-4f);
            Assert.AreEqual(1.5f, mixture.GetMoles(Molecules.Zinc), 1E-4f);
            Assert.AreEqual(1.5f, mixture.TakeSolid(Molecules.Zinc, 5), 1E-4f);
            Assert.IsFalse(mixture.HasSolids());
        }
    }
}
