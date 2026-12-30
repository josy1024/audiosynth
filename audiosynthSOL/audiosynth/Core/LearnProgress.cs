using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace audiosynth.Core
{
    /// <summary>One step of the path: its learning and its number inside it, from 1.</summary>
    public sealed record LearnPlace(Learning Learning, int StepNumber)
    {
        /// <summary>How the file names the step. The page name stays when a title changes.</summary>
        public string Key => $"{Path.GetFileNameWithoutExtension(Learning.Page)}/{StepNumber}";
    }

    /// <summary>
    /// Which steps of the learning path are done (docs/specs/learn-path.md D138), one small file per Windows user:
    /// <c>%APPDATA%\AudioSynth\learning.json</c>. A step done in SIMPLE is done in ADVANCED too. Knows no window.
    /// </summary>
    public sealed class LearnProgress
    {
        private const string VersionField = "learningVersion", DoneField = "done", TipField = "tipAtStart";

        private readonly string path;
        private readonly HashSet<string> done = new(StringComparer.Ordinal); // also steps this version does not know
        private bool tipAtStart = true, tipChanged;
        private bool unread; // the file is there but could not be read: never write over it unseen

        private LearnProgress(string path) => this.path = path;

        public static string DefaultPath => Path.Combine(SettingsPaths.UserDataFolder, "learning.json");
        private string BackupPath => Path.ChangeExtension(path, ".bak");

        /// <summary>Never throws: no file = nothing done yet, a broken one = the backup, or nothing done.</summary>
        public static LearnProgress Load(string path)
        {
            var progress = new LearnProgress(path);
            try { progress.Read(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { progress.unread = true; }
            return progress;
        }

        private void Read()
        {
            if (!File.Exists(path) || TryParse(File.ReadAllText(path))) return;
            if (File.Exists(BackupPath)) TryParse(File.ReadAllText(BackupPath));
        }

        /// <summary>False: not a progress file. A field of the wrong type counts as missing.</summary>
        private bool TryParse(string json)
        {
            JsonObject? root;
            try { root = JsonNode.Parse(json, documentOptions: AppSettingsLoader.DocOptions) as JsonObject; }
            catch (JsonException) { return false; }
            if (root == null) return false;
            if (root[DoneField] is JsonArray steps)
                foreach (var step in steps)
                    if (step is JsonValue value && value.TryGetValue(out string? key)) done.Add(key);
            if (root[TipField] is JsonValue tip && tip.TryGetValue(out bool on)) tipAtStart = on;
            return true;
        }

        /// <summary>Throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>; the marks stay in memory then.</summary>
        private void Save()
        {
            if (unread)
            {
                bool tip = tipAtStart;
                Read(); // adds what the file holds
                if (tipChanged) tipAtStart = tip;
                unread = false;
            }
            var root = new JsonObject
            {
                [VersionField] = 1,
                [TipField] = tipAtStart,
                [DoneField] = new JsonArray(done.OrderBy(k => k, StringComparer.Ordinal).Select(k => (JsonNode?)JsonValue.Create(k)).ToArray()),
            };
            PresetManager.WriteAtomic(path, root.ToJsonString(PresetManager.JsonOptions), BackupPath);
        }

        /// <summary>The tip at the start asks to go through the path.</summary>
        public bool TipAtStart => tipAtStart;

        public void SetTipAtStart(bool on)
        {
            if (tipAtStart == on) return;
            tipAtStart = on;
            tipChanged = true;
            Save();
        }

        public bool IsDone(LearnPlace place) => done.Contains(place.Key);

        /// <summary>Marks a step, or takes the mark back, and saves.</summary>
        public void Mark(LearnPlace place, bool isDone)
        {
            if (isDone ? done.Add(place.Key) : done.Remove(place.Key)) Save();
        }

        // ---------------- counting: only what the view offers (D131) ----------------

        public static IEnumerable<LearnPlace> Places(Learning learning) =>
            Enumerable.Range(1, learning.Steps.Length).Select(n => new LearnPlace(learning, n));

        public static IEnumerable<LearnPlace> Places(bool simple) =>
            LearnPath.Learnings.Where(l => !simple || l.InSimple).SelectMany(Places);

        public (int Done, int Of) Count(Learning learning) => (Places(learning).Count(IsDone), learning.Steps.Length);

        public (int Done, int Of) Count(bool simple) => (Places(simple).Count(IsDone), Places(simple).Count());

        /// <summary>The first step that is not done, null when all are.</summary>
        public LearnPlace? NextOpen(bool simple) => Places(simple).FirstOrDefault(p => !IsDone(p));

        /// <summary>Where a click on a learning begins: its first open step, or from the start when it is done.</summary>
        public LearnPlace StartOf(Learning learning) =>
            Places(learning).FirstOrDefault(p => !IsDone(p)) ?? new LearnPlace(learning, 1);
    }
}
