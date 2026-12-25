using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.equation;

namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// What is written on the chalkboard. A reaction stays there at its place when it is over, so that it can be read.
    /// </summary>
    public class BoardPage
    {
        public const int MaxRows = 4;

        private readonly Row[] _rows = new Row[MaxRows];

        public class Row
        {
            public ReactionEquation Equation { get; internal set; }
            public bool IsRunning { get; internal set; }

            /// <summary> What the player had to find out in the vessel </summary>
            public SecretContents Secrets { get; } = new();

            public string Reactants => EquationMask.Hide(Equation.Reactants, Secrets.FindUnknown());
            public string Products => EquationMask.Hide(Equation.Products, Secrets.FindUnknown());
            public string Condition => EquationMask.HideCondition(Equation.Condition, Secrets.FindUnknown());

            public (string Reactants, string Products)? Ionic => Equation.Ionic is not { } ionic ? null
                : (EquationMask.Hide(ionic.Reactants, Secrets.FindUnknown()), EquationMask.Hide(ionic.Products, Secrets.FindUnknown()));
        }

        /// <summary> Null where nothing is written </summary>
        public IReadOnlyList<Row> Rows => _rows;

        public bool IsEmpty => _rows.All(row => row == null);
        public bool IsRunning => _rows.Any(row => row is { IsRunning: true });

        /// <returns> What the player has to find out to read everything, empty if nothing is hidden </returns>
        public IReadOnlyList<Substance> FindUnknown()
        {
            return _rows.Where(row => row != null && (row.Reactants != row.Equation.Reactants || row.Products != row.Equation.Products ||
                                                      row.Condition != row.Equation.Condition))
                .SelectMany(row => row.Secrets.FindUnknown()).Distinct().ToList();
        }

        public void Clear()
        {
            for (var i = 0; i < MaxRows; i++) _rows[i] = null;
        }

        public void Update(IReadOnlyList<ReactionLog.Entry> entries)
        {
            foreach (var row in _rows)
            {
                if (row == null) continue;
                var entry = entries.FirstOrDefault(other => other.Equation.Plain == row.Equation.Plain);
                row.IsRunning = entry is { IsRunning: true };
                if (!row.IsRunning) continue;
                row.Equation = entry.Equation;
                row.Secrets.Add(entry.Secrets);
            }

            foreach (var entry in entries)
            {
                if (_rows.Any(row => row?.Equation.Plain == entry.Equation.Plain)) continue;
                var place = FindPlace(entry.IsRunning);
                if (place < 0) continue;
                _rows[place] = new Row { Equation = entry.Equation, IsRunning = entry.IsRunning };
                _rows[place].Secrets.Add(entry.Secrets);
            }
        }

        /// <returns> The first free row, or the first one that is over. -1 if there is none </returns>
        private int FindPlace(bool canReplace)
        {
            for (var i = 0; i < MaxRows; i++)
                if (_rows[i] == null) return i;
            for (var i = 0; canReplace && i < MaxRows; i++)
                if (!_rows[i].IsRunning) return i;
            return -1;
        }
    }
}
