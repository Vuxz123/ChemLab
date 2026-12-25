using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class TitrationTests
    {
        private GameObject _stand;
        private GameObject _flask;
        private GameObject _pipet;
        private GameObject _dropper;

        [SetUp]
        public void SetUp()
        {
            _stand = Create("Titration Stand");
            _flask = Create("Small Erlenmeyer Flask");
            _pipet = Create("Pipet");
            _dropper = Create("Dropper");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var tool in new[] { _stand, _flask, _pipet, _dropper }) Object.DestroyImmediate(tool);
        }

        private static GameObject Create(string name)
        {
            return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab"));
        }

        private static BottleBehaviour Fill(GameObject tool, Substance substance, float volume)
        {
            var bottle = tool.GetComponentInChildren<BottleBehaviour>();
            bottle.SetMixtureAndVolume(substance.CreateMixture(), volume);
            return bottle;
        }

        private static Substance Find(string name)
        {
            return SubstanceTests.GetAll().Single(substance => substance.Name == name);
        }

        private static GameObject Part(GameObject tool) => tool.transform.GetChild(0).gameObject;

        [Test]
        public void Buret_HoldsFiftyMilliliters()
        {
            Assert.AreEqual(0.05f, _stand.GetComponentInChildren<BottleBehaviour>().GetMaxVolume(), 1E-6f);
        }

        [Test]
        public void Marks_AreWhereTheLiquidStands()
        {
            var vessel = _stand.GetComponentInChildren<Vessel>();
            foreach (var mark in new[] { 0, 10, 20, 30, 40, 50 })
            {
                var height = vessel.Shape.FindHeight(Vessel.FullPart * (1 - mark / 50f));
                Assert.AreEqual(height, Part(_stand).transform.Find($"Mark {mark}").localPosition.y, 0.01f);
            }
        }

        [Test]
        public void Tip_IsAboveTheFlask()
        {
            var plate = _stand.GetComponentInChildren<ToolSlot>();
            Assert.IsTrue(plate.Fits(_flask.transform));
            plate.Put(_flask.transform);
            Assert.Greater(Part(_stand).transform.Find("Tip").position.y, ToolBox.GetBounds(_flask.transform).max.y + _flask.transform.position.y);
        }

        [Test]
        public void Plate_RefusesWhatIsHigherThanTheTip()
        {
            var tall = Create("Florence Flask");
            Assert.IsFalse(_stand.GetComponentInChildren<ToolSlot>().Fits(tall.transform));
            Object.DestroyImmediate(tall);
        }

        [Test]
        public void Tap_OpensOnlyWithSomethingBelow()
        {
            Fill(_stand, Find("0.100 M Sodium Hydroxide"), 0.05f);
            var buret = _stand.GetComponentInChildren<Buret>();
            Assert.IsNull(buret.GetOperation());
            buret.Operate();
            Assert.IsFalse(buret.IsOpen);

            _stand.GetComponentInChildren<ToolSlot>().Put(_flask.transform);
            Assert.IsNotNull(buret.GetOperation());
            buret.Operate();
            Assert.IsTrue(buret.IsOpen);
            buret.Operate();
            Assert.IsFalse(buret.IsOpen);
        }

        [Test]
        public void OneDrop_IsATwentiethOfAMilliliter()
        {
            var bottle = Fill(_stand, Find("0.100 M Sodium Hydroxide"), 0.05f);
            _stand.GetComponentInChildren<ToolSlot>().Put(_flask.transform);
            var buret = _stand.GetComponentInChildren<Buret>();
            StringAssert.StartsWith("0.00 mL", buret.GetReading());
            for (var i = 0; i < 2; i++) buret.LetOneDropFall();
            Assert.AreEqual(0.0001f, _flask.GetComponentInChildren<BottleBehaviour>().GetVolume(), 1E-6f);
            Assert.AreEqual(0.0499f, bottle.GetVolume(), 1E-6f);
            StringAssert.StartsWith("0.10 mL", buret.GetReading());
        }

        [Test]
        public void Scale_CanBeReadWhileLookingAtTheFlask()
        {
            Fill(_stand, Find("0.100 M Sodium Hydroxide"), 0.04f);
            StringAssert.DoesNotContain("on the scale", ToolDescription.Get(Part(_flask)));
            _stand.GetComponentInChildren<ToolSlot>().Put(_flask.transform);
            StringAssert.Contains("Titration Stand(Clone): 10.00 mL on the scale", ToolDescription.Get(Part(_flask)));
        }

        [Test]
        public void Flask_IsUsedAtItsOwnTopWhenItIsInTheStand()
        {
            _stand.GetComponentInChildren<ToolSlot>().Put(_flask.transform);
            Physics.SyncTransforms();
            var flask = HandPlacement.FindPoint(Part(_flask), HandPose.Dip);
            var buret = HandPlacement.FindPoint(Part(_stand), HandPose.Tilt);
            Assert.AreEqual(ToolPlace.GetTop(Part(_flask)), flask);
            Assert.Greater(buret.y, flask.y + 3);
        }

        [Test]
        public void Pipet_TakesExactlyWhatItIsSetTo()
        {
            var pipet = _pipet.GetComponentInChildren<Pipet>();
            pipet.GetOptions().Single(option => option.name == "Set to 5 mL").onClick();
            var bottle = Fill(_flask, Find("0.100 M Hydrochloric Acid"), 0.1f);
            for (var i = 0; i < 60; i++) pipet.Use(Part(_flask), 0.05f, i * 0.05f);
            Assert.AreEqual(0.005f, pipet.Content.GetVolume(), 1E-6f);
            Assert.AreEqual(0.095f, bottle.GetVolume(), 1E-6f);

            bottle.Clear();
            Assert.AreEqual("Let it out", pipet.GetUse(Part(_flask), out _));
            for (var i = 0; i < 60; i++) pipet.Use(Part(_flask), 0.05f, i * 0.05f);
            Assert.AreEqual(0.005f, bottle.GetVolume(), 1E-6f);
            Assert.IsTrue(pipet.Content.IsEmpty());
        }

        [Test]
        public void Dropper_GivesOneDropForAClick()
        {
            var dropper = _dropper.GetComponentInChildren<Pipet>();
            ((IMixtureContainer)dropper.Content).AddMixture(Find("Phenolphthalein").CreateMixture(), 0.001f);
            var bottle = Fill(_flask, Find("0.100 M Sodium Hydroxide"), 0.02f);
            Assert.AreEqual("Add drops", dropper.GetUse(Part(_flask), out _));
            dropper.Use(Part(_flask), 0.02f, 0);
            dropper.Use(Part(_flask), 0.02f, 0.02f);
            Assert.AreEqual(0.02005f, bottle.GetVolume(), 1E-6f);
            Assert.Greater(bottle.GetMixture().GetIndicator(Indicator.Phenolphthalein), 0);
        }

        [Test]
        public void UnknownAcid_KeepsItsSecret()
        {
            var acid = Find("Unknown Acid");
            Assert.AreSame(acid, Find("Unknown Acid"));
            var moles = acid.CreateMixture().GetMoles(Molecules.Proton);
            Assert.That(moles, Is.InRange(0.06f, 0.18f));
            StringAssert.StartsWith($"{moles:0.000} M", acid.Secret);
            Assert.IsNull(Find("0.100 M Hydrochloric Acid").Secret);
        }

        [Test]
        public void EveryIndicator_HasAJar()
        {
            foreach (var indicator in Indicator.All)
                Assert.Greater(Find(indicator.Name).CreateMixture().GetIndicator(indicator), 0);
        }
    }
}
