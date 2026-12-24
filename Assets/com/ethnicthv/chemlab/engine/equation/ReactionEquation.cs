namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// A reaction as it is written in a textbook. The texts have rich tags for the small numbers.
    /// </summary>
    public sealed class ReactionEquation
    {
        /// <summary> Without tags, the same for the same reaction </summary>
        public readonly string Plain;

        public readonly string Reactants;
        public readonly string Products;

        /// <summary> What is written above the arrow: heat or a catalyst. Empty if there is nothing to say </summary>
        public readonly string Condition;

        /// <summary> Only with the ions that take part, null if there are none </summary>
        public readonly (string Reactants, string Products)? Ionic;

        /// <summary> In moles for a second, and for a liter in a liquid </summary>
        public readonly double Speed;

        internal ReactionEquation(string plain, string reactants, string products, string condition,
            (string, string)? ionic, double speed)
        {
            Plain = plain;
            Reactants = reactants;
            Products = products;
            Condition = condition;
            Ionic = ionic;
            Speed = speed;
        }

        public override string ToString() => Plain;
    }
}
