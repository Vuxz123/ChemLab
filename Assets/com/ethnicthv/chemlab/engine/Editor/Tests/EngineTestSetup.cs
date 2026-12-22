using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    /// <summary>
    /// Registers what ChemLabEngine registers when the game starts.
    /// </summary>
    [SetUpFixture]
    public class EngineTestSetup
    {
        [OneTimeSetUp]
        public void RegisterEngine()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }
    }
}
