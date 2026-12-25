using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.equation;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// Some dry or damp solids that can be heated in the air, as in a crucible.
    /// </summary>
    public class SolidSample
    {
        private const double RoomTemperature = 298.15;

        // In J/(g.K) and J/g
        private const double WaterHeatCapacity = 4.18;
        private const double WaterEvaporation = 2257;
        private const double WaterBoilingPoint = 373.15;

        // Of the heat of a flame, the most goes away as light and with the hot air
        private const double KeptHeat = 0.12;
        private const double HottestFlame = OxideReductions.HottestFlame;

        // In moles, less than that is only the rounding
        private const float Smallest = 1E-6f;

        // Of everything that has the temperature of the solids, in J/K
        private double _capacity;

        // In moles for a second
        private double _gasFlow;

        private readonly Dictionary<Molecule, float> _solids = new();
        private readonly Dictionary<Molecule, float> _released = new();

        /// <summary> In moles </summary>
        public IReadOnlyDictionary<Molecule, float> Solids => _solids;

        /// <summary> The gases that left with the last step, in moles </summary>
        public IReadOnlyDictionary<Molecule, float> Released => _released;

        /// <summary> In kelvins </summary>
        public double Temperature { get; private set; } = RoomTemperature;

        /// <summary> In grams </summary>
        public float Water { get; private set; }

        /// <summary> What burns with a flame now, null if nothing does </summary>
        public Combustion Flame { get; private set; }

        /// <summary> What is led over the solids instead of the air, null if there is only air </summary>
        public Molecule Gas { get; private set; }

        /// <summary> Remembers what happens here, null if nobody wants to know </summary>
        public ReactionJournal Journal { get; set; }

        public bool IsEmpty => _solids.Count == 0;

        /// <summary> In grams, without the water </summary>
        public float Grams => _solids.Sum(entry => entry.Value * entry.Key.GetMass());

        public Molecule FindMain()
        {
            return _solids.OrderByDescending(entry => entry.Value * entry.Key.GetMass()).Select(entry => entry.Key).FirstOrDefault();
        }

        public void Add(Molecule solid, float moles, float water = 0)
        {
            if (moles <= 0) return;
            //Note: what is added is cold
            var added = solid.GetMolarHeatCapacity() * moles + WaterHeatCapacity * water;
            Temperature += (RoomTemperature - Temperature) * added / (_capacity + added);
            _capacity += added;
            Put(solid, moles);
            Water += water;
        }

        /// <summary>
        /// Lead a gas over the solids until it is stopped. It keeps the air away, so nothing burns. Hydrogen and carbon monoxide take the
        /// oxygen of hot oxides. What does not react leaves again, see <see cref="Released"/>.
        /// </summary>
        /// <param name="gas"> null to let the air come back </param>
        /// <param name="flow"> In moles for a second. A liter for a minute is about 0.0007 </param>
        public void LeadGas(Molecule gas, double flow)
        {
            Gas = flow > 0 ? gas : null;
            _gasFlow = Gas == null ? 0 : flow;
        }

        /// <summary> As if it had been left alone for a long time </summary>
        public void Cool()
        {
            Temperature = RoomTemperature;
        }

        private void Put(Molecule solid, float moles)
        {
            _solids[solid] = _solids.GetValueOrDefault(solid) + moles;
        }

        /// <returns> How many moles were there to take, and the grams of water that come with them </returns>
        public (float Moles, float Water) Take(Molecule solid, float moles)
        {
            if (!_solids.TryGetValue(solid, out var present)) return (0, 0);
            var part = present * solid.GetMass() / Grams;
            if (moles >= present - Smallest)
            {
                moles = present;
                _solids.Remove(solid);
            }
            else _solids[solid] = present - moles;

            var water = IsEmpty ? Water : Water * part * moles / present;
            Water -= water;
            return (moles, water);
        }

        public void Clear()
        {
            _solids.Clear();
            _released.Clear();
            Water = 0;
            Flame = null;
            LeadGas(null, 0);
        }

        /// <param name="seconds"> How long the step is, a small part of a second </param>
        /// <param name="power"> Of what heats it, in watts </param>
        /// <param name="hottest"> The temperature of what heats it, in kelvins </param>
        /// <param name="surroundings"> The temperature of the room, in kelvins </param>
        /// <param name="vesselCapacity"> The heat capacity of what it lies in, in J/K </param>
        /// <param name="conductance"> How much heat it loses to the room, in W/K </param>
        public void Step(double seconds, double power, double hottest, double surroundings, double vesselCapacity,
            double conductance)
        {
            _released.Clear();
            Flame = null;
            var capacity = vesselCapacity + WaterHeatCapacity * Water +
                           _solids.Sum(entry => entry.Key.GetMolarHeatCapacity() * entry.Value);
            _capacity = capacity;
            if (capacity <= 0)
            {
                if (Gas != null) Release(Gas, (float)(_gasFlow * seconds));
                return;
            }

            if (Temperature < hottest) Temperature = Math.Min(hottest, Temperature + power * seconds / capacity);
            //Note: never further than the temperature of the room
            var cooling = 1 - Math.Exp(-conductance * seconds / capacity);
            Temperature += (surroundings - Temperature) * cooling;

            DryUp(capacity);
            var solids = _solids.Keys.ToList();
            if (Gas != null) MeetGas(solids, seconds, capacity);
            foreach (var metal in solids.Where(solid => solid.IsMetal || solid == Molecules.Charcoal))
            {
                foreach (var other in solids.Where(solid => !solid.IsMetal && solid != metal)) React(HeatReactions.Find(metal, other), seconds, capacity);
            }

            foreach (var solid in solids) React(HeatReactions.Find(solid), seconds, capacity);
        }

        private void MeetGas(List<Molecule> solids, double seconds, double capacity)
        {
            var left = _gasFlow * seconds;
            foreach (var solid in solids)
            {
                if (HeatReactions.FindWithGas(solid, Gas) is not { } reaction || !_solids.TryGetValue(solid, out var present)) continue;
                var most = left * reaction.GetUsedPart(Temperature) / reaction.OtherCount;
                left -= Apply(reaction, Math.Min(reaction.GetSpeed(Temperature, present) * seconds, most), present, capacity) * reaction.OtherCount;
            }

            if (left > 0) Release(Gas, (float)left);
        }

        /// <summary>
        /// Whether glowing charcoal is there, which would take the oxygen of the air back from a metal at once.
        /// </summary>
        private bool IsKeptByCharcoal(HeatReaction burning)
        {
            return burning.Solid.IsMetal && _solids.ContainsKey(Molecules.Charcoal) &&
                   HeatReactions.Find(Molecules.Charcoal, burning.Products[0].Molecule) is { } back && Temperature >= back.LowestTemperature;
        }

        private void DryUp(double capacity)
        {
            if (Water <= 0 || Temperature <= WaterBoilingPoint) return;
            var grams = (float)Math.Min(Water, (Temperature - WaterBoilingPoint) * capacity / WaterEvaporation);
            Water -= grams;
            Temperature -= grams * WaterEvaporation / capacity;
            Release(Molecules.Water, grams / Molecules.Water.GetMass());
        }

        private void React(HeatReaction reaction, double seconds, double capacity)
        {
            if (reaction == null || !_solids.TryGetValue(reaction.Solid, out var present)) return;
            var (solid, other) = (reaction.Solid, reaction.Other);
            //Note: the melted slag of a thermite covers the metal, so that it does not burn
            if (reaction.NeedsAir && (Gas != null && Gas != Molecules.Oxygen || _solids.ContainsKey(HeatReactions.Slag) || IsKeptByCharcoal(reaction)))
                return;
            var otherMoles = 0f;
            if (other != null && !_solids.TryGetValue(other, out otherMoles)) return;

            var moles = reaction.GetSpeed(Temperature, present) * seconds;
            if (other != null) moles = Math.Min(moles, otherMoles / reaction.OtherCount);
            Apply(reaction, moles, present, capacity);
        }

        /// <param name="moles"> How much of the solid would react </param>
        /// <param name="present"> How much of it there is, in moles </param>
        /// <returns> How much of it did </returns>
        private double Apply(HeatReaction reaction, double moles, double present, double capacity)
        {
            if (moles <= 0) return 0;
            //Note: it cannot take more heat than there is above the temperature that it needs
            if (reaction.Enthalpy > 0)
                moles = Math.Min(moles, (Temperature - reaction.LowestTemperature) * capacity / (1000 * reaction.Enthalpy));
            if (moles <= 0) return 0;
            if (moles >= present - Smallest || present < 100 * Smallest && reaction.Other == null) moles = present;

            Journal?.Add(reaction, moles);
            Take(reaction.Solid, (float)moles);
            if (reaction.Other is { } other && other.IsSolid()) Take(other, (float)(moles * reaction.OtherCount));
            foreach (var (molecule, count) in reaction.Products)
            {
                if (molecule.IsSolid()) Put(molecule, (float)(moles * count));
                else Release(molecule, (float)(moles * count));
            }

            var heat = -1000 * reaction.Enthalpy * moles;
            //Note: nothing leaves with the hot air when the oxygen comes from an oxide
            if (reaction.NeedsAir) heat *= KeptHeat;
            var warmer = Temperature + heat / capacity;
            Temperature = heat > 0 ? Math.Max(Temperature, Math.Min(warmer, HottestFlame)) : warmer;
            if (reaction.Combustion is { HasFlame: true } flame && (Flame == null || Flame.Brightness < flame.Brightness))
                Flame = flame;
            return moles;
        }

        private void Release(Molecule gas, float moles)
        {
            _released[gas] = _released.GetValueOrDefault(gas) + moles;
        }
    }
}
