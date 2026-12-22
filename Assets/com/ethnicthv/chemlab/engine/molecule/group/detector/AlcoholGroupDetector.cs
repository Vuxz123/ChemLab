using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.molecule.group.detector
{
    public class AlcoholGroupDetector : IGroupDetector
    {
        public bool ShouldApplyGroup(DetectingContext context, out IFunctionalGroup[] anchorAtom)
        {
            anchorAtom = Hydroxyl.FindAll(context)
                .Where(hydroxyl => hydroxyl.CarbonylOxygen == null)
                .Select(hydroxyl => (IFunctionalGroup)new AlcoholFunctionalGroup(hydroxyl.Oxygen, hydroxyl.Hydrogen))
                .ToArray();
            return anchorAtom.Length > 0;
        }

        public MoleculeGroup GetGroup()
        {
            return MoleculeGroup.Alcohol;
        }
    }
}
