using System;
using System.Collections.Generic;
using System.Linq;

namespace atoms_1
{
    internal class ElectronLayers
    {
        internal readonly record struct LayerDefinition(string Name, int PrincipalNumber, int PracticalCapacity, int TheoreticalCapacity);
        internal readonly record struct LayerOccupancy(string LayerName, int Electrons, int Capacity);
        internal readonly record struct ElectronLayerAssignment(int ElectronIndex, string LayerName, int PrincipalNumber, int Slot);
        private readonly record struct SubshellDefinition(string Label, int PrincipalNumber, int Capacity);

        private static readonly LayerDefinition[] _layers =
        {
            new("K", 1, 2, 2),
            new("L", 2, 8, 8),
            new("M", 3, 18, 18),
            new("N", 4, 32, 32),
            new("O", 5, 32, 50),
            new("P", 6, 18, 72),
            new("Q", 7, 8, 98),
        };

        // Madelung filling order up to 7p (covers known elements 1..118).
        private static readonly SubshellDefinition[] _subshellOrder =
        {
            new("1s", 1, 2),
            new("2s", 2, 2),
            new("2p", 2, 6),
            new("3s", 3, 2),
            new("3p", 3, 6),
            new("4s", 4, 2),
            new("3d", 3, 10),
            new("4p", 4, 6),
            new("5s", 5, 2),
            new("4d", 4, 10),
            new("5p", 5, 6),
            new("6s", 6, 2),
            new("4f", 4, 14),
            new("5d", 5, 10),
            new("6p", 6, 6),
            new("7s", 7, 2),
            new("5f", 5, 14),
            new("6d", 6, 10),
            new("7p", 7, 6),
        };

        private const int MaxSupportedAtomicNumber = 118;

        public IReadOnlyList<LayerDefinition> AllLayers => _layers;

        public int GetLayerCount()
        {
            return _layers.Length;
        }

        public int GetTheoreticalCapacity(int principalNumber)
        {
            if (principalNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(principalNumber), "Principal number must be >= 1.");
            }

            return 2 * principalNumber * principalNumber;
        }

        public IReadOnlyList<LayerOccupancy> BuildGroundStateDistribution(int protonCount)
        {
            if (protonCount < 1 || protonCount > MaxSupportedAtomicNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(protonCount), $"Proton count must be in range 1..{MaxSupportedAtomicNumber}.");
            }

            Dictionary<string, int> subshellOccupancy = BuildSubshellOccupancy(protonCount, applyNeutralExceptions: true);
            Dictionary<int, int> shellElectronCounts = BuildShellElectronCounts(subshellOccupancy);

            var occupancy = new List<LayerOccupancy>(_layers.Length);
            foreach (LayerDefinition layer in _layers)
            {
                if (!shellElectronCounts.TryGetValue(layer.PrincipalNumber, out int electronsInLayer) || electronsInLayer <= 0)
                {
                    continue;
                }

                occupancy.Add(new LayerOccupancy(layer.Name, electronsInLayer, layer.PracticalCapacity));
            }

            return occupancy;
        }

        public IReadOnlyList<ElectronLayerAssignment> BuildElectronAssignments(int electronCount)
        {
            if (electronCount < 0 || electronCount > MaxSupportedAtomicNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(electronCount), $"Electron count must be in range 0..{MaxSupportedAtomicNumber}.");
            }

            if (electronCount == 0)
            {
                return Array.Empty<ElectronLayerAssignment>();
            }

            Dictionary<string, int> subshellOccupancy = BuildSubshellOccupancy(electronCount, applyNeutralExceptions: true);
            Dictionary<int, int> shellElectronCounts = BuildShellElectronCounts(subshellOccupancy);

            var assignments = new List<ElectronLayerAssignment>(electronCount);
            int electronIndex = 0;

            foreach (LayerDefinition layer in _layers)
            {
                if (!shellElectronCounts.TryGetValue(layer.PrincipalNumber, out int electronsInLayer) || electronsInLayer <= 0)
                {
                    continue;
                }

                for (int slot = 1; slot <= electronsInLayer; slot++)
                {
                    assignments.Add(new ElectronLayerAssignment(electronIndex, layer.Name, layer.PrincipalNumber, slot));
                    electronIndex++;
                }
            }

            return assignments;
        }

        public IReadOnlyList<ElectronLayerAssignment> BuildElectronAssignments(int protonCount, int electronCount)
        {
            if (protonCount < 1 || protonCount > MaxSupportedAtomicNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(protonCount), $"Proton count must be in range 1..{MaxSupportedAtomicNumber}.");
            }

            if (electronCount < 0 || electronCount > MaxSupportedAtomicNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(electronCount), $"Electron count must be in range 0..{MaxSupportedAtomicNumber}.");
            }

            int effectiveElectronCount = Math.Min(protonCount, electronCount);
            return BuildElectronAssignments(effectiveElectronCount);
        }

        private static Dictionary<string, int> BuildSubshellOccupancy(int electronCount, bool applyNeutralExceptions)
        {
            int electronsLeft = electronCount;
            var occupancy = _subshellOrder.ToDictionary(subshell => subshell.Label, _ => 0);

            foreach (SubshellDefinition subshell in _subshellOrder)
            {
                if (electronsLeft <= 0)
                {
                    break;
                }

                int electronsInSubshell = Math.Min(subshell.Capacity, electronsLeft);
                occupancy[subshell.Label] = electronsInSubshell;
                electronsLeft -= electronsInSubshell;
            }

            if (applyNeutralExceptions)
            {
                ApplyNeutralAtomExceptions(electronCount, occupancy);
            }

            return occupancy;
        }

        private static Dictionary<int, int> BuildShellElectronCounts(Dictionary<string, int> subshellOccupancy)
        {
            var shellCounts = new Dictionary<int, int>();

            foreach (SubshellDefinition subshell in _subshellOrder)
            {
                int electronsInSubshell = subshellOccupancy[subshell.Label];
                if (electronsInSubshell <= 0)
                {
                    continue;
                }

                if (!shellCounts.ContainsKey(subshell.PrincipalNumber))
                {
                    shellCounts[subshell.PrincipalNumber] = 0;
                }

                shellCounts[subshell.PrincipalNumber] += electronsInSubshell;
            }

            return shellCounts;
        }

        private static void ApplyNeutralAtomExceptions(int atomicNumber, Dictionary<string, int> occupancy)
        {
            switch (atomicNumber)
            {
                case 24: // Cr
                case 29: // Cu
                    MoveElectron(occupancy, "4s", "3d");
                    break;

                case 41: // Nb
                case 42: // Mo
                case 44: // Ru
                case 45: // Rh
                case 47: // Ag
                    MoveElectron(occupancy, "5s", "4d");
                    break;

                case 46: // Pd
                    MoveElectron(occupancy, "5s", "4d");
                    MoveElectron(occupancy, "5s", "4d");
                    break;

                case 78: // Pt
                case 79: // Au
                    MoveElectron(occupancy, "6s", "5d");
                    break;
            }
        }

        private static void MoveElectron(Dictionary<string, int> occupancy, string fromSubshell, string toSubshell)
        {
            if (occupancy[fromSubshell] <= 0)
            {
                return;
            }

            int targetCapacity = _subshellOrder.First(subshell => subshell.Label == toSubshell).Capacity;
            if (occupancy[toSubshell] >= targetCapacity)
            {
                return;
            }

            occupancy[fromSubshell]--;
            occupancy[toSubshell]++;
        }
    }
}
