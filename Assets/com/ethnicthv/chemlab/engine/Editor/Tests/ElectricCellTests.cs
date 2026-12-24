using System;
using com.ethnicthv.chemlab.engine.electric;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ElectricCellTests
    {
        private const float SecondsPerTick = 0.05f;
        private const double Voltmeter = 1E7;
        private const double Coulombs = 96485;

        /// <summary> Two electrodes with their liquids, and the gas that left them </summary>
        private class Setup
        {
            public readonly Electrode Positive;
            public readonly Electrode Negative;
            public readonly Bottle At;
            public readonly Bottle Other;
            public readonly ElectricCell Cell;
            public double Charge;

            public Setup(Electrode positive, Bottle at, Electrode negative, Bottle other = null)
            {
                (Positive, Negative, At, Other) = (positive, negative, at, other ?? at);
                Cell = new ElectricCell(positive, negative);
            }

            public Setup Run(double voltage, double resistance, float seconds)
            {
                for (var i = 0; i < seconds / SecondsPerTick; i++)
                {
                    Cell.Step(At.Mixture, At.Volume, Other.Mixture, Other.Volume, voltage, resistance, SecondsPerTick);
                    Charge += Math.Abs(Cell.Current) * SecondsPerTick;
                    At.Wait(SecondsPerTick);
                    if (Other != At) Other.Wait(SecondsPerTick);
                }

                return this;
            }
        }

        private static Bottle Sulfate(Molecule metal, float moles = 1) => new((metal, moles), (Molecules.Sulfate, moles));

        private static Electrode Rod(Molecule metal) => Electrode.Create(metal, 1);

        private static Setup Daniell()
        {
            return new Setup(Rod(Molecules.Copper), Sulfate(Molecules.Copper2Ion), Rod(Molecules.Zinc), Sulfate(Molecules.ZincIon));
        }

        [Test]
        public void ZincAndCopper_HaveTheKnownVoltage()
        {
            Assert.AreEqual(1.10, Daniell().Run(0, Voltmeter, 1).Cell.Voltage, 0.01);
        }

        [Test]
        public void Voltage_ChangesWithTheConcentrations()
        {
            var setup = new Setup(Rod(Molecules.Copper), Sulfate(Molecules.Copper2Ion, 0.01f), Rod(Molecules.Zinc), Sulfate(Molecules.ZincIon));
            Assert.AreEqual(1.10 - 0.0592, setup.Run(0, Voltmeter, 1).Cell.Voltage, 0.012);
        }

        [Test]
        public void SameElectrodes_GiveNoVoltage()
        {
            var setup = new Setup(Rod(Molecules.Copper), Sulfate(Molecules.Copper2Ion), Rod(Molecules.Copper));
            Assert.AreEqual(0, setup.Run(0, Voltmeter, 1).Cell.Voltage, 0.001);
        }

        [Test]
        public void Battery_UsesTheZincThatItsChargeNeeds()
        {
            var setup = Daniell().Run(0, 5, 120);
            Assert.Less(setup.Cell.Current, -0.02);
            Assert.Less(setup.Cell.Voltage, 1.0);

            var moles = setup.Charge / Coulombs / 2;
            Assert.AreEqual(1 - moles, setup.Negative.GetMoles(Molecules.Zinc), moles * 0.02);
            Assert.AreEqual(1 + moles, setup.Positive.GetMoles(Molecules.Copper), moles * 0.02);
            Assert.AreEqual(0, setup.At.TotalCharge(), 0.0001f);
            Assert.AreEqual(0, setup.Other.TotalCharge(), 0.0001f);
        }

        [Test]
        public void Water_GivesTwiceAsMuchHydrogenAsOxygen()
        {
            var setup = new Setup(Electrode.CreateGraphite(), new Bottle((Molecules.SodiumIon, 1), (Molecules.Sulfate, 0.5f)),
                Electrode.CreateGraphite()).Run(12, 1, 300);
            var moles = setup.Charge / Coulombs;
            Assert.Greater(moles, 0.001);
            Assert.AreEqual(moles / 2, setup.At.Gas(Molecules.Hydrogen), moles * 0.02);
            Assert.AreEqual(moles / 4, setup.At.Gas(Molecules.Oxygen), moles * 0.02);
        }

        [Test]
        public void SmallVoltage_DoesNotSplitWater()
        {
            var setup = new Setup(Electrode.CreateGraphite(), new Bottle((Molecules.SodiumIon, 1), (Molecules.Sulfate, 0.5f)),
                Electrode.CreateGraphite()).Run(1, 1, 5);
            Assert.AreEqual(0, setup.Cell.Current, 0.00001);
        }

        [Test]
        public void PureWater_CarriesNearlyNoCurrent()
        {
            var setup = new Setup(Electrode.CreateGraphite(), new Bottle(), Electrode.CreateGraphite()).Run(12, 1, 1);
            Assert.Less(setup.Cell.Current, 0.0001);
        }

        [Test]
        public void SaltWater_BecomesBleach()
        {
            var setup = new Setup(Electrode.CreateGraphite(), new Bottle((Molecules.SodiumIon, 4), (Molecules.Chloride, 4)),
                Electrode.CreateGraphite()).Run(6, 1, 120);
            var moles = setup.Charge / Coulombs;
            Assert.Greater(moles, 0.0003);
            Assert.AreEqual(moles / 2, setup.At.Gas(Molecules.Hydrogen), moles * 0.02);
            Assert.AreEqual(moles / 2, setup.At.Moles(Molecules.Hypochlorite) + setup.At.Moles(Molecules.HypochlorousAcid), moles * 0.1);
        }

        [Test]
        public void SaltWaterInTwoVessels_KeepsTheChlorineFromTheBase()
        {
            Bottle Create() => new((Molecules.SodiumIon, 4), (Molecules.Chloride, 4));
            var setup = new Setup(Electrode.CreateGraphite(), Create(), Electrode.CreateGraphite(), Create()).Run(12, 1, 120);
            var moles = setup.Charge / Coulombs;
            Assert.Greater(setup.At.Moles(Molecules.Chlorine), moles / 4);
            Assert.AreEqual(moles, setup.Other.Moles(Molecules.Hydroxide), moles * 0.1);
        }

        [Test]
        public void CopperSulfate_WithGraphite_PlatesCopperAndBecomesAnAcid()
        {
            var setup = new Setup(Electrode.CreateGraphite(), Sulfate(Molecules.Copper2Ion), Electrode.CreateGraphite()).Run(3, 1, 120);
            var moles = setup.Charge / Coulombs;
            Assert.AreEqual(moles / 2, setup.Negative.GetMoles(Molecules.Copper), moles * 0.02);
            Assert.AreEqual(moles / 4, setup.At.Gas(Molecules.Oxygen), moles * 0.02);
            Assert.AreEqual(moles, setup.At.Moles(Molecules.Proton) + setup.At.Moles(Molecules.Hydrogensulfate), moles * 0.05);
            Assert.AreEqual(1 - moles / 2, setup.At.Moles(Molecules.Copper2Ion), 0.0003);
        }

        [Test]
        public void CopperSulfate_WithCopper_MovesTheCopperOnly()
        {
            var setup = new Setup(Rod(Molecules.Copper), Sulfate(Molecules.Copper2Ion), Electrode.CreateGraphite()).Run(1, 1, 60);
            var moles = setup.Charge / Coulombs / 2;
            Assert.AreEqual(1 - moles, setup.Positive.GetMoles(Molecules.Copper), moles * 0.02);
            Assert.AreEqual(moles, setup.Negative.GetMoles(Molecules.Copper), moles * 0.02);
            Assert.AreEqual(0, setup.At.Gas(Molecules.Oxygen), 0.000001f);
        }

        [Test]
        public void Zinc_KeepsIronFromDissolving()
        {
            Setup Create(double resistance) => new Setup(Rod(Molecules.Iron), new Bottle((Molecules.Proton, 1), (Molecules.Chloride, 1)),
                Rod(Molecules.Zinc)).Run(0, resistance, 20);
            var alone = 1 - Create(Voltmeter).Positive.GetMoles(Molecules.Iron);
            var together = 1 - Create(0.01).Positive.GetMoles(Molecules.Iron);
            Assert.Greater(alone, 0.000001);
            Assert.Less(together, alone / 5);
        }

        //Note: in S/cm, the published values at 25 degrees
        [TestCase(0.01f, 0.00141)]
        [TestCase(0.1f, 0.0129)]
        [TestCase(1, 0.1113)]
        public void PotassiumChloride_HasTheKnownConductivity(float moles, double conductivity)
        {
            var bottle = new Bottle((Molecules.PotassiumIon, moles), (Molecules.Chloride, moles)).Wait(1);
            Assert.AreEqual(conductivity, bottle.Mixture.GetConductivity(), conductivity * 0.1);
        }

        [Test]
        public void Conductivity_TellsStrongAndWeakAcidsApart()
        {
            var strong = new Bottle((Molecules.HydrochloricAcid, 0.1f)).Wait(1).Mixture.GetConductivity();
            var weak = new Bottle((Molecules.AceticAcid, 0.1f)).Wait(1).Mixture.GetConductivity();
            Assert.AreEqual(0.0391, strong, 0.003);
            Assert.AreEqual(0.00052, weak, 0.0001);
            Assert.AreEqual(5.5E-8, Mixture.Pure(Molecules.Water).GetConductivity(), 1E-8);
        }

        [Test]
        public void Chlorine_TakesTheElectronsOfBromide()
        {
            var bottle = new Bottle((Molecules.Chlorine, 0.02f), (Molecules.SodiumIon, 0.2f), (Molecules.Bromide, 0.2f)).Wait(60);
            Assert.AreEqual(0.02f, bottle.All(Molecules.Bromine), 0.002f);
        }
    }
}
