using System;
using com.ethnicthv.chemlab.client.ui.menu.newreaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class ReactionFormTests
    {
        private static ReactionForm CreateForm()
        {
            return new ReactionForm
            {
                Id = "form_reaction",
                Reactants = new[] { ("water", 1, 1) },
                Products = new[] { ("hydroxide", 1), ("proton", 1) },
                Catalysts = Array.Empty<(string, int)>()
            };
        }

        [Test]
        public void TryCreateBuilder_CompleteForm_IsAccepted()
        {
            Assert.IsTrue(CreateForm().TryCreateBuilder(out var builder, out var error));

            Assert.IsNotNull(builder);
            Assert.IsNull(error);
        }

        [Test]
        public void TryCreateBuilder_MissingPart_TellsWhichOne()
        {
            var noId = CreateForm();
            noId.Id = "";
            var noReactant = CreateForm();
            noReactant.Reactants = Array.Empty<(string, int, int)>();
            var noProduct = CreateForm();
            noProduct.Products = Array.Empty<(string, int)>();

            noId.TryCreateBuilder(out _, out var idError);
            noReactant.TryCreateBuilder(out _, out var reactantError);
            noProduct.TryCreateBuilder(out _, out var productError);

            Assert.AreEqual(("Reaction ID is empty", "No reactants", "No products"),
                (idError, reactantError, productError));
        }
    }
}
