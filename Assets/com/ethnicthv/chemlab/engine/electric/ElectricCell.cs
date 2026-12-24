using System;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.electric
{
    /// <summary>
    /// Two electrodes that are connected by a wire, in the same liquid or in two that are connected by a salt bridge. It is
    /// a battery, an electrolysis or only a metal that corrodes: all of them follow from what each electrode can do.
    /// <para>
    /// It changes both liquids, so it has to run on the main thread, before they are simulated.
    /// </para>
    /// </summary>
    public sealed class ElectricCell
    {
        // The volts that can be between a liquid and an electrode, with some more than any source of a school
        private const double MaxPotential = 100;
        private const int Steps = 80;

        // Of the electrodes, in amperes for each volt more than a reaction needs
        private const double ElectrodeConductance = 5;

        // The same for hydrogen and oxygen, as they need more steps
        private const double BubbleConductance = 0.3;

        // The most that a mole for a liter can bring to an electrode, in amperes for each electron
        private const double ConcentrationCurrent = 5;

        // The part of what is there that can react in one step
        private const double LargestPart = 0.5;

        // An electrode that does nothing still has a potential somewhere, but this current is too small to notice
        private const double LeakConductance = 1E-9;

        // The first ones of all reactions, which only need water
        private const int WaterReactions = 2;

        // Compared to all of the ions. Smaller changes of them are kept until there are enough, as a Mixture takes them for
        // rounding errors
        private const double SmallestChange = 5E-6;

        // Of an ion that is used up, which does not wait for more
        private const double LargestWaitingPart = 0.1;

        // Between the electrodes in a liquid, in centimeters for a square centimeter
        private const double LiquidLength = 0.5;

        // In ohms
        private const double BridgeResistance = 10;

        private readonly Side _positive;
        private readonly Side _negative;

        /// <param name="positive"> The one at the positive end of the source, or of the voltmeter </param>
        public ElectricCell(Electrode positive, Electrode negative)
        {
            _positive = new Side(positive);
            _negative = new Side(negative);
        }

        /// <summary>
        /// In amperes, through the liquid from the positive electrode to the negative one. A battery makes it the other way
        /// round, so it is negative then.
        /// </summary>
        public double Current { get; private set; }

        /// <summary> In volts, between the electrodes. This is what a voltmeter shows </summary>
        public double Voltage { get; private set; }

        /// <summary>
        /// Let the current flow for some time.
        /// </summary>
        /// <param name="positive"> The liquid at the positive electrode </param>
        /// <param name="positiveVolume"> Its liters </param>
        /// <param name="negative"> The other one. There is a salt bridge between them, unless it is the same liquid </param>
        /// <param name="voltage"> Of the source, 0 if there is none </param>
        /// <param name="resistance"> Of everything outside of the liquids, in ohms. Very large for a voltmeter </param>
        public void Step(Mixture positive, float positiveVolume, Mixture negative, float negativeVolume, double voltage,
            double resistance, float seconds)
        {
            Current = 0;
            Voltage = 0;
            if (!_positive.Prepare(positive, positiveVolume, seconds) ||
                !_negative.Prepare(negative, negativeVolume, seconds)) return;

            var isSame = positive == negative;
            var liquid = isSame
                ? LiquidLength / positive.GetConductivity()
                : LiquidLength / 2 / positive.GetConductivity() + LiquidLength / 2 / negative.GetConductivity() + BridgeResistance;

            //Note: a higher potential makes the current larger at both electrodes, so there is only one that fits
            var (low, high) = (-MaxPotential - Math.Abs(voltage), MaxPotential + Math.Abs(voltage));
            for (var i = 0; i < Steps; i++)
            {
                var middle = (low + high) / 2;
                //Note: there is no number between them anymore
                if (middle == low || middle == high) break;
                var current = _positive.GetCurrent(middle);
                var other = middle + current * (liquid + resistance) - voltage;
                if (current + _negative.GetCurrent(other) > 0) high = middle;
                else low = middle;
            }

            var potential = (low + high) / 2;
            Current = _positive.GetCurrent(potential);
            Voltage = voltage - Current * resistance;

            _positive.React(potential, seconds);
            _negative.React(potential + Current * (liquid + resistance) - voltage, seconds);

            var heat = Current * Current * liquid * seconds;
            positive.Heat((float)(heat / 2 / positiveVolume));
            negative.Heat((float)(heat / 2 / negativeVolume));
            if (isSame) return;

            //Note: the ions of the bridge keep both liquids without a charge
            var charges = Current * seconds / (RedoxCouple.Faraday * 1000);
            _positive.Fill(charges);
            _negative.Fill(-charges);
        }

        /// <summary> An electrode with its liquid </summary>
        private sealed class Side
        {
            private readonly Electrode _electrode;

            private readonly double[] _potentials = new double[ElectrodeReaction.All.Count];
            private readonly double[] _overvoltages = new double[ElectrodeReaction.All.Count];

            // In amperes
            private readonly double[] _mostGiven = new double[ElectrodeReaction.All.Count];
            private readonly double[] _mostTaken = new double[ElectrodeReaction.All.Count];

            // Which reactions can go at least one way
            private readonly int[] _possible = new int[ElectrodeReaction.All.Count];
            private int _possibleCount;

            // In moles of each reaction that the ions did not take part in yet, see SmallestChange
            private readonly double[] _waiting = new double[ElectrodeReaction.All.Count];

            // The same for the salt bridge, in moles of electrons
            private double _waitingCharges;

            // In moles
            private double _ions;

            private Mixture _mixture;
            private float _volume;

            public Side(Electrode electrode)
            {
                _electrode = electrode;
            }

            /// <returns> Whether there is enough water for a current </returns>
            public bool Prepare(Mixture mixture, float volume, float seconds)
            {
                if (_mixture != mixture)
                {
                    Array.Clear(_waiting, 0, _waiting.Length);
                    _waitingCharges = 0;
                }

                _mixture = mixture;
                _volume = volume;
                if (mixture == null || volume <= 0 || !mixture.TryGetPH(out var ph)) return false;

                _ions = 0;
                foreach (var (molecule, moles) in mixture.GetMixtureComposition())
                {
                    if (molecule.IsIon()) _ions += (double)moles * volume;
                }

                _possibleCount = 0;
                for (var i = 0; i < _potentials.Length; i++)
                {
                    var reaction = ElectrodeReaction.All[i];
                    _mostGiven[i] = GetMostCurrent(reaction, false, seconds);
                    _mostTaken[i] = GetMostCurrent(reaction, true, seconds);
                    //Note: the others cannot go any way, and most of them are of metals that are not there. The ones of water
                    //always can
                    if (_mostGiven[i] <= 0 && _mostTaken[i] <= 0) continue;

                    _possible[_possibleCount++] = i;
                    _potentials[i] = reaction.GetPotential(mixture, ph);
                    _overvoltages[i] = reaction.GetOvervoltage(_electrode);
                }

                return true;
            }

            private double GetMostCurrent(ElectrodeReaction reaction, bool takesElectrons, float seconds)
            {
                var moles = reaction.GetPossibleMoles(_mixture, _volume, _electrode, takesElectrons, out var concentration);
                if (moles <= 0) return 0;
                return reaction.Electrons * Math.Min(ConcentrationCurrent * concentration,
                    LargestPart * moles * RedoxCouple.Faraday * 1000 / seconds);
            }

            /// <summary>
            /// In amperes, more than 0 if more electrons go to the electrode than leave it.
            /// </summary>
            public double GetCurrent(double potential)
            {
                var sum = 0.0;
                for (var i = 0; i < _possibleCount; i++) sum += GetCurrent(_possible[i], potential);
                for (var i = 0; i < WaterReactions; i++) sum += LeakConductance * (potential - _potentials[i]);
                return sum;
            }

            private double GetCurrent(int reaction, double potential)
            {
                var above = potential - _potentials[reaction];
                var conductance = ElectrodeReaction.All[reaction].IsOfWater ? BubbleConductance : ElectrodeConductance;
                var current = conductance * (Math.Abs(above) - _overvoltages[reaction]);
                var most = above > 0 ? _mostGiven[reaction] : _mostTaken[reaction];
                if (current <= 0 || most <= 0) return 0;
                //Note: near the most, a higher voltage hardly helps
                return Math.Sign(above) * current / (1 + current / most);
            }

            public void React(double potential, float seconds)
            {
                var heat = 0.0;
                for (var n = 0; n < _possibleCount; n++)
                {
                    var i = _possible[n];
                    var current = GetCurrent(i, potential);
                    if (current == 0) continue;

                    var reaction = ElectrodeReaction.All[i];
                    //Note: less than 0 if it takes electrons
                    var moles = current * seconds / (reaction.Electrons * RedoxCouple.Faraday * 1000);
                    ChangeOthers(reaction.Oxidized, moles);
                    ChangeOthers(reaction.Reduced, -moles);
                    _waiting[i] += moles;
                    if (IsEnough(reaction, _waiting[i]))
                    {
                        ChangeIons(reaction.Oxidized, _waiting[i]);
                        ChangeIons(reaction.Reduced, -_waiting[i]);
                        _waiting[i] = 0;
                    }

                    //Note: what the wire does not bring or take away is heat
                    heat += moles * (reaction.Enthalpy + reaction.Electrons * RedoxCouple.Faraday * potential) * 1000;
                }

                _mixture.Heat((float)(heat / _volume));
                _mixture.DisturbEquilibrium();
            }

            private bool IsEnough(ElectrodeReaction reaction, double moles)
            {
                if (Math.Abs(moles) * reaction.Electrons >= SmallestChange * _ions) return true;
                foreach (var (molecule, count) in moles > 0 ? reaction.Reduced : reaction.Oxidized)
                {
                    if (molecule.IsIon() && Math.Abs(moles) * count >=
                        LargestWaitingPart * _mixture.GetMoles(_mixture.FindSame(molecule)) * _volume) return true;
                }

                return false;
            }

            //Note: the water waits with the ions, there is so much of it that a small change would be lost too
            private static bool IsWaiting(Molecule molecule) => molecule.IsIon() || molecule == Molecules.Water;

            private void ChangeIons((Molecule Molecule, int Count)[] side, double moles)
            {
                foreach (var (molecule, count) in side)
                {
                    if (IsWaiting(molecule)) ChangeLiquid(molecule, moles * count);
                }
            }

            /// <summary> Change the metals and the gases </summary>
            private void ChangeOthers((Molecule Molecule, int Count)[] side, double moles)
            {
                foreach (var (molecule, count) in side)
                {
                    if (IsWaiting(molecule)) continue;
                    if (molecule.IsSolid()) _electrode.Add(molecule, moles * count);
                    else ChangeLiquid(molecule, moles * count);
                }
            }

            private void ChangeLiquid(Molecule molecule, double moles)
            {
                _mixture.AddMoles(_mixture.FindSame(molecule), (float)(moles / _volume), out _);
            }

            /// <summary> Take the ions of the salt bridge </summary>
            /// <param name="charges"> In moles of electrons that left the liquid, less than 0 if it got them </param>
            public void Fill(double charges)
            {
                _waitingCharges += charges;
                if (_waitingCharges == 0 || Math.Abs(_waitingCharges) < SmallestChange * _ions) return;
                ChangeLiquid(_waitingCharges > 0 ? Molecules.Nitrate : Molecules.PotassiumIon, Math.Abs(_waitingCharges));
                _waitingCharges = 0;
            }
        }
    }
}
