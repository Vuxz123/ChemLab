using System.Globalization;
using UnityEngine;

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

        public const string Quit = "Quit";
        public const string QuitTitle = "Quit the game?";
        public const string StartAgain = "Start over";
        public const string AgainTitle = "Start with a new laboratory?";
        public const string NothingIsSaved = "The game cannot save yet. Everything in the laboratory will be lost.";

        public const string IsMissing = "Write something here";
        public const string NotANumber = "Write a number";
        public const string NotATemperature = "Nothing is that cold";
        public const string NotAColor = "Write a color as #a0c4ff or blue";
        public const string NotAStructure = "This is not a structure";
        public const string OnlyOneHeat = "Write only one of the two heat capacities";
        public const string IdIsTaken = "Something else has this id";
        public const string CannotBeMade = "This cannot be made";
        public const string NoSuchCompound = "There is no such compound";
        public const string SeveralCompounds = "Several have this formula, write the name";
        public const string IsThereTwice = "It is there twice";
        public const string NoReactants = "Add a reactant";
        public const string NoProducts = "Add a product";
        public const string LookAtTheFields = "Look at the red fields";
        public const string NoRoom = "There is no room for it";
        public const string OnTheBench = "on the bench";
        public const string OnACounter = "on a counter, there was no room on the bench";
        public const string InACabinet = "in a cabinet, there was no room on the bench";

        public static string Solid(string amount) => $"solid, {amount}";
        public static string Several(int count) => $"{count} of them";
        public static string AtMost(string amount) => $"At most {amount}";
        public static string OnlyThere(string amount) => $"There are only {amount}";
        public static string OnlyRoomFor(string amount) => $"There is only room for {amount}";
        public static string At(string thing, float meters) => $"{thing}, {meters.ToString("0.0", CultureInfo.InvariantCulture)} m";
        public static string ScreenSize(Vector2Int size) => $"{size.x} x {size.y}";
        public static string NotAWholeNumber(int least) => $"Write a whole number, at least {least}";
        public static string IsAdded(string name) => $"{name} was added";
        public static string IsAt(string tool, string place) => $"{tool} is {place}";
        public static string Percent(float value) => $"{Mathf.RoundToInt(value)} %";
    }
}
