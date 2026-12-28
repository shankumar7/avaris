using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Everything fixed about one puzzle. State is a set of named integer lists.</summary>
    public sealed class PuzzleDefinition
    {
        public string Id;
        public string Title;
        public Dictionary<string, int[]> Initial = new Dictionary<string, int[]>();
        /// <summary>Keys that must match for the puzzle to be solved. Keys not listed are free.</summary>
        public Dictionary<string, int[]> Solution = new Dictionary<string, int[]>();
        /// <summary>Puzzles that must be solved before this one responds.</summary>
        public string[] Requires = Array.Empty<string>();
        /// <summary>Exactly two, in everyday words: what to do and how, then how it works. The first sentence has to stand alone.</summary>
        public string[] Hints = Array.Empty<string>();
        /// <summary>The third clue: the next move from wherever the puzzle stands now.</summary>
        public Func<Puzzle, Advice> Next;
        public bool Optional;
        /// <summary>Can still be moved when it is solved, because the way back depends on it.</summary>
        public bool StaysOpen;
        /// <summary>Overrides the plain comparison with <see cref="Solution"/>.</summary>
        public Func<Puzzle, bool> IsSatisfied;
    }

    /// <summary>
    /// The live state of one puzzle. Mechanisms write into it and listen to it; they never talk to each other.
    /// </summary>
    public sealed class Puzzle
    {
        /// <summary>How many clues there are for every puzzle.</summary>
        public const int Clues = 3;

        public readonly PuzzleDefinition Definition;
        public bool Solved { get; private set; }
        public bool Available { get; private set; }

        public event Action<string> Changed;
        public event Action SolvedNow;
        public event Action AvailabilityChanged;
        /// <summary>A saved state was loaded, or the puzzle was reset. Visuals should jump, not animate.</summary>
        public event Action Restored;

        Dictionary<string, int[]> state;

        public Puzzle(PuzzleDefinition definition)
        {
            Definition = definition;
            state = Copy(definition.Initial);
        }

        /// <summary>Grows with every change, so that a clue on the screen knows when it is out of date.</summary>
        public int Version { get; private set; }

        int here;
        /// <summary>Where the player stands, for puzzles that are walked about in. Only clues ask for it, and it is not saved.</summary>
        public int Here
        {
            get => here;
            set
            {
                if (here == value) return;
                here = value;
                Version++;
            }
        }

        /// <param name="stage">From 1 to <see cref="Clues"/>.</param>
        public string Clue(int stage) => stage < Clues ? Definition.Hints[stage - 1] : Definition.Next(this).Say();

        public string Id => Definition.Id;
        public bool AcceptsInput => Available && (!Solved || Definition.StaysOpen);
        public int Get(string key) => state[key][0];
        public int[] GetList(string key) => (int[])state[key].Clone();

        /// <summary>Returns false when the puzzle does not accept input now.</summary>
        public bool Set(string key, params int[] value)
        {
            if (!AcceptsInput) return false;
            if (!state.TryGetValue(key, out var current)) throw new KeyNotFoundException($"{Id} has no state '{key}'");
            if (current.SequenceEqual(value)) return true;
            state[key] = (int[])value.Clone();
            Version++;
            Changed?.Invoke(key);
            if (!Solved && Check())
            {
                Solved = true;
                SolvedNow?.Invoke();
            }
            return true;
        }

        public void Reset()
        {
            if (Solved && !Definition.StaysOpen) return;
            state = Copy(Definition.Initial);
            Version++;
            Restored?.Invoke();
        }

        internal void SetAvailable(bool value)
        {
            if (Available == value) return;
            Available = value;
            AvailabilityChanged?.Invoke();
        }

        public PuzzleSave Capture() => new PuzzleSave { Solved = Solved, State = Copy(state) };

        /// <summary>Keys unknown to this version are dropped; missing or damaged ones keep their initial value.</summary>
        public void Restore(PuzzleSave saved)
        {
            state = Copy(Definition.Initial);
            Solved = saved != null && saved.Solved;
            if (saved?.State != null)
                foreach (var key in Definition.Initial.Keys)
                    if (saved.State.TryGetValue(key, out var value) && value != null
                        && (value.Length == state[key].Length || state[key].Length == 0))
                        state[key] = (int[])value.Clone();
            Version++;
            Restored?.Invoke();
        }

        bool Check()
        {
            if (Definition.IsSatisfied != null) return Definition.IsSatisfied(this);
            return Definition.Solution.Count > 0
                && Definition.Solution.All(pair => state[pair.Key].SequenceEqual(pair.Value));
        }

        static Dictionary<string, int[]> Copy(Dictionary<string, int[]> from) =>
            from.ToDictionary(pair => pair.Key, pair => (int[])pair.Value.Clone());
    }

    /// <summary>All puzzles of one level: dependencies, saving, and what to look at next.</summary>
    public sealed class PuzzleSet
    {
        readonly List<Puzzle> order = new List<Puzzle>();
        readonly Dictionary<string, Puzzle> byId = new Dictionary<string, Puzzle>();

        public IReadOnlyList<Puzzle> All => order;
        public Puzzle this[string id] => byId[id];
        public bool IsSolved(string id) => byId.TryGetValue(id, out var puzzle) && puzzle.Solved;

        /// <summary>The order given is the order hints are offered in.</summary>
        public PuzzleSet(IEnumerable<PuzzleDefinition> definitions)
        {
            foreach (var definition in definitions)
            {
                if (definition.Hints.Length != Puzzle.Clues - 1 || definition.Next == null) throw new ArgumentException($"{definition.Id} needs two hints and a next move");
                var puzzle = new Puzzle(definition);
                byId.Add(definition.Id, puzzle);
                order.Add(puzzle);
                puzzle.SolvedNow += Refresh;
            }
            foreach (var puzzle in order)
                foreach (var id in puzzle.Definition.Requires)
                    if (!byId.ContainsKey(id)) throw new ArgumentException($"{puzzle.Id} requires unknown puzzle {id}");
            Refresh();
        }

        /// <summary>The first unsolved puzzle on the main path, or null.</summary>
        public Puzzle Current => order.FirstOrDefault(p => !p.Definition.Optional && !p.Solved && p.AcceptsInput);

        public Dictionary<string, PuzzleSave> Capture() => order.ToDictionary(p => p.Id, p => p.Capture());

        public void Restore(Dictionary<string, PuzzleSave> saved)
        {
            foreach (var puzzle in order)
            {
                PuzzleSave entry = null;
                saved?.TryGetValue(puzzle.Id, out entry);
                puzzle.Restore(entry);
            }
            Refresh();
        }

        void Refresh()
        {
            foreach (var puzzle in order) puzzle.SetAvailable(puzzle.Definition.Requires.All(IsSolved));
        }
    }
}
