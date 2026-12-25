using System;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// What a strong acid gives to the air above it. In much water it is all ions, but a concentrated acid lets it go, and holds the
    /// water back. So a thin acid gets stronger when it boils and a concentrated one weaker, until both are the same.
    /// </summary>
    internal sealed class AcidFumes
    {
        // Less gives nothing that can be noticed. A part of the mass
        private const double LeastPart = 0.03;

        // How the pressure falls below the first row, as in the tables just above it
        private const double ThinPower = 3;

        private const double TorrPerAtmosphere = 760;
        private const double PartPrecision = 1E-7;

        // Table A2 of https://ordspub.epa.gov/ords/guideme_ext/guideme_ext/guideme/file/hydrochloric%20acid.pdf, from 1 to 15.88 moles
        // in a kilogram of water. The heat is from its columns of 20 and 30 degrees, the part of the water from its total pressures
        private static readonly AcidFumes Hydrochloric = new(Molecules.HydrochloricAcid, Molecules.Chloride, 293.15, false,
            new Row(0.0352, 1.49E-4, 71.2, 0.957), new Row(0.068, 9.44E-4, 69.4, 0.917), new Row(0.0986, 3.51E-3, 67.6, 0.865),
            new Row(0.1273, 0.0114, 65.8, 0.803), new Row(0.1542, 0.0333, 64, 0.736), new Row(0.1795, 0.0903, 62.2, 0.668),
            new Row(0.2034, 0.231, 60.4, 0.598), new Row(0.2258, 0.563, 58.6, 0.533), new Row(0.247, 1.295, 56.8, 0.471),
            new Row(0.2672, 2.83, 55, 0.412), new Row(0.2863, 5.86, 53.2, 0.358), new Row(0.3043, 11.75, 51.4, 0.311),
            new Row(0.3216, 22.25, 49.6, 0.271), new Row(0.3379, 41.1, 47.8, 0.234), new Row(0.3535, 72.2, 46, 0.2),
            new Row(0.3667, 114.8, 44.4, 0.182));

        // Perry's Chemical Engineers' Handbook, table 2-16, at 100 degrees: https://terpconnect.umd.edu/~nsw/chbe301/chap02.pdf. The
        // heat is from its rows of 50 and 100 degrees. The pressure of the pure acid at 100 degrees is estimated from the colder rows
        private static readonly AcidFumes Nitric = new(Molecules.NitricAcid, Molecules.Nitrate, 373.15, true,
            new Row(0.2, 1.87, 67, 0.888), new Row(0.25, 3.5, 66, 0.826), new Row(0.3, 6.05, 63.9, 0.763), new Row(0.35, 9.7, 62.9, 0.697),
            new Row(0.4, 15.5, 60.7, 0.632), new Row(0.45, 23, 56.8, 0.566), new Row(0.5, 34.2, 55.2, 0.504), new Row(0.55, 47, 52.6, 0.436),
            new Row(0.6, 69.5, 50.2, 0.375), new Row(0.65, 103, 46.8, 0.313), new Row(0.7, 152, 44.5, 0.253), new Row(0.8, 330, 41.8, 0.142),
            new Row(0.9, 675, 37.7, 0.046), new Row(1, 1144, 37.5, 0));

        // The same book, table 2-17, at 25 degrees, and the heat from there to 55 degrees. The heat of the row of 47.6 parts is chosen
        // so that it is the azeotrope, as nothing is measured near the boiling point. The first two rows are
        // estimated, and the water in the thin acid is taken from hydrochloric acid with as many moles
        private static readonly AcidFumes Hydrobromic = new(Molecules.HydrobromicAcid, Molecules.Bromide, 298.15, false,
            new Row(0.075, 1.5E-6, 76, 0.957), new Row(0.195, 6E-5, 76, 0.865), new Row(0.32, 0.0016, 75, 0.7),
            new Row(0.4, 0.013, 72, 0.51), new Row(0.476, 0.13, 69.1, 0.36), new Row(0.5, 0.37, 68, 0.263), new Row(0.52, 1.1, 60.4, 0.212),
            new Row(0.54, 3.2, 53.5, 0.178), new Row(0.56, 9.3, 46, 0.153), new Row(0.58, 27, 39.3, 0.119), new Row(0.6, 75, 33.7, 0.097));

        public static readonly AcidFumes[] All = { Hydrochloric, Nitric, Hydrobromic };

        /// <summary> As a gas, and what is left of it without its proton in the water </summary>
        public readonly Molecule Acid, Ion;

        /// <summary> Whether some of it stays a molecule in the liquid </summary>
        public readonly bool IsLiquid;

        private readonly double _temperature;
        private readonly Row[] _rows;

        private readonly struct Row
        {
            // Of the mass, only of the acid and the water
            public readonly double Part;

            // Of the acid in torr
            public readonly double Pressure;

            // In kJ for a mole
            public readonly double Enthalpy;

            // Of the vapor pressure of pure water
            public readonly double Water;

            public Row(double part, double pressure, double enthalpy, double water)
            {
                (Part, Pressure, Enthalpy, Water) = (part, pressure, enthalpy, water);
            }
        }

        private AcidFumes(Molecule acid, Molecule ion, double temperature, bool isLiquid, params Row[] rows)
        {
            (Acid, Ion, _temperature, IsLiquid, _rows) = (acid, ion, temperature, isLiquid, rows);
        }

        /// <returns> null if it is none of these acids </returns>
        public static AcidFumes Find(Molecule molecule)
        {
            foreach (var fumes in All)
            {
                if (fumes.Acid == molecule) return fumes;
            }

            return null;
        }

        /// <summary> The strongest acid that is known here, in moles for a gram of water. Water takes no more of the gas </summary>
        public double MostMolesForGram => _rows[^1].Part / (1 - _rows[^1].Part) / Acid.GetMass();

        /// <param name="part"> Of the mass that is acid, without other things than the water </param>
        /// <returns> In atmospheres, 0 for a thin acid </returns>
        public double GetPressure(double part, double temperature)
        {
            if (part < LeastPart) return 0;
            var (one, next, way) = FindRows(part);
            var torr = part < one.Part
                ? one.Pressure * Math.Pow(part / one.Part, ThinPower)
                : one.Pressure * Math.Pow(next.Pressure / one.Pressure, way);
            return torr / TorrPerAtmosphere * Math.Exp(GetEnthalpy(part) / ReactionEnergy.GasConstant * (1 / _temperature - 1 / temperature));
        }

        /// <returns> Which part of its vapor pressure the water in the acid still has. The acid holds it more than a salt does </returns>
        public double GetWaterPart(double part)
        {
            var (one, next, way) = FindRows(part);
            return part < one.Part ? 1 + (one.Water - 1) * part / one.Part : one.Water + (next.Water - one.Water) * way;
        }

        /// <summary>
        /// The other way around: how strong the acid is.
        /// </summary>
        /// <param name="waterPart"> See <see cref="GetWaterPart"/> </param>
        /// <returns> <see cref="double.NaN"/> if water has more than its whole vapor pressure, so all of it is a liquid already </returns>
        public double FindPart(double waterPart)
        {
            if (waterPart >= 1) return double.NaN;
            var (low, high) = (0.0, _rows[^1].Part);
            if (waterPart <= GetWaterPart(high)) return high;
            while (high - low > PartPrecision)
            {
                var middle = (low + high) / 2;
                if (GetWaterPart(middle) > waterPart) low = middle;
                else high = middle;
            }

            return high;
        }

        /// <returns> The heat that a mole takes when it leaves, in kJ </returns>
        public double GetEnthalpy(double part)
        {
            var (one, next, way) = FindRows(part);
            return one.Enthalpy + (next.Enthalpy - one.Enthalpy) * way;
        }

        private (Row One, Row Next, double Way) FindRows(double part)
        {
            var index = 0;
            while (index < _rows.Length - 2 && _rows[index + 1].Part < part) index++;
            var (one, next) = (_rows[index], _rows[index + 1]);
            return (one, next, Math.Clamp((part - one.Part) / (next.Part - one.Part), 0, 1));
        }
    }
}
