using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SolidFormTests
    {
        private static readonly Molecule Aluminum = Molecules.Aluminum;

        private static Bottle InLye(SolidForm form, float moles = 0.01f)
        {
            var bottle = new Bottle((Molecules.SodiumIon, 2), (Molecules.Hydroxide, 2));
            bottle.Mixture.AddSolid(Aluminum, moles, form);
            return bottle;
        }

        //Note: measured at 295 K, the foil is gone after about 10 minutes and a sheet of half a millimeter takes hours:
        //https://www.scielo.br/j/bjce/a/P4rxjKkSHPxhBNSvLC9tHLQ/
        [Test]
        public void Aluminum_InLye_TakesAsLongAsMeasured()
        {
            Assert.Greater(InLye(SolidForm.Foil).Wait(180, 1).Moles(Aluminum), 0.004f);
            Assert.Less(InLye(SolidForm.Foil).Wait(780, 1).Moles(Aluminum), 0.0001f);
            Assert.Greater(InLye(SolidForm.Sheet).WaitHours(1.5f).Moles(Aluminum), 0.004f);
            Assert.Less(InLye(SolidForm.Sheet).WaitHours(5).Moles(Aluminum), 0.0001f);
        }

        [Test]
        public void Foil_DissolvesEvenlyAndGrainsGetSlower()
        {
            float SecondHalf(SolidForm form, float seconds)
            {
                var bottle = InLye(form, 0.001f).Wait(seconds, 0.5f);
                var first = 0.001f - bottle.Moles(Aluminum);
                return (0.001f - first - bottle.Wait(seconds, 0.5f).Moles(Aluminum)) / first;
            }

            Assert.AreEqual(1, SecondHalf(SolidForm.Foil, 120), 0.03f);
            Assert.Less(SecondHalf(SolidForm.Powder, 600), 0.6f);
        }

        [Test]
        public void SmallerPieces_AreFaster()
        {
            var left = new[] { SolidForm.Foil, SolidForm.Powder, SolidForm.Ribbon, SolidForm.Wire, SolidForm.Sheet, SolidForm.Granules }
                .Select(form => InLye(form).Wait(300, 1).Moles(Aluminum)).ToArray();
            Assert.That(left, Is.Ordered.Ascending);
        }

        [Test]
        public void Ions_ReachGranulesSlower()
        {
            float After(SolidForm form, float seconds)
            {
                var bottle = new Bottle((Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f)) { Stirring = 0 };
                bottle.Mixture.AddSolid(Molecules.Zinc, 0.05f, form);
                var surface = bottle.Mixture.GetSurface(Molecules.Zinc);
                return (float)(bottle.Wait(seconds).Moles(Molecules.Copper) / surface / seconds);
            }

            var (powder, granules) = (After(SolidForm.Powder, 5), After(SolidForm.Granules, 300));
            Assert.Greater(granules, 0);
            Assert.AreEqual(5.2f, powder / granules, 0.4f);
        }

        [Test]
        public void DifferentPieces_AddTheirSurfaces()
        {
            Mixture Create(params SolidForm[] forms)
            {
                var mixture = Mixture.Pure(Molecules.Water);
                foreach (var form in forms) mixture.AddSolid(Molecules.Zinc, 0.1f, form);
                return mixture;
            }

            var (foil, granules) = (Create(SolidForm.Foil), Create(SolidForm.Granules));
            var expected = foil.GetSurface(Molecules.Zinc) + granules.GetSurface(Molecules.Zinc);
            Assert.AreEqual(expected, Create(SolidForm.Foil, SolidForm.Granules).GetSurface(Molecules.Zinc), expected * 0.001);

            var (mixed, volume) = Mixture.Mix(new Dictionary<Mixture, float> { { foil, 1 }, { granules, 1 } });
            Assert.AreEqual(expected, mixed.GetSurface(Molecules.Zinc) * volume, expected * 0.001);
        }

        [Test]
        public void OnlyMetals_CanBeFlat()
        {
            CollectionAssert.AreEqual(SolidForm.All, SolidForm.FindFor(Molecules.Zinc));
            CollectionAssert.AreEqual(new[] { SolidForm.Powder, SolidForm.Granules }, SolidForm.FindFor(Molecules.CalciumCarbonate));
        }
    }
}
