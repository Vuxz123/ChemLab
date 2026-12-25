using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction
{
    public class StaticReactions
    {
        public static readonly ReactingReaction AcidBaseNeutralization;
        
        public static readonly ReactingReaction SodiumDissolution;

        public static readonly ReactingReaction PeroxideDecomposition;

        static StaticReactions()
        {
            AcidBaseNeutralization = ReactingReaction.CreateBuilder()
                .ID("acid_base_neutralization")
                .AddReactant(Molecules.Hydroxide, 1, 1)
                .AddReactant(Molecules.Proton, 1, 1)
                .AddProduct(Molecules.Water)
                .Instant()
                .EnthalpyChange(-55.8F)
                .Build();
            
            SodiumDissolution = ReactingReaction.CreateBuilder()
                .ID("sodium_dissolution")
                .AddReactant(Molecules.Sodium, 2, 1)
                .AddReactant(Molecules.Water, 2, 1)
                .AddProduct(Molecules.SodiumIon, 2)
                .AddProduct(Molecules.Hydroxide, 2)
                .AddProduct(Molecules.Hydrogen)
                .PreexponentialFactor(1.0F)
                .ActivationEnergy(1f)
                .EnthalpyChange(-369f)
                .Build();
            
            //Note: sodium peroxide makes oxygen as soon as it is wet
            PeroxideDecomposition = ReactingReaction.CreateBuilder()
                .ID("peroxide_decomposition")
                .AddReactant(Molecules.Peroxide, 2, 1)
                .AddReactant(Molecules.Water, 2, 0)
                .AddProduct(Molecules.Hydroxide, 4)
                .AddProduct(Molecules.Oxygen)
                .PreexponentialFactor(1.0F)
                .ActivationEnergy(1f)
                .EnthalpyChange(-288f)
                .Build();

            ReactingReaction.CreateBuilder().Acid(Molecules.AceticAcid, Molecules.Acetate, 4.76f, -0.4f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Ammonium, Molecules.Ammonia, 9.25f);
            ReactingReaction.CreateBuilder().Acid(Molecules.HydrochloricAcid, Molecules.Chloride, -6.3f);
            // ReactingReaction.CreateBuilder().Acid(Molecules.HYDROFLUORIC_ACID, Molecules.FLUORIDE, 3.17f);
            // ReactingReaction.CreateBuilder().Acid(Molecules.HYDROGEN_CYANIDE, Molecules.CYANIDE, 9.2f);
            // ReactingReaction.CreateBuilder().Acid(Molecules.HYDROGEN_IODIDE, Molecules.IODIDE, -9.3f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Hydrogensulfate, Molecules.Sulfate, 1.99f);
            ReactingReaction.CreateBuilder().Acid(Molecules.HypochlorousAcid, Molecules.Hypochlorite, 7.53f);
            ReactingReaction.CreateBuilder().Acid(Molecules.CarbonDioxide, Molecules.Hydrogencarbonate, 6.35f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Hydrogencarbonate, Molecules.Carbonate, 10.33f);
            ReactingReaction.CreateBuilder().Acid(Molecules.SulfurDioxide, Molecules.Hydrogensulfite, 1.85f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Hydrogensulfite, Molecules.Sulfite, 7.2f);
            ReactingReaction.CreateBuilder().Acid(Molecules.NitricAcid, Molecules.Nitrate, -1.3f);
            //Note: from llnl.dat of PHREEQC, as its energies
            ReactingReaction.CreateBuilder().Acid(Molecules.NitrousAcid, Molecules.Nitrite, 3.22f);
            ReactingReaction.CreateBuilder().Acid(Molecules.SulfuricAcid, Molecules.Hydrogensulfate, -2.18f);
            ReactingReaction.CreateBuilder().Acid(Molecules.HydrobromicAcid, Molecules.Bromide, -9f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Phenol, Molecules.Phenolate, 9.95f, 23.6f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Naphthol, Molecules.Naphtholate, 9.51f, 23.6f);
            ReactingReaction.CreateBuilder().Acid(Molecules.BenzoicAcid, Molecules.Benzoate, 4.2f, 0.4f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Anilinium, Molecules.Aniline, 4.6f, 30.9f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Propylammonium, Molecules.Propylamine, 10.6f, 57.5f);

            //Note: these are calculated from the energies of the NBS
            ReactingReaction.CreateBuilder().Acid(Molecules.HydrogenPeroxide, Molecules.Hydroperoxide, 11.69f);
            ReactingReaction.CreateBuilder().Acid(Molecules.HydrogenSulfide, Molecules.Hydrogensulfide, 6.99f);
            ReactingReaction.CreateBuilder().Acid(Molecules.Hydrogensulfide, Molecules.Sulfide, 12.55f);

            // Small metal ions with three charges pull so much at the water around them that it loses a proton. The constants are from
            // Brown and Ekberg, and Hummel and Thoenen, as in https://en.wikipedia.org/wiki/Hydrolysis_constant. The heats of iron and
            // aluminum are from https://github.com/usgs-coupled/phreeqc3/blob/master/database/phreeqc.dat, and the one of chromium is
            // the difference of two in minteq.v4.dat next to it
            ReactingReaction.CreateBuilder().Acid(Molecules.Iron3Ion, Molecules.IronHydroxideIon, 2.2f, 43.5f);
            ReactingReaction.CreateBuilder().Acid(Molecules.AluminumIon, Molecules.AluminumHydroxideIon, 4.98f, 48.1f);
            ReactingReaction.CreateBuilder().Acid(Molecules.ChromiumIon, Molecules.ChromiumHydroxideIon, 3.6f, 51.7f);

            AromaticReactions.Register();
            OrganicReactions.Register();
            WaterReactions.Register();
        }
    }
}