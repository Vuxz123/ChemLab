using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class GasTubeTests
    {
        private Mixture _received;
        private float _moles;

        private GasTube CreateTube() => new((gas, _) => _received = gas);

        [SetUp]
        public void SetUp()
        {
            _received = null;
        }

        [Test]
        public void Gas_GoesToTheOtherBottleOnce()
        {
            var (first, second) = (CreateTube(), CreateTube());
            var gas = Mixture.Pure(Molecules.CarbonDioxide);
            first.LeadTo(second);

            first.Put(gas, 1);
            Assert.IsNull(_received, "not before all of the bottles are simulated");
            Assert.AreSame(gas, first.Deliver());
            Assert.AreSame(gas, _received);

            _received = null;
            Assert.IsNull(first.Deliver());
            Assert.IsNull(_received);
        }

        [Test]
        public void SeveralGasesOfATick_GoTogether()
        {
            var (first, second) = (CreateTube(), new GasTube((gas, volume) => _moles = gas.GetMoles(Molecules.CarbonDioxide) * volume));
            var gas = Mixture.Pure(Molecules.CarbonDioxide);
            var other = Mixture.Pure(Molecules.CarbonDioxide);
            first.LeadTo(second);
            first.Put(gas, 1);
            first.Put(null, 0);
            first.Put(other, 2);
            first.Deliver();
            Assert.AreEqual(3 * gas.GetMoles(Molecules.CarbonDioxide), _moles, 0.001f);
        }

        [Test]
        public void Circle_IsNotPossible()
        {
            var (first, second, third) = (CreateTube(), CreateTube(), CreateTube());
            first.LeadTo(second);
            second.LeadTo(third);

            Assert.IsFalse(first.CanLeadTo(first));
            Assert.IsFalse(third.CanLeadTo(first));
            Assert.IsTrue(first.CanLeadTo(third));
        }

        [Test]
        public void ClosedTube_IsLeft()
        {
            var (first, second) = (CreateTube(), CreateTube());
            first.LeadTo(second);
            second.Close();

            Assert.IsFalse(first.IsConnected);
            first.Put(Mixture.Pure(Molecules.CarbonDioxide), 1);
            Assert.IsNull(first.Deliver());
            Assert.IsNull(_received);
        }

        [Test]
        public void Detach_ForgetsTheOtherBottle()
        {
            var (first, second) = (CreateTube(), CreateTube());
            first.LeadTo(second);
            first.Detach();
            Assert.IsFalse(first.IsConnected);
            Assert.IsNull(first.Target);
        }
    }
}
