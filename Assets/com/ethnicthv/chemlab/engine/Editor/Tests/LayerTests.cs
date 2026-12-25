using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class LayerTests
    {
        /// <param name="content"> Molecules with their liters, or moles for what is dissolved </param>
        private static (Mixture Mixture, float Volume) Create(params (Molecule Molecule, float Liters, float Moles)[] content)
        {
            var volume = 0f;
            foreach (var (molecule, liters, moles) in content)
                if (!molecule.IsSolid()) volume += liters + moles / molecule.GetPureConcentration();
            var mixture = Mixture.CreateMixture();
            foreach (var (molecule, liters, moles) in content)
                mixture.AddMoles(molecule, (liters * molecule.GetPureConcentration() + moles) / volume, out _);
            return (mixture, volume);
        }

        [Test]
        public void Toluene_FloatsOnWater()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Toluene, 0.05f, 0));
            var layers = mixture.FindLayers(volume);
            Assert.AreEqual(0.05f, layers.UpperVolume, 0.002f);
            Assert.AreEqual(0.1f, layers.LowerVolume, 0.002f);
            Assert.Greater(layers.Upper.GetMoles(Molecules.Toluene), 9);
            Assert.Greater(layers.Lower.GetMoles(Molecules.Water), 54);
        }

        [Test]
        public void Bromobenzene_SinksInWater()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Bromobenzene, 0.05f, 0));
            Assert.Greater(mixture.FindLayers(volume).Lower.GetMoles(Molecules.Bromobenzene), 9);
        }

        [Test]
        public void Ethanol_MixesWithWater([Values(0.01f, 0.1f, 1, 10)] float liters)
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Ethanol, liters, 0));
            Assert.IsNull(mixture.FindLayers(volume));
        }

        [Test]
        public void OneLiquid_HasNoLayers()
        {
            Assert.IsNull(Mixture.Pure(Molecules.Water).FindLayers(1));
            Assert.IsNull(Mixture.Pure(Molecules.Toluene).FindLayers(1));
            Assert.IsNull(Mixture.CreateMixture().FindLayers(1));
        }

        [Test]
        public void ALittleBenzene_DissolvesInWater()
        {
            var (mixture, volume) = Create((Molecules.Water, 1, 0), (Molecules.Benzene, 0.001f, 0));
            Assert.IsNull(mixture.FindLayers(volume));
        }

        [Test]
        public void Bromine_GoesIntoTheToluene()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Toluene, 0.1f, 0), (Molecules.Bromine, 0, 0.002f));
            var layers = mixture.FindLayers(volume);
            Assert.Greater(layers.Upper.GetMoles(Molecules.Bromine), 50 * layers.Lower.GetMoles(Molecules.Bromine));
        }

        [Test]
        public void Bromine_ColorsTheTolueneButNotTheWater()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Toluene, 0.1f, 0), (Molecules.Bromine, 0, 0.005f));
            var layers = mixture.FindLayers(volume);
            var upper = layers.Upper.GetLiquidColor();
            Assert.Greater(upper.r - upper.b, 0.3f);
            Assert.Greater(upper.a, layers.Lower.GetLiquidColor().a);
        }

        [Test]
        public void Salt_StaysInTheWater()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Toluene, 0.1f, 0),
                (Molecules.Copper2Ion, 0, 0.01f), (Molecules.Sulfate, 0, 0.01f));
            var layers = mixture.FindLayers(volume);
            Assert.AreEqual(0, layers.Upper.GetMoles(Molecules.Copper2Ion));
            Assert.AreEqual(0.01f, layers.Lower.GetMoles(Molecules.Copper2Ion) * layers.LowerVolume, 1E-5f);
        }

        [Test]
        public void Layers_KeepEverything()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Toluene, 0.07f, 0),
                (Molecules.Ethanol, 0.02f, 0), (Molecules.Phenol, 0, 0.01f), (Molecules.CalciumCarbonate, 0, 0.05f));
            var layers = mixture.FindLayers(volume);
            Assert.AreEqual(volume, layers.UpperVolume + layers.LowerVolume, 1E-5f);
            foreach (var molecule in mixture.GetMolecules())
                Assert.AreEqual(mixture.GetMoles(molecule) * volume,
                    layers.Upper.GetMoles(molecule) * layers.UpperVolume + layers.Lower.GetMoles(molecule) * layers.LowerVolume, 1E-4f);
            Assert.AreEqual(0, layers.Upper.GetMoles(Molecules.CalciumCarbonate));
        }

        [Test]
        public void BenzoicAcid_GoesIntoTheWaterWithABase()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.1f, 0), (Molecules.Toluene, 0.1f, 0),
                (Molecules.BenzoicAcid, 0, 0.005f));
            Assert.Greater(GetInOil(mixture.FindLayers(volume)), 0.0045f);
            mixture.AddMoles(Molecules.SodiumIon, 0.02f / volume, out _);
            mixture.AddMoles(Molecules.Hydroxide, 0.02f / volume, out _);
            for (var i = 0; i < 40; i++) mixture.Tick(out _);
            Assert.Less(GetInOil(mixture.FindLayers(volume)), 0.0005f);

            float GetInOil(LiquidLayers layers) => layers.Upper.GetMoles(Molecules.BenzoicAcid) * layers.UpperVolume;
        }

        // Measured with octanol
        [TestCase("linear:CCCCCC", 3.9f)]
        [TestCase("linear:CCCCO", 0.88f)]
        [TestCase("linear:CC(=O)C", -0.24f)]
        [TestCase("linear:CC(=O)OCC", 0.73f)]
        [TestCase("linear:CCOCC", 0.89f)]
        [TestCase("linear:CO", -0.77f)]
        public void Estimates_AreCloseToTheMeasuredOnes(string code, float measured)
        {
            var molecule = Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
            Assert.AreEqual(measured, Partition.Get(molecule), 0.8f);
        }

        [Test]
        public void Steam_BecomesWaterAndColdGasIsLost()
        {
            var gas = Mixture.CreateMixture();
            gas.SetTemperature(373.2f);
            gas.AddMoles(Molecules.Water, 0.5f, out _);
            gas.AddMoles(Molecules.CarbonDioxide, 0.5f, out _);
            var liquid = gas.Condense(2, 298.15f, out var volume);
            Assert.AreEqual(1, liquid.GetMoles(Molecules.Water) * volume, 0.001f);
            Assert.AreEqual(0.018f, volume, 0.0005f);
            //Note: only as much as this little water can hold
            Assert.AreEqual(Molecules.CarbonDioxide.GetGasSolubility(298.15f), liquid.GetMoles(Molecules.CarbonDioxide), 0.001f);
            Assert.AreEqual(298.15f, liquid.GetTemperature(), 0.01f);
        }

        [Test]
        public void Spirit_GivesStrongerSpirit()
        {
            var (mixture, volume) = Create((Molecules.Water, 0.05f, 0), (Molecules.Ethanol, 0.05f, 0));
            var received = Mixture.CreateMixture();
            var receivedVolume = 0f;
            for (var i = 0; i < 4000 && receivedVolume < 0.03f; i++)
            {
                mixture.Heat(75 / volume);
                mixture.DisturbEquilibrium();
                mixture.Tick(out _);
                var gas = mixture.ReleaseGas(ref volume, out var gasVolume);
                var liquid = gas?.Condense(gasVolume, 298.15f, out gasVolume);
                if (liquid == null) continue;
                receivedVolume += gasVolume;
                received = liquid;
            }

            Assert.AreEqual(0.03f, receivedVolume, 0.002f);
            //Note: there is water in it too, pure ethanol has 17
            Assert.That(received.GetMoles(Molecules.Ethanol), Is.InRange(12, 15.5f));
            Assert.That(mixture.GetTemperature(), Is.InRange(353.5f, 358));
        }
    }
}
