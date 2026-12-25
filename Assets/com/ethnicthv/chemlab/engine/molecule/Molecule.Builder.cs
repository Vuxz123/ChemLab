using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.error.molecule;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group.functional;
using com.ethnicthv.chemlab.engine.reaction;
using UnityEngine;
using Formula = com.ethnicthv.chemlab.engine.formula.Formula;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule
    {
        public class Builder
        {
            private readonly Molecule _molecule = new()
            {
                _charge = 0,
                _density = 1000.0F
            };

            private const float RoomTemperature = 298.15F;

            // Most salts are between 2000 and 4000
            private const float SaltDensity = 2500.0F;

            // Nearly the same for a mole of any metal
            private const float MetalHeatCapacity = 25.0F;

            private bool _hasForcedDensity;
            private bool _hasForcedBoilingPoint;
            private bool _hasForcedDipoleMoment;
            private bool _hasForcedMolarHeatCapacity;
            private bool _hasForcedLatentHeat;
            private string _translationKey;
            // Below it, the published energies are better than the few digits of a measured solubility
            private const double SmallestMeasuredGrams = 0.01;

            private double? _solubility;
            private double? _solubilityProduct;
            private readonly List<(double Celsius, double Grams)> _otherSolubilities = new();

            private bool _novel;

            public static Builder Create(bool isNovel)
            {
                return new Builder
                {
                    _novel = isNovel
                };
            }

            public Builder ID(string id)
            {
                _molecule._id = id;
                TranslationKey(id);
                return this;
            }

            public Builder Structure(Formula structure)
            {
                try
                {
                    _molecule._formula = structure;
                    return this;
                }
                catch (Exception var3)
                {
                    throw E("Cannot use structure.", var3);
                }
            }

            public Builder Density(float density)
            {
                _molecule._density = density;
                _hasForcedDensity = true;
                return this;
            }

            public Builder BoilingPoint(float boilingPoint)
            {
                return BoilingPointInKelvins(boilingPoint + 273.15F);
            }

            public Builder BoilingPointInKelvins(float boilingPoint)
            {
                _molecule._boilingPoint = boilingPoint;
                _hasForcedBoilingPoint = true;
                return this;
            }

            public Builder DipoleMoment(int dipoleMoment)
            {
                _molecule._dipoleMoment = dipoleMoment;
                _hasForcedDipoleMoment = true;
                return this;
            }

            /// <param name="specificHeatCapacity">In J/(kg.K)</param>
            public Builder SpecificHeatCapacity(float specificHeatCapacity)
            {
                return MolarHeatCapacity(specificHeatCapacity * CalculateMass() / 1000.0F);
            }

            public Builder MolarHeatCapacity(float molarHeatCapacity)
            {
                if (molarHeatCapacity <= 0.0F)
                {
                    throw E("Molar heat capacity must be greater than 0.");
                }

                _molecule._molarHeatCapacity = molarHeatCapacity;
                _hasForcedMolarHeatCapacity = true;
                return this;
            }

            public Builder LatentHeat(float latentHeat)
            {
                if (latentHeat <= 0.0F)
                {
                    throw E("Latent heat of fusion must be greater than 0.");
                }
                else
                {
                    _molecule._latentHeat = latentHeat;
                    _hasForcedLatentHeat = true;
                    return this;
                }
            }

            /// <summary> See <see cref="Molecule.IsColloid"/> </summary>
            public Builder Colloid()
            {
                _molecule.IsColloid = true;
                return BoilingPointInKelvins(float.MaxValue);
            }

            /// <summary>
            /// How much more heat it takes to become vapor for each kelvin below the boiling point, in J for a mole.
            /// </summary>
            public Builder VaporHeatGrowth(double growth)
            {
                _molecule._vaporHeatGrowth = growth;
                return this;
            }

            /// <param name="solubility"> How much of a salt dissolves in water at 25 degrees, in grams for 100 ml </param>
            public Builder Solubility(double solubility)
            {
                _solubility = solubility;
                return this;
            }

            /// <summary>
            /// The same as <see cref="Solubility"/> at other temperatures. Between them, it is estimated.
            /// </summary>
            public Builder SolubilityAt(params (double Celsius, double Grams)[] solubilities)
            {
                _otherSolubilities.AddRange(solubilities);
                return this;
            }

            /// <summary>
            /// The better known value for salts that nearly do not dissolve, see <see cref="Molecule.SolubilityProduct"/>.
            /// </summary>
            public Builder SolubilityProduct(double solubilityProduct)
            {
                _solubilityProduct = solubilityProduct;
                return this;
            }

            /// <param name="solubility"> How much of a gas a liter of water holds at 25 degrees, in moles </param>
            /// <param name="enthalpy"> See <see cref="Molecule.GasDissolutionEnthalpy"/> </param>
            public Builder GasSolubility(double solubility, double enthalpy)
            {
                _molecule._gasSolubility = solubility;
                _molecule.GasDissolutionEnthalpy = enthalpy;
                return this;
            }

            /// <param name="strength"> See <see cref="Molecule.ColorStrength"/> </param>
            public Builder ColorStrength(float strength)
            {
                _molecule.ColorStrength = strength;
                return this;
            }

            public Builder TranslationKey(String translationKey)
            {
                _translationKey = translationKey;
                return this;
            }

            public Builder Color(int color)
            {
                _molecule._color = color;
                return this;
            }
            
            public Builder BurnColor(Color color, float intensity)
            {
                _molecule._burnColor = color;
                _molecule._burnIntensity = intensity;
                return this;
            }
            
            public Builder GasColor(Color color)
            {
                _molecule._gasColor = color;
                return this;
            }
            
            public Builder SolidColor(Color color)
            {
                _molecule._solidColor = color;
                return this;
            }

            public Builder Hypothetical()
            {
                return Tag(MoleculeTag.Hypothetical);
            }
            
            public Builder Solid()
            {
                return Tag(MoleculeTag.Solid);
            }
            
            public Builder UnsolvableGas()
            {
                return Tag(MoleculeTag.UnsolvableGas);
            }
            
            public Builder Burnable()
            {
                return Tag(MoleculeTag.Burnable);
            }

            public Builder Tag(params MoleculeTag[] tags)
            {
                var var3 = tags.Length;

                for (var i = 0; i < var3; ++i)
                {
                    _molecule._tags.Add(tags[i]);
                    _molecule._isSolid |= tags[i] == MoleculeTag.Solid;
                }

                return this;
            }

            // Molecules that are not registered, but have only what their formula gives. The same one is used everywhere, as
            // mixtures are simulated in parallel and the reactions are kept for each molecule
            private static readonly ConcurrentDictionary<string, Molecule> Generated = new();

            private bool HasOnlyAFormula => _novel && _molecule._id == null && _translationKey == null && _molecule._color == 0 &&
                                            _molecule._tags.Count == 0 && !_hasForcedDensity && !_hasForcedBoilingPoint &&
                                            !_hasForcedDipoleMoment && !_hasForcedMolarHeatCapacity && !_hasForcedLatentHeat &&
                                            !_solubilityProduct.HasValue && !_solubility.HasValue;

            public Molecule Build()
            {
                var isGenerated = HasOnlyAFormula;
                _molecule._mass = CalculateMass();
                _molecule._translationKey = _translationKey;
                if (_molecule._formula == null)
                {
                    throw E("Molecule's structure has not been declared.");
                }

                if (_molecule.GetAtoms().Count >= 100)
                {
                    throw E("Molecule has too many Atoms");
                }
                
                if (_novel) {
                    Debug.LogWarning("Molecule " + _molecule._id + " is novel, it will not be registered.");
                    var equivalentMolecule = _molecule.GetEquivalent();
                    if (equivalentMolecule != _molecule) {
                        return equivalentMolecule;
                    }

                    if (isGenerated && Generated.TryGetValue(_molecule._formula.Serialize(), out var known)) return known;
                }

                var charge = _molecule.GetAtoms().Aggregate(0.0f, (current, atom) => current + atom.FormalCharge);

                _molecule._charge = (int)charge;
                if (_molecule.GetMolecularFormula().ContainsKey(Element.RGroup))
                {
                    Hypothetical();
                }

                SetupEnergy();
                if (_molecule.IsSalt)
                {
                    SetupSalt(charge);
                }
                else
                {
                    //Note: the boiling point estimate depends on the groups
                    _molecule._groups = FunctionalGroupFinder.Find(_molecule._formula);
                    if (IsMetal()) SetupMetal();
                }

                if (!_hasForcedDensity && _molecule._charge != 0)
                {
                    _molecule._density = EstimateDensity(_molecule);
                }

                if (!_hasForcedBoilingPoint && _molecule._charge == 0)
                {
                    _molecule._boilingPoint = EstimateBoilingPoint(_molecule);
                }

                if (_molecule._charge != 0)
                {
                    BoilingPointInKelvins(float.MaxValue);
                }

                if (!_hasForcedDipoleMoment)
                {
                    _molecule._dipoleMoment = EstimateDipoleMoment(_molecule);
                }

                if (!_hasForcedMolarHeatCapacity)
                {
                    _molecule._molarHeatCapacity = 100.0F;
                }

                if (!_hasForcedLatentHeat)
                {
                    _molecule._latentHeat = _molecule.EstimateLatentHeat();
                }

                var dyeColor = DyeColors.Find(_molecule);
                _molecule.IsDye = dyeColor.HasValue;
                if (_molecule._color == 0)
                {
                    _molecule._color = dyeColor ?? IonColors.Find(_molecule) ?? 553648127;
                }
                
                _molecule._novel = _novel;

                if (!_novel) {
                    if (_molecule._id == null) {
                        throw E("Molecule's ID has not been declared.");
                    }

                    MoleculeRegistry[_molecule.GetFullID()] = _molecule;
                    if (_molecule.IsSalt) ReactionProgram.OnRegistryChanged();
                }

                return isGenerated ? Generated.GetOrAdd(_molecule._formula.Serialize(), _molecule) : _molecule;
            }

            private void SetupEnergy()
            {
                var (enthalpy, gibbs) = IsMetal() ? (0, 0) : FormationEnergies.Find(_molecule._formula.Serialize());
                if (enthalpy.HasValue && gibbs.HasValue)
                    _molecule._formationEnergy = new FormationEnergy(enthalpy.Value, gibbs.Value);
            }

            /// <summary>
            /// A salt has no groups, as its ions only react after they are dissolved.
            /// </summary>
            private void SetupSalt(float charge)
            {
                if (Math.Abs(charge) > 0.01F) throw E("The charges of the ions of a salt must add up to 0.");
                if (_molecule.GetAtoms().All(atom => atom.FormalCharge == 0))
                    throw E("Parts that are not bonded must be ions.");

                Solid();
                _molecule._ions = FindIons(_molecule._formula);
                SetupSolubility();
                if (_molecule._color == 0) Color(IonColors.FindForSalt(_molecule));
                if (!_hasForcedDensity) Density(SaltDensity);
                //Note: it would melt and decompose first
                if (!_hasForcedBoilingPoint) BoilingPointInKelvins(float.MaxValue);
            }

            private void SetupSolubility()
            {
                var ions = _molecule._ions;
                var code = _molecule._formula.Serialize();
                var published = ReactionEnergy.Find(new[] { (_molecule, 1) }, ions)
                    ?.GetEquilibriumConstant(ReactionEnergy.StandardTemperature);
                if (_solubilityProduct.HasValue || _solubility.HasValue)
                {
                    _molecule._solubilityProduct = _solubilityProduct ?? GetGramsProduct(_solubility.Value);
                    if (_solubility.HasValue && _otherSolubilities.Count > 0)
                    {
                        _molecule._solubilityPoints = GetPoints(_otherSolubilities)
                            .Append((ReactionEnergy.StandardTemperature, Math.Log(_molecule._solubilityProduct)))
                            .OrderBy(point => point.Item1).ToArray();
                    }
                }
                else if (MeasuredSolubilities.Find(code) is { } measured &&
                         (published == null || measured[0].Grams > SmallestMeasuredGrams))
                {
                    var points = GetPoints(measured).ToArray();
                    if (points.Length > 1) _molecule._solubilityPoints = points;
                    _molecule._solubilityProduct = Math.Exp(points.Length > 1
                        ? _molecule.FindLogarithm(ReactionEnergy.StandardTemperature)
                        : points[0].Logarithm);
                }
                else
                {
                    _molecule._solubilityProduct = published ?? _molecule.GetIonProduct(EstimateSolubility());
                }

                //Note: a measured solubility is better than the published energy, which can be the one of another crystal
                var enthalpy = FormationEnergies.Find(code).Enthalpy;
                if (!enthalpy.HasValue || ions.Any(entry => entry.Ion._formationEnergy == null))
                {
                    _molecule.DissolutionEnthalpy = SaltEntropies.FindDissolutionEntropy(ions) * ReactionEnergy.StandardTemperature -
                        ReactionEnergy.GasConstant * ReactionEnergy.StandardTemperature * Math.Log(_molecule._solubilityProduct) ?? 0;
                    return;
                }

                var gibbs = ions.Sum(entry => entry.Count * entry.Ion._formationEnergy.Value.Gibbs) +
                            ReactionEnergy.GasConstant * ReactionEnergy.StandardTemperature *
                            Math.Log(_molecule._solubilityProduct);
                _molecule._formationEnergy = new FormationEnergy(enthalpy.Value, gibbs);
                _molecule.DissolutionEnthalpy =
                    ions.Sum(entry => entry.Count * entry.Ion._formationEnergy.Value.Enthalpy) - enthalpy.Value;
            }

            private IEnumerable<(double Temperature, double Logarithm)> GetPoints(
                IEnumerable<(double Celsius, double Grams)> solubilities)
            {
                return solubilities.Select(point => (point.Celsius + 273.15, Math.Log(GetGramsProduct(point.Grams))));
            }

            private double GetGramsProduct(double grams)
            {
                return _molecule.GetIonProduct(grams * 10 / _molecule._mass);
            }

            private double EstimateSolubility()
            {
                //Note: with more than two kinds of ions, the least soluble pair decides
                var ions = _molecule._ions;
                return ions.Where(positive => positive.Ion.GetCharge() > 0)
                    .Min(positive => ions.Where(negative => negative.Ion.GetCharge() < 0)
                        .Min(negative => SolubilityRules.Estimate(positive.Ion, negative.Ion)));
            }

            private bool IsMetal()
            {
                var atoms = _molecule.GetAtoms();
                return atoms.Count == 1 && atoms[0].FormalCharge == 0 &&
                       atoms[0].GetProperty().Group == ElementGroup.Metals;
            }

            private void SetupMetal()
            {
                var element = _molecule.GetAtoms()[0].GetProperty();
                //Note: some values of the heaviest elements are not known, they are 0
                if (element.MeltingPoint is 0.0F or > RoomTemperature) Solid();
                if (!_hasForcedDensity && element.Density > 0.0F) Density(element.Density * 1000.0F);
                if (!_hasForcedBoilingPoint && element.BoilingPoint > 0.0F) BoilingPointInKelvins(element.BoilingPoint);
                if (!_hasForcedMolarHeatCapacity) MolarHeatCapacity(MetalHeatCapacity);
            }

            private float CalculateMass()
            {
                var atoms = _molecule.GetAtoms();

                return atoms.Sum(atom => ElementProperty.GetElementProperty(atom.GetElement()).AtomicMass);
            }

            private static float EstimateDensity(Molecule molecule)
            {
                return 1000.0F;
            }

            private static float EstimateBoilingPoint(Molecule molecule)
            {
                var hydrogenBondingGroups = 0;
                var carbonyls = 0;
                foreach (var (kind, groups) in molecule._groups)
                {
                    foreach (var group in groups)
                    {
                        if (kind is MoleculeGroup.Alcohol or MoleculeGroup.Phenol or MoleculeGroup.CarboxylicAcid ||
                            group is AmineFunctionalGroup { HydrogenCount: > 0 } or
                                AmideFunctionalGroup { HydrogenCount: > 0 })
                        {
                            ++hydrogenBondingGroups;
                        }

                        if (kind is MoleculeGroup.Aldehyde or MoleculeGroup.Ketone or MoleculeGroup.CarboxylicAcid
                            or MoleculeGroup.Amide)
                        {
                            ++carbonyls;
                        }
                    }
                }

                var halideCorrection = molecule.GetAtomsInGroup(MoleculeGroup.Halide)
                    .Sum(halide => GetHalideCorrection(((HalideFunctionalGroup)halide).Halogen));
                var nitriles = molecule.GetAtomsInGroup(MoleculeGroup.Nitrile).Count;

                return 2.042599F * molecule.GetMass() + 34.32621F * hydrogenBondingGroups +
                       13.089986F * carbonyls + halideCorrection + 63.981052F * nitriles +
                       178.17686F;
            }

            /// <summary>
            /// The mass of a halogen raises the boiling point much less than the same mass of carbons would.
            /// </summary>
            private static float GetHalideCorrection(Atom halogen)
            {
                return halogen.GetElement() switch
                {
                    Element.Fluorine => -45F,
                    Element.Chlorine => -25F,
                    Element.Bromine => -88F,
                    Element.Iodine => -152F,
                    _ => 0F
                };
            }

            private static int EstimateDipoleMoment(Molecule molecule)
            {
                return 0;
            }

            private MoleculeConstructionException E(string message)
            {
                return new MoleculeConstructionException(AddInfoToMessage(message), _molecule);
            }

            private MoleculeConstructionException E(string message, Exception e)
            {
                return new MoleculeConstructionException(AddInfoToMessage(message), _molecule, e);
            }

            private string AddInfoToMessage(string message)
            {
                var id = _molecule._id ?? "Unknown ID";
                return "Problem building Molecule (" + id + "): " + message;
            }
        }
    }
}
