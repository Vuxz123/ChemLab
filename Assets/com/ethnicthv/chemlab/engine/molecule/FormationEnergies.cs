using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// Published energies of inorganic substances, see <see cref="FormationEnergy"/>. The ones that the game does not
    /// register are here too, as a player can make them.
    /// <para>
    /// Ions are from the CODATA key values, with the Gibbs energy calculated from their entropy. The ones that are not
    /// there (Ba, Sr, Fe, Ni, Co, Mn and sulfide), the gases and the
    /// pure acids are from appendix G of OpenStax Chemistry 2e. Solids are from there or
    /// from the tables of Wikipedia. Do not take calcium carbonate from OpenStax: its value is wrong by 48 kJ, nor sodium
    /// nitrate from Wikipedia: it is wrong by 43 kJ. The sulfites are the usual values, and they agree with the acidity of
    /// sulfur dioxide.
    /// </para>
    /// </summary>
    public static class FormationEnergies
    {
        private const string Sulfate = "O^-1S(=O)(=O)O^-1";
        private const string Carbonate = "O^-1C(=O)O^-1";
        private const string Nitrate = "O^-1N^1(=O)O^-1";
        private const string Hydroxide = "HO^-1";

        private static readonly Dictionary<string, (double? Enthalpy, double? Gibbs)> Energies =
            new (string Code, double? Enthalpy, double? Gibbs)[]
            {
                // Elements that are not metals, and water
                ("HH", 0, 0), ("BrBr", 0, 0), ("ClCl", 0, 0), ("HOH", -285.83, -237.14),

                // Gases, and acids that did not lose a proton yet
                ("N*=O", 90.25, 87.60), ("O=N*=O", 33.20, 51.30), ("O=S=O", -296.81, -300.1),
                ("O=C=O", -393.51, -394.36), ("HON^1(=O)O^-1", -174.1, -80.7), ("OS(=O)(=O)O", -813.99, -690.00),
                ("ClH", -92.31, -95.30), ("HBr", -36.3, -53.43), ("N", -45.9, -16.5),

                ("O=O", 0, 0), ("S**", 0, 0), ("C****", 0, 0), ("N#N", 0, 0),
                ("C**=O", -110.52, -137.15), ("N^-1=N^1=O", 81.6, 103.7),

                // Read from the tables of the NBS, technical notes 270-3 and 270-4. Iodine is the one in water, as it is never a
                // crystal here. These are not from there, and were not compared to a source: bromate, the chromium ion, and the
                // Gibbs energy of thiosulfate and tetrathionate
                ("II", 22.6, 16.40), ("II^-1I", -51.5, -51.4), ("O=I(=O)O^-1", -221.3, -128.0), ("O=Br(=O)O^-1", -67.07, 18.60),
                ("O=Mn(=O)(=O)O^-1", -541.4, -447.2), ("O^-1Cr(=O)(=O)O^-1", -881.15, -727.85),
                ("O^-1Cr(=O)(=O)OCr(=O)(=O)O^-1", -1490.3, -1301.2), ("Cr^3", -256.0, -215.5),
                ("O^-1S(=S)(=O)O^-1", -652.3, -522.5), ("O^-1S(=O)(=O)SSS(=O)(=O)O^-1", -1224.2, -1040.4),
                ("Cu^1", 71.67, 50.00), ("Cu^1.I^-1", -67.8, -69.5),
                //Note: calculated from the constants and enthalpies of minteq.v4.dat of PHREEQC and the ions here
                ("Cu^1.Cl^-1", -138.1, -119.6), ("Cu^1.Br^-1", -104.6, -101.3),
                ("OO", -191.17, -134.10), ("OO^-1", -160.33, -67.36), ("IO^-1", -107.5, -38.5),
                ("Mn^4.O^-2.O^-2", -520.0, -465.2), ("O^-1Mn(=O)(=O)O^-1", -652.7, -500.8),
                ("Cu^1.Cu^1.O^-2", -168.6, -146.0), ("S", -20.6, -33.6), ("S^-1", -17.6, 12.1),

                // Calculated from the constants and enthalpies of llnl.dat of PHREEQC: https://github.com/usgs-coupled/phreeqc3
                ("ON=O", -119.38, -50.6), ("O=NO^-1", -104.6, -32.2), ("O=Cl(=O)O^-1", -103.97, -7.9),

                // Positive ions
                ("H^1", 0, 0), ("Li^1", -278.47, -292.92), ("Na^1", -240.34, -261.95), ("K^1", -252.14, -282.51),
                ("Rb^1", -251.12, -284.01), ("Cs^1", -258.00, -291.46), ("Ag^1", 105.79, 77.10),
                ("N^1", -133.26, -79.40), ("Mg^2", -467.00, -455.38), ("Ca^2", -543.00, -552.81),
                ("Sr^2", -545.8, -557.3), ("Ba^2", -537.6, -560.8), ("Mn^2", -220.8, -228.1), ("Fe^2", -89.1, -78.90),
                ("Co^2", -67.4, -51.5), ("Ni^2", -64.0, -46.4), ("Cu^2", 64.90, 65.04), ("Zn^2", -153.39, -147.20),
                ("Cd^2", -75.92, -77.73), ("Sn^2", -8.90, -27.62), ("Pb^2", 0.92, -24.24), ("Hg^2", 170.21, 164.67),
                ("Al^3", -538.40, -491.51), ("Fe^3", -48.5, -4.7),

                // Negative ions
                (Hydroxide, -230.01, -157.22), ("F^-1", -335.35, -281.52), ("Cl^-1", -167.08, -131.22),
                ("Br^-1", -121.41, -103.85), ("I^-1", -56.78, -51.72), ("S^-2", 41.8, 83.7),
                (Sulfate, -909.34, -744.00), ("OS(=O)(=O)O^-1", -886.90, -755.32), (Nitrate, -206.85, -110.79),
                ("OCl", -120.9, -79.9), ("ClO^-1", -107.1, -36.8),
                //Note: calculated from the constants in AmphotericReactions. The enthalpies are only estimated, as if the solid
                //hydroxides dissolved in a base without any heat
                ("OZn^-2(O)(O)O", -1101.9, -863.4), ("OAl^-1(O)(O)O", -1506, -1309.0),
                (Carbonate, -675.23, -527.90), ("OC(=O)O^-1", -689.93, -586.85),
                // It becomes two hydroxides at once, so this is their energy without the one of the water that it takes
                ("O^-2", 2 * -230.01 + 285.83, 2 * -157.22 + 237.14),
                //Note: only estimated, so that its salts dissolve and the heat of sodium peroxide in water is right
                ("O^-1O^-1", -30.2, 56),
                ("O^-1S(=O)O^-1", -635.5, -486.5), ("OS(=O)O^-1", -626.2, -527.7),

                // Salts. When the solubility is known, only the enthalpy is used
                ("Na^1.Cl^-1", -411.12, -384.1), ("K^1.Cl^-1", -436.68, -408.5), ("K^1.Br^-1", -392.2, -380.7),
                ("Na^1." + Hydroxide, -425.93, -379.4), ("Na^1.Na^1." + Carbonate, -1130.77, -1044.4),
                ("Na^1." + Nitrate, -467.85, -367.06), ("K^1." + Nitrate, -494.5, null),
                ("Ag^1." + Nitrate, -124.4, -33.4), ("N^1." + Nitrate, -365.56, null), ("N^1.Cl^-1", -314.43, null),
                ("Cu^2." + Sulfate, -771.4, -662.2), ("Zn^2." + Sulfate, -982.8, -871.5),
                ("Mg^2." + Sulfate, -1278.2, -1170.6), ("Ca^2.Cl^-1.Cl^-1", -795.8, -748.8),
                ("Ba^2.Cl^-1.Cl^-1", -855.0, -806.7), ("Fe^3.Cl^-1.Cl^-1.Cl^-1", -399.49, -334.00),
                ("Ag^1.Cl^-1", -127.01, -109.8), ("Ag^1.Br^-1", -99.5, -96.90), ("Ag^1.I^-1", -62.4, -66.19),
                ("Ba^2." + Sulfate, -1473.2, -1362.3), ("Ca^2." + Sulfate, -1434.5, -1322.0),
                ("Ca^2." + Carbonate, -1206.9, -1129.1), ("Ba^2." + Carbonate, -1216, -1134.4),
                ("Mg^2." + Carbonate, -1095.8, -1012.1), ("Zn^2." + Carbonate, -812.78, -731.57),
                ("Mg^2." + Hydroxide + "." + Hydroxide, -924.54, -833.7),
                ("Ca^2." + Hydroxide + "." + Hydroxide, -985.2, -897.5),
                ("Cu^2." + Hydroxide + "." + Hydroxide, -450, null),
                ("Fe^2." + Hydroxide + "." + Hydroxide, -569.0, -486.5),
                ("Fe^3." + Hydroxide + "." + Hydroxide + "." + Hydroxide, -823.0, -696.5),
                ("Cu^2.S^-2", -53.1, -53.6), ("Zn^2.S^-2", -206.0, -201.3), ("Fe^2.S^-2", -100.0, -100.4),
                ("Pb^2.S^-2", -100.4, -98.7), ("Ag^1.Ag^1.S^-2", -32.6, -40.7),
                ("Mg^2.Cl^-1.Cl^-1", -641.8, null), ("Zn^2.Cl^-1.Cl^-1", -415.1, null),
                ("Cu^2.Cl^-1.Cl^-1", -217.99, null), ("Fe^2.Cl^-1.Cl^-1", -341.79, null),
                ("Cd^2.Cl^-1.Cl^-1", -391.5, null), ("Pb^2.Cl^-1.Cl^-1", -359.4, -314.1),
                ("Al^3.Cl^-1.Cl^-1.Cl^-1", -704.2, null), ("Cu^2." + Nitrate + "." + Nitrate, -302.9, null),
                ("Pb^2." + Nitrate + "." + Nitrate, -451.9, null), ("Fe^2." + Sulfate, -929, null),
                ("Pb^2." + Sulfate, -919.97, null), ("K^1.K^1." + Carbonate, -1150, null),
                ("Na^1.OC(=O)O^-1", -950.8, null), ("Cu^2." + Carbonate, -595.0, -518.0),
                ("K^1.O=NO^-1", -369.8, -306.6), ("Na^1.O=NO^-1", -358.65, -284.55),
                ("Cu^2." + Sulfate + ".HOH.HOH.HOH.HOH.HOH", -2279.65, null),

                // Oxides, from the CRC Handbook
                ("Na^1.Na^1.O^-2", -414.2, -375.5), ("Li^1.Li^1.O^-2", -597.9, -561.2),
                ("Ag^1.Ag^1.O^-2", -31.1, -11.2), ("Mg^2.O^-2", -601.6, -569.3), ("Ca^2.O^-2", -634.9, -603.3),
                ("Sr^2.O^-2", -592.0, -561.9), ("Ba^2.O^-2", -548.0, -520.3), ("Mn^2.O^-2", -385.2, -362.9),
                ("Fe^2.O^-2", -272.0, -251.4), ("Co^2.O^-2", -237.9, -214.2), ("Ni^2.O^-2", -239.7, -211.7),
                ("Cu^2.O^-2", -157.3, -129.7), ("Zn^2.O^-2", -350.5, -320.5), ("Cd^2.O^-2", -258.4, -228.7),
                ("Pb^2.O^-2", -217.3, -187.9), ("Fe^3.Fe^3.O^-2.O^-2.O^-2", -824.2, -742.2),
                ("Al^3.Al^3.O^-2.O^-2.O^-2", -1675.7, -1582.3),
                ("Fe^2.Fe^3.Fe^3.O^-2.O^-2.O^-2.O^-2", -1118.4, -1015.4), ("Na^1.Na^1.O^-1O^-1", -510.9, -447.7),
                // From OpenStax
                ("Cr^3.Cr^3.O^-2.O^-2.O^-2", -1139.7, -1058.1),
                ("N^1.N^1.O^-1Cr(=O)(=O)OCr(=O)(=O)O^-1", -1806.7, null)
            }.ToDictionary(entry => Formula.Deserialize("linear:" + entry.Code).Serialize(),
                entry => (entry.Enthalpy, entry.Gibbs));

        /// <param name="code"> The code of a formula as <see cref="Formula.Serialize"/> writes it </param>
        /// <returns> The published values, null for the ones that are not known </returns>
        public static (double? Enthalpy, double? Gibbs) Find(string code)
        {
            return Energies.GetValueOrDefault(code);
        }
    }
}
