using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class BottleGasTests
    {
        [Test]
        public void Escape_UntilNothingIsLeft_RemovesTheGas()
        {
            var gas = new BottleGas();
            gas.Add(Mixture.Pure(Molecules.Hydrogen), 0.03f);

            gas.Escape();
            Assert.IsTrue(gas.HasGas);

            gas.Escape();
            Assert.IsFalse(gas.HasGas);
            Assert.IsNull(gas.Mixture);
        }

        [Test]
        public void Add_ToExistingGas_KeepsBothGases()
        {
            var gas = new BottleGas();
            gas.Add(Mixture.Pure(Molecules.Hydrogen), 0.5f);

            gas.Add(Mixture.Pure(Molecules.Ammonia), 0.5f);

            Assert.Greater(gas.Mixture.GetMoles(Molecules.Hydrogen), 0f);
            Assert.Greater(gas.Mixture.GetMoles(Molecules.Ammonia), 0f);
        }
    }
}
