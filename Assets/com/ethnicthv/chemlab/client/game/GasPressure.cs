using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// The pressure of the gas above a liquid. It depends on how fast the gas comes, and how fast it gets out through the
    /// opening. Pressures are in atmospheres, volumes in liters, temperatures in kelvins and openings in cm².
    /// </summary>
    public class GasPressure
    {
        // In L.atm/(mol.K) and J/(mol.K)
        private const double GasConstant = 0.082057;
        private const double GasConstantInJoules = 8.314;

        // How many liters leave in a second through a cm² with one atmosphere more inside: the law of Torricelli for air, and
        // the stream is thinner than the hole (0.6)
        private const double LitersPerSecond = 24.7;

        // Less than this cannot be felt, so the gas simply goes through
        private const double Noticeable = 0.001;

        // The pressure drops while the gas leaves
        private const int Steps = 8;

        // In moles
        private const double Smallest = 1E-9;

        private readonly Dictionary<Molecule, double> _held = new();
        private double _air;
        private double _kelvins = 298.15;

        public bool IsClosed { get; private set; }

        /// <summary> Of the gas inside, 1 is as much as outside </summary>
        public double Pressure { get; private set; } = 1;

        public double Overpressure => Math.Max(0, Pressure - 1);

        /// <summary> Put a stopper on. The air that is there stays in </summary>
        /// <param name="room"> How much room there is for the gas </param>
        public void Close(double room, double kelvins)
        {
            IsClosed = true;
            _air = room / (GasConstant * kelvins);
        }

        /// <returns> The gas that was held back, null if there was none </returns>
        public Mixture Open(out float volume)
        {
            IsClosed = false;
            Pressure = 1;
            return Release(1, out volume);
        }

        /// <param name="gas"> What comes in this step, null if nothing </param>
        /// <param name="opening"> Not used while it is closed </param>
        /// <param name="released"> What gets out, null if nothing does </param>
        public void Step(Mixture gas, float gasVolume, double seconds, double room, double kelvins, double opening,
            out Mixture released, out float releasedVolume)
        {
            (released, releasedVolume) = (null, 0);
            _kelvins = kelvins;
            var coming = gas == null ? 0 : gas.GetMixtureComposition().Sum(entry => (double)entry.Value) * gasVolume;
            var perMole = GasConstant * kelvins / room;
            if (!IsClosed && _held.Count == 0)
            {
                var needed = Math.Pow(coming * GasConstant * kelvins / seconds / (LitersPerSecond * opening), 2);
                if (needed < Noticeable)
                {
                    Pressure = 1 + needed;
                    (released, releasedVolume) = (gas, gasVolume);
                    return;
                }
            }

            var left = _held.Values.Sum();
            if (gas != null) Hold(gas, gasVolume);
            var held = _held.Values.Sum();
            if (IsClosed)
            {
                Pressure = (_air + held) * perMole;
                return;
            }

            for (var i = 0; i < Steps; i++)
            {
                //Note: the gas comes all the time, not at once
                left += coming / Steps;
                var over = left * perMole;
                var moles = LitersPerSecond * opening * Math.Sqrt(over) * (1 + over) / (GasConstant * kelvins);
                left = Math.Max(0, left - moles * seconds / Steps);
            }

            Pressure = 1 + left * perMole;
            if (held > left) released = Release(1 - left / held, out releasedVolume);
        }

        /// <summary>
        /// Take what becomes a liquid again after the gas has cooled down.
        /// </summary>
        /// <returns> null if there is nothing </returns>
        public Mixture Condense(double room, double kelvins, out float volume)
        {
            volume = 0;
            Dictionary<Molecule, double> drops = null;
            foreach (var (molecule, moles) in _held)
            {
                var most = GetMostPressure(molecule, kelvins) * room / (GasConstant * kelvins);
                if (moles - most > Smallest) (drops ??= new Dictionary<Molecule, double>())[molecule] = moles - most;
            }

            if (drops == null) return null;
            foreach (var (molecule, moles) in drops) Take(molecule, moles);
            volume = 1;
            return CreateGas(drops, kelvins);
        }

        /// <summary> With more than this it becomes a liquid, by the rule of Clausius and Clapeyron </summary>
        public static double GetMostPressure(Molecule molecule, double kelvins)
        {
            return Math.Exp(-molecule.GetLatentHeat() / GasConstantInJoules * (1 / kelvins - 1 / molecule.GetBoilingPoint()));
        }

        private void Hold(Mixture gas, float volume)
        {
            foreach (var (molecule, concentration) in gas.GetMixtureComposition())
                if (concentration > 0) _held[molecule] = _held.GetValueOrDefault(molecule) + concentration * (double)volume;
        }

        private Mixture Release(double part, out float volume)
        {
            volume = 0;
            if (_held.Count == 0 || part <= 0) return null;
            var gone = _held.ToDictionary(entry => entry.Key, entry => entry.Value * part);
            foreach (var (molecule, moles) in gone) Take(molecule, moles);
            volume = 1;
            return CreateGas(gone, _kelvins);
        }

        private void Take(Molecule molecule, double moles)
        {
            var left = _held[molecule] - moles;
            if (left > Smallest) _held[molecule] = left;
            else _held.Remove(molecule);
        }

        /// <returns> In one liter </returns>
        private static Mixture CreateGas(Dictionary<Molecule, double> content, double kelvins)
        {
            var gas = Mixture.CreateMixture();
            foreach (var (molecule, moles) in content) gas.AddMoles(molecule, (float)moles, out _);

            return gas.SetTemperature((float)kelvins);
        }
    }
}
