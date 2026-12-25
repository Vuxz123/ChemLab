using System;
using System.Collections.Generic;
using System.Globalization;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Reads what the player wrote in a form, and collects what is wrong with each field.
    /// </summary>
    public class FormReader
    {
        private readonly Dictionary<string, string> _errors = new();

        /// <summary> What is wrong, by the name of the field </summary>
        public IReadOnlyDictionary<string, string> Errors => _errors;

        public bool IsFine => _errors.Count == 0;

        /// <summary> The first problem of a field is the one to tell </summary>
        public void Add(string field, string error) => _errors.TryAdd(field, error);

        public string ReadText(string field, string text)
        {
            text = text?.Trim() ?? "";
            if (text.Length == 0) Add(field, UiText.IsMissing);
            return text;
        }

        /// <returns> null if the field is left blank or wrong </returns>
        public float? ReadNumber(string field, string text, float above = float.NegativeInfinity, string error = UiText.NotANumber)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            //Note: a comma would be read as thousands
            var isNumber = float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var number);
            if (isNumber && float.IsFinite(number) && number > above) return number;
            Add(field, error);
            return null;
        }

        /// <returns> null if the field is left blank or wrong </returns>
        public int? ReadWhole(string field, string text, int least)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= least) return number;
            Add(field, UiText.NotAWholeNumber(least));
            return null;
        }

        /// <summary>
        /// The reason that the simulation gives, without the name of what it was about.
        /// </summary>
        public static string GetReason(Exception exception, string id)
        {
            var prefix = $"({id}): ";
            var start = exception.Message.IndexOf(prefix, StringComparison.Ordinal);
            return start < 0 ? UiText.CannotBeMade : exception.Message[(start + prefix.Length)..];
        }
    }
}
