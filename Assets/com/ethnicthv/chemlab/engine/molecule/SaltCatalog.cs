using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// The salt that two ions make. It is created the first time if it is not registered.
    /// </summary>
    public static class SaltCatalog
    {
        private const int MaxAtoms = 99;

        // Mixtures are simulated in parallel, and all of them have to use the same new salts
        private static readonly object Lock = new();
        private static readonly Dictionary<(Molecule, Molecule), Molecule> Salts = new();
        private static int _version = -1;

        /// <returns> null if the salt would have too many atoms </returns>
        public static Molecule Get(Molecule positive, Molecule negative)
        {
            lock (Lock)
            {
                //Note: another salt can be registered later for ions that were already used
                if (_version != ReactionProgram.Version)
                {
                    Salts.Clear();
                    _version = ReactionProgram.Version;
                }

                if (!Salts.TryGetValue((positive, negative), out var salt))
                {
                    salt = Create(positive, negative);
                    Salts.Add((positive, negative), salt);
                }

                return salt;
            }
        }

        private static Molecule Create(Molecule positive, Molecule negative)
        {
            var charge = positive.GetCharge();
            var otherCharge = -negative.GetCharge();
            var divisor = GetCommonDivisor(charge, otherCharge);
            var (count, otherCount) = (otherCharge / divisor, charge / divisor);
            if (count * positive.GetAtoms().Count + otherCount * negative.GetAtoms().Count > MaxAtoms) return null;

            return Molecule.CreateSalt((positive, count), (negative, otherCount));
        }

        private static int GetCommonDivisor(int first, int second)
        {
            return second == 0 ? Math.Abs(first) : GetCommonDivisor(second, first % second);
        }
    }
}
