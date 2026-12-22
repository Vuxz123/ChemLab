using com.ethnicthv.chemlab.engine.molecule;
using TMPro;

namespace com.ethnicthv.chemlab.client.ui.menu.newreaction
{
    /// <summary>
    /// The checks shared by the reactant, product and catalyst items of the new reaction form.
    /// </summary>
    public static class ReactionItemInput
    {
        /// <summary>
        /// Clear the field when an id that is not registered is submitted.
        /// </summary>
        public static void ClearUnknownIdOnSubmit(TMP_InputField input)
        {
            input.onSubmit.AddListener(id =>
            {
                if (!string.IsNullOrEmpty(id) && !Molecule.IsMolecule(id)) input.text = "";
            });
        }

        /// <summary>
        /// Set the field back to 1 when anything but a whole number is submitted.
        /// </summary>
        public static void ResetInvalidNumberOnSubmit(TMP_InputField input)
        {
            input.onSubmit.AddListener(number =>
            {
                if (!string.IsNullOrEmpty(number) && !int.TryParse(number, out _)) input.text = "1";
            });
        }

        public static bool HasKnownId(TMP_InputField input)
        {
            return !string.IsNullOrEmpty(input.text) && Molecule.IsMolecule(input.text);
        }

        public static bool HasNumber(TMP_InputField input)
        {
            return int.TryParse(input.text, out _);
        }
    }
}
