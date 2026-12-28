using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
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

        // About as many grams. Nobody hits them exactly, so they have to be weighed
        private static readonly (string Name, float Grams)[] Helpings = { ("a pinch", 0.5f), ("a spoonful", 5), ("a handful", 40) };
        private const float Inaccuracy = 0.25f;

        private readonly Substance _substance;
        private readonly Mixture _mixture;

        /// <summary> Of the pieces of a solid that are taken out </summary>
        public SolidForm Form { get; set; } = SolidForm.Powder;

        public SecretContents Secrets { get; }

        public SubstanceSupply(Substance substance)
        {
            _substance = substance;
            Secrets = new SecretContents(substance);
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

            //Note: less is poured by hand and read at the marks. The container may have changed while the options were open
            return new List<(string, Action)> { ("Fill up", () => PourInto(target, target.GetMaxVolume() - target.GetVolume())) };
        }

        private List<(string, Action)> GetSolidOptions(object target)
        {
            if (target is not ISolidContainer container) return CreateNote("Solids need a dish or a liquid");
            var molecule = _substance.Molecule;
            if (target is ISolidReceiver receiver && !receiver.CanReceive(molecule, out var problem)) return CreateNote(problem);
            if (target is not IMixtureContainer && !container.IsSolidEmpty() && !container.ContainsSolidMolecule(molecule))
                return CreateNote("There is another solid");
            return Helpings.Select(helping => ($"Add {helping.Name} of {Form.Name.ToLower()}", (Action)(() => Add(container, helping.Grams)))).ToList();
        }

        private void Add(ISolidContainer container, float grams)
        {
            container.AddSolidMolecule(_substance.Molecule, grams * GetInaccuracy() / _substance.Molecule.GetMass(), Form);
            (container as ISolidReceiver)?.Secrets?.Add(Secrets);
        }

        private void PourInto(IMixtureContainer target, float amount)
        {
            if (target.GetVolume() + amount > target.GetMaxVolume()) amount -= Rounding * target.GetMaxVolume();
            //Note: a big container takes more than a whole jar
            for (; amount > Volume; amount -= Volume) ((IMixtureContainer)this).TryPourInto(target, Volume);
            ((IMixtureContainer)this).TryPourInto(target, amount);
        }

        private static float GetInaccuracy() => UnityEngine.Random.Range(1 - Inaccuracy, 1 + Inaccuracy);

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
