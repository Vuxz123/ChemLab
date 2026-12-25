namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The texts that code writes in the notebook interface. The fixed ones are in the screens.
    /// </summary>
    public static class UiText
    {
        public const string NotAvailable = "N/A";
        public const string NothingFound = "Nothing found";
        public const string NoTags = "None";
        public const string NoValences = "None";
        public const string Yes = "Yes";
        public const string No = "No";

        public const string IsGone = "It is not there anymore";
        public const string EmptyVessel = "It is empty";
        public const string Traces = "traces";
        public const string NotAnAmount = "Write a number above 0";
        public const string CannotPour = "This cannot be poured";
        public const string NoEmptyBottle = "There is no empty container for it";
        public const string ChooseBottle = "Choose what to put it in";
        public const string NotEmptyAnymore = "It is not empty anymore";

        public const string FindTitle = "Find";
        public const string ChooseThing = "Choose what you want to find";
        public const string SubstancesTitle = "Substances";
        public const string ChooseSubstance = "Choose a substance to get a jar of it";
        public const string CounterIsFull = "The counter is full, remove a jar first";
        public const string InWater = "in water";
        public const string ReactionsTitle = "Reactions";
        public const string ChooseReaction = "Choose a reaction to write";
        public const string NothingReacts = "Nothing reacts right now";

        public static string Solid(string amount) => $"solid, {amount}";
        public static string Several(int count) => $"{count} of them";
        public static string AtMost(string amount) => $"At most {amount}";
        public static string OnlyThere(string amount) => $"There are only {amount}";
        public static string OnlyRoomFor(string amount) => $"There is only room for {amount}";
    }
}
