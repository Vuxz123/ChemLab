using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// Writes "?" for the substances in an equation that would tell what the player has to find out.
    /// </summary>
    public static class EquationMask
    {
        public const string Unknown = "?";

        private const string Plus = " + ";
        private const string Comma = ", ";
        private static readonly Regex Tag = new("<sup>.*?</sup>|<.*?>");
        private static readonly Regex Element = new("[A-Z][a-z]?");
        private static readonly Regex Arrow = new("[↓↑]$");
        private static readonly Regex Count = new(@"^\d+");

        /// <param name="contents"> What the player put into the vessel </param>
        /// <returns> The sides and the condition as they are written, with rich tags </returns>
        public static (string Reactants, string Products, string Condition, bool IsHidden) Hide(ReactionEquation equation, SecretContents contents)
        {
            return Hide(equation.Reactants, equation.Products, equation.Condition, contents);
        }

        public static (string Reactants, string Products, string Condition, bool IsHidden) Hide(string reactants, string products,
            string condition, SecretContents contents)
        {
            var telling = FindTelling(contents);
            if (telling.Count == 0) return (reactants, products, condition, false);

            var (left, right) = (Hide(reactants, Plus, telling, contents), Hide(products, Plus, telling, null));
            var above = Hide(condition, Comma, telling, contents);
            if (left == reactants && right == products && above == condition) return (reactants, products, condition, false);
            //Note: how many take part would tell an acid with two protons from one with one
            return (RemoveCounts(left), RemoveCounts(right), above, true);
        }

        /// <param name="known"> What can be written as it came from a labelled jar. Not for products, as they would tell what
        /// they were made of. Can be null </param>
        private static string Hide(string text, string separator, HashSet<string> telling, SecretContents known)
        {
            return string.Join(separator, text.Split(separator).Select(term =>
            {
                var formula = Arrow.Replace(Count.Replace(Tag.Replace(term, ""), ""), "");
                var isHidden = FindElements(formula).Any(telling.Contains) && known?.IsKnown(formula) != true;
                //Note: what falls or leaves can be seen
                return isHidden ? Unknown + Arrow.Match(term).Value : term;
            }));
        }

        private static string RemoveCounts(string side) => string.Join(Plus, side.Split(Plus).Select(term => Count.Replace(term, "")));

        /// <returns> Whether this molecule could be a part of what the player has to find out </returns>
        public static bool Tells(Molecule molecule, SecretContents contents)
        {
            return FindElements(TextbookFormula.Write(molecule)).Any(FindTelling(contents).Contains);
        }

        //Note: of everything that it could be. If only the right one was hidden, the place of the question marks would tell it
        private static HashSet<string> FindTelling(SecretContents contents)
        {
            return contents.FindUnknown().SelectMany(substance => substance.Candidates)
                .SelectMany(molecule => FindElements(TextbookFormula.Write(molecule)))
                .Where(element => element is not ("H" or "O")).ToHashSet();
        }

        private static IEnumerable<string> FindElements(string formula) => Element.Matches(formula).Select(match => match.Value);
    }
}
