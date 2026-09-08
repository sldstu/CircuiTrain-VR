using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Records every validation cycle for the whole session and writes it out on exit. This runs
    /// whether or not Explain Mode is on — the file is experimental data for the Results chapter,
    /// so it must not depend on someone remembering to switch a debug view on.
    /// </summary>
    [DisallowMultipleComponent]
    public class DecisionLog : MonoBehaviour
    {
        private const string Folder = "Assets/_CircuiTrain/Tests";
        private const int MaxOnScreen = 6;

        [SerializeField] private MissionCircuit circuit;

        private readonly List<ValidationTrace> entries = new List<ValidationTrace>();
        private bool written;

        /// <summary>Every cycle so far, oldest first.</summary>
        public IReadOnlyList<ValidationTrace> Entries => entries;

        /// <summary>Where the file went, once it has been written.</summary>
        public string LastWrittenPath { get; private set; }

        private void OnEnable()
        {
            if (circuit == null)
            {
                circuit = UnityEngine.Object.FindAnyObjectByType<MissionCircuit>();
            }

            if (circuit != null)
            {
                circuit.Traced += Record;
            }
        }

        private void OnDisable()
        {
            if (circuit != null)
            {
                circuit.Traced -= Record;
            }

            Write();
        }

        private void OnApplicationQuit()
        {
            Write();
        }

        private void Record(ValidationTrace trace)
        {
            entries.Add(trace);
        }

        /// <summary>The most recent entries, newest last, for the on-screen log.</summary>
        public string RecentText(int count = MaxOnScreen)
        {
            var text = new StringBuilder();
            int from = Mathf.Max(0, entries.Count - count);
            for (int i = from; i < entries.Count; i++)
            {
                text.AppendLine(entries[i].ToLogEntry());
                text.AppendLine();
            }

            return text.ToString();
        }

        /// <summary>
        /// Writes the session out. Timestamped so consecutive runs accumulate as separate records
        /// rather than overwriting each other.
        /// </summary>
        public void Write()
        {
            if (written || entries.Count == 0)
            {
                return;
            }

            written = true;

            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, $"decision_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

                var text = new StringBuilder();
                text.AppendLine("================================================================================");
                text.AppendLine("CircuiTrain-VR — Explain Mode decision log");
                text.AppendLine($"Session: {DateTime.Now:yyyy-MM-dd HH:mm:ss}   Unity {Application.unityVersion}");
                text.AppendLine("Chain per cycle: CircuitGraph (BFS/DFS) -> PECRuleEngine (6 rules) -> CircuitStateMachine");
                text.AppendLine("================================================================================");
                text.AppendLine();

                double total = 0d;
                double worst = 0d;
                foreach (var entry in entries)
                {
                    text.AppendLine(entry.ToLogEntry());
                    text.AppendLine();
                    total += entry.Milliseconds;
                    worst = Math.Max(worst, entry.Milliseconds);
                }

                text.AppendLine("--------------------------------------------------------------------------------");
                text.AppendLine($"cycles: {entries.Count}   mean: {total / entries.Count:F2} ms   worst: {worst:F2} ms");

                File.WriteAllText(path, text.ToString());
                LastWrittenPath = path;
                Debug.Log($"[DecisionLog] Wrote {entries.Count} validation cycle(s) to '{path}'.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[DecisionLog] Could not write the log: {exception.Message}");
            }
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(MissionCircuit missionCircuit)
        {
            circuit = missionCircuit;
        }
    }
}
