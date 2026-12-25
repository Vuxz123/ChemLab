using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.equation;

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

        /// <param name="side"> Of an equation, with rich tags </param>
        public static string Hide(string side, IReadOnlyList<Substance> unknown) => Hide(side, Plus, unknown);

        /// <param name="condition"> What is written above the arrow </param>
        public static string HideCondition(string condition, IReadOnlyList<Substance> unknown) => Hide(condition, Comma, unknown);

        private static string Hide(string text, string separator, IReadOnlyList<Substance> unknown)
        {
            if (unknown.Count == 0 || text.Length == 0) return text;
            var secrets = unknown.Select(substance => FindElements(TextbookFormula.Write(substance.Molecule))).ToList();
            //Note: how many of it take part would tell something too, but what falls or leaves can be seen
            return string.Join(separator, text.Split(separator)
                .Select(term => secrets.Any(secret => Tells(term, secret)) ? Unknown + Arrow.Match(term).Value : term));
        }

        //Note: a salt tells which acid it was made of, but water does not
        private static bool Tells(string term, HashSet<string> secret)
        {
            var elements = FindElements(Tag.Replace(term, ""));
            var telling = secret.Where(element => element is not ("H" or "O")).ToList();
            return telling.Count > 0 ? telling.Any(elements.Contains) : elements.SetEquals(secret);
        }

        private static HashSet<string> FindElements(string formula)
        {
            return Element.Matches(formula).Select(match => match.Value).ToHashSet();
        }
    }
}
