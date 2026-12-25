using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.mixture;

namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// The reactions of a vessel, the ones of the last minute too, as many of them are over in a moment.
    /// </summary>
    public class ReactionLog
    {
        /// <summary> In seconds </summary>
        public const float Memory = 60;

        // Often enough to follow a reaction, in seconds
        private const float LookInterval = 0.25f;

        private readonly List<Entry> _entries = new();
        private float _rest;

        public class Entry
        {
            public ReactionEquation Equation { get; internal set; }

            /// <summary> What the player had to find out in the vessel while it reacted </summary>
            public SecretContents Secrets { get; } = new();

            /// <summary> Since it stopped in seconds, 0 while it goes on </summary>
            public float Age { get; internal set; }

            public bool IsRunning => Age <= 0;
        }

        public ReactionJournal Journal { get; } = new();

        /// <summary> What is in the vessel now that the player has to find out </summary>
        public SecretContents Secrets { get; } = new();

        /// <summary> The ones that go on first, and the fastest of them at the start </summary>
        public IReadOnlyList<Entry> Entries => _entries;

        /// <param name="contents"> Null if there is nothing </param>
        public void Update(float seconds, Mixture contents)
        {
            Update(seconds, () => contents == null ? new List<ReactionEquation>() : EquationWriter.Write(Journal, contents));
        }

        /// <param name="kelvins"> Of the solids </param>
        public void UpdateDry(float seconds, double kelvins)
        {
            Update(seconds, () => EquationWriter.WriteDry(Journal, kelvins));
        }

        /// <summary>
        /// Called with every tick, after it is simulated.
        /// </summary>
        private void Update(float seconds, Func<List<ReactionEquation>> write)
        {
            _rest -= seconds;
            if (_rest <= 0)
            {
                _rest += LookInterval;
                if (!Journal.IsEmpty || _entries.Count > 0) Look(Journal.IsEmpty ? new List<ReactionEquation>() : write());
            }

            Journal.Advance();
        }

        private void Look(List<ReactionEquation> equations)
        {
            foreach (var entry in _entries) entry.Age += LookInterval;
            foreach (var equation in equations)
            {
                var entry = _entries.Find(known => known.Equation.Plain == equation.Plain);
                if (entry == null) _entries.Add(entry = new Entry());
                entry.Equation = equation;
                entry.Secrets.Add(Secrets);
                entry.Age = 0;
            }

            _entries.RemoveAll(entry => entry.Age > Memory);
            _entries.Sort((a, b) => a.Age != b.Age ? a.Age.CompareTo(b.Age) : b.Equation.Speed.CompareTo(a.Equation.Speed));
        }
    }
}
