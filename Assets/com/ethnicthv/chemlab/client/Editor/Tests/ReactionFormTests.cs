using System;
using System.Linq;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// A reaction that is made here would stay in the other tests, so only what is refused is tried.
    /// </summary>
    public class ReactionFormTests
    {
        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        private static ReactionForm.Part Part(string id, string ratio = "1", string order = "1")
        {
            return new ReactionForm.Part { Compound = id, Ratio = ratio, Order = order };
        }

        private static ReactionForm CreateForm()
        {
            return new ReactionForm
            {
                Id = "form_reaction",
                Reactants = new[] { Part("water") },
                Products = new[] { Part("hydroxide"), Part("proton") }
            };
        }

        private static (Molecule, string) Find(string id)
        {
            return Molecule.IsMolecule(id) ? (Molecule.GetMolecule(id), null) : (null, UiText.NoSuchCompound);
        }

        private static void AssertRefused(ReactionForm form, string field, string error)
        {
            Assert.IsFalse(form.TryCreate(Find, out var reaction, out var errors));
            Assert.IsNull(reaction);
            Assert.AreEqual($"{field}: {error}", string.Join("; ", errors.Select(entry => $"{entry.Key}: {entry.Value}")));
            Assert.IsFalse(ReactingReaction.GetAllReactions().Any(other => other.GetId() == "form_reaction"));
        }

        [Test]
        public void MissingPart_TellsWhichOne()
        {
            var form = new ReactionForm();
            Assert.IsFalse(form.TryCreate(Find, out _, out var errors));

            Assert.AreEqual(UiText.IsMissing, errors[nameof(ReactionForm.Id)]);
            Assert.AreEqual(UiText.NoReactants, errors[nameof(ReactionForm.Reactants)]);
            Assert.AreEqual(UiText.NoProducts, errors[nameof(ReactionForm.Products)]);
        }

        [Test]
        public void Id_OfAnotherReaction_IsRefused()
        {
            var known = ReactingReaction.GetAllReactions().First();
            var form = CreateForm();
            form.Id = known.GetId();

            AssertRefused(form, nameof(ReactionForm.Id), UiText.IdIsTaken);
            Assert.AreSame(known, ReactingReaction.Get(known.GetId()));
        }

        [TestCase("0")]
        [TestCase("1.5")]
        [TestCase("x")]
        public void Count_ThatIsNotWhole_IsRefusedAtItsLine(string ratio)
        {
            var form = CreateForm();
            form.Products = new[] { Part("hydroxide"), Part("proton", ratio) };
            AssertRefused(form, "Products.1.Ratio", UiText.NotAWholeNumber(1));
        }

        [Test]
        public void Compound_ThatIsUnknownOrMissing_IsRefusedAtItsLine()
        {
            var form = CreateForm();
            form.Reactants = new[] { Part("no_such_molecule") };
            AssertRefused(form, "Reactants.0.Compound", UiText.NoSuchCompound);

            form.Reactants = new[] { Part(" ") };
            AssertRefused(form, "Reactants.0.Compound", UiText.IsMissing);
        }

        [Test]
        public void Compound_ThatIsThereTwice_IsRefused()
        {
            var form = CreateForm();
            form.Products = form.Products.Append(Part("proton")).ToArray();
            AssertRefused(form, "Products.2.Compound", UiText.IsThereTwice);

            form = CreateForm();
            form.Catalysts = new[] { Part("water") };
            AssertRefused(form, "Catalysts.0.Compound", UiText.IsThereTwice);
        }

        [Test]
        public void Properties_ThatAreWrong_AreNotIgnored()
        {
            var form = CreateForm();
            form.EnthalpyChange = "warm";
            AssertRefused(form, nameof(ReactionForm.EnthalpyChange), UiText.NotANumber);
        }

        [Test]
        public void Charges_ThatDoNotMatch_TellTheReason()
        {
            var form = CreateForm();
            form.Products = new[] { Part("proton") };
            AssertRefused(form, ReactionForm.Whole, "Reactions must conserve charge or be reduction half-Reactions.");
        }
    }
}
