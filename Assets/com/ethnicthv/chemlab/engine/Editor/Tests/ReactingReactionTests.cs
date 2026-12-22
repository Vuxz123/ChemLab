using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ReactingReactionTests
    {
        [Test]
        public void Acid_RegistersAssociationReactionUnderTheAcidId()
        {
            // These two used to share the ID "y.association"
            Assert.IsTrue(ReactingReaction.Get("hydrochloric_acid.association")
                .ContainsProduct(Molecules.HydrochloricAcid));
            Assert.IsTrue(ReactingReaction.Get("hydrogensulfate.association")
                .ContainsProduct(Molecules.Hydrogensulfate));
        }
    }
}
