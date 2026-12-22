using com.ethnicthv.chemlab.engine.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group.detector;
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
        // The detecting program is a static singleton, so register only once per domain.
        private static bool _registered;

        [OneTimeSetUp]
        public void RegisterEngine()
        {
            if (_registered) return;
            _registered = true;

            Assert.IsNotNull(StaticReactions.SodiumDissolution);
            GroupDetectingProgram.Instance.RegisterDetector(new AlcoholGroupDetector());
            GroupDetectingProgram.Instance.RegisterDetector(new OrganicAcidDetector());
        }
    }
}
