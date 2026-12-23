using System.Collections.Generic;
using System.Linq;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// Reads formulas as people write them: "Ca(OH)2" and "CH3COOH".
    /// </summary>
    public static class ChemicalFormula
    {
        /// <summary>
        /// Count the atoms of every element.
        /// </summary>
        /// <returns>Null if the text is not a formula</returns>
        public static Dictionary<string, int> Count(string text)
        {
            var groups = new Stack<Dictionary<string, int>>();
            groups.Push(new Dictionary<string, int>());
            for (var i = 0; i < text.Length;)
            {
                var start = i;
                if (text[i] == '(')
                {
                    groups.Push(new Dictionary<string, int>());
                    i++;
                }
                else if (text[i] == ')' && groups.Count > 1)
                {
                    i++;
                    var group = groups.Pop();
                    var times = ReadNumber(text, ref i);
                    foreach (var (element, count) in group) Add(groups.Peek(), element, count * times);
                }
                else if (char.IsUpper(text[i]))
                {
                    i++;
                    while (i < text.Length && char.IsLower(text[i])) i++;
                    var element = text[start..i];
                    Add(groups.Peek(), element, ReadNumber(text, ref i));
                }
                else return null;
            }

            return groups.Count == 1 && groups.Peek().Count > 0 ? groups.Peek() : null;
        }

        public static bool HasSameAtoms(Dictionary<string, int> formula, Dictionary<string, int> other)
        {
            return other != null && formula.Count == other.Count &&
                   formula.All(entry => other.TryGetValue(entry.Key, out var count) && count == entry.Value);
        }

        private static int ReadNumber(string text, ref int position)
        {
            var start = position;
            while (position < text.Length && char.IsDigit(text[position])) position++;
            return int.TryParse(text[start..position], out var number) ? number : 1;
        }

        private static void Add(Dictionary<string, int> atoms, string element, int count)
        {
            atoms[element] = atoms.GetValueOrDefault(element) + count;
        }
    }
}
