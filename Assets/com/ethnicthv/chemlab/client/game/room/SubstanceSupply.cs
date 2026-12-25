using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// The content of a jar. It never runs out, and nothing can be put into it.
    /// </summary>
    public class SubstanceSupply : IMixtureContainer
    {
        // In liters
        private const float Volume = 1;

        // The part of a volume that is lost when numbers are rounded
        private const float Rounding = 1E-6f;

        private static readonly int[] Milliliters = { 10, 50, 100, 250, 500 };
        private static readonly int[] Grams = { 1, 5, 20, 100 };

        private readonly Substance _substance;
        private readonly Mixture _mixture;

        /// <summary> Of the pieces of a solid that are taken out </summary>
        public SolidForm Form { get; set; } = SolidForm.Powder;

        public SubstanceSupply(Substance substance)
        {
            _substance = substance;
            if (!substance.IsSolid) _mixture = substance.CreateMixture();
        }

        /// <summary>
        /// What can be done with the jar over a tool.
        /// </summary>
        public List<(string name, Action onClick)> GetOptions(object target)
        {
            return _substance.IsSolid ? GetSolidOptions(target) : GetLiquidOptions(target as IMixtureContainer);
        }

        private List<(string, Action)> GetLiquidOptions(IMixtureContainer target)
        {
            if (target == null) return CreateNote("Liquids need a container");

            var room = target.GetMaxVolume() - target.GetVolume();
            //Note: a container that was filled up still has the rounding left
            if (room <= 2 * Rounding * target.GetMaxVolume()) return CreateNote("The container is full");

            var options = Milliliters.Where(amount => amount / 1000f <= room)
                .Select(amount => ($"Pour {amount} mL", (Action)(() => PourInto(target, amount / 1000f)))).ToList();
            options.Add(("Pour ...", () => OpenPouringPanel(target)));
            //Note: the container may have changed while the options were open
            options.Add(("Fill up", () => PourInto(target, target.GetMaxVolume() - target.GetVolume())));
            return options;
        }

        private List<(string, Action)> GetSolidOptions(object target)
        {
            if (target is not ISolidContainer container) return CreateNote("Solids need a dish or a liquid");
            var molecule = _substance.Molecule;
            if (target is ISolidReceiver receiver && !receiver.CanReceive(molecule, out var problem)) return CreateNote(problem);
            if (target is not IMixtureContainer && !container.IsSolidEmpty() && !container.ContainsSolidMolecule(molecule))
                return CreateNote("There is another solid");
            return Grams.Select(amount => ($"Add {amount} g of {Form.Name.ToLower()}",
                (Action)(() => container.AddSolidMolecule(molecule, amount / molecule.GetMass(), Form)))).ToList();
        }

        private void PourInto(IMixtureContainer target, float amount)
        {
            if (target.GetVolume() + amount > target.GetMaxVolume()) amount -= Rounding * target.GetMaxVolume();
            //Note: a big container takes more than a whole jar
            for (; amount > Volume; amount -= Volume) ((IMixtureContainer)this).TryPourInto(target, Volume);
            ((IMixtureContainer)this).TryPourInto(target, amount);
        }

        private void OpenPouringPanel(IMixtureContainer target)
        {
            UIManager.Instance.Utility.PouringPanelController.SetupPanel(this, target);
            UIManager.Instance.Utility.PouringPanelController.OpenPanel();
        }

        private static List<(string, Action)> CreateNote(string text)
        {
            return new List<(string, Action)> { (text, () => { }) };
        }

        public float GetMaxVolume() => Volume;
        public float GetVolume() => Volume;
        public Mixture GetMixture() => _mixture;
        public (Mixture mixture, float volume) GetMixtureAndVolume() => (_mixture, Volume);
        public bool IsEmpty() => false;

        public void SetVolume(float volume)
        {
        }

        public void SetMixture(Mixture mixture)
        {
        }

        public void SetMixtureAndVolume(Mixture mixture, float volume)
        {
        }

        public void Clear()
        {
        }
    }
}
