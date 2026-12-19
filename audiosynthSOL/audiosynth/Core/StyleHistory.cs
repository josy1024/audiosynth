using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace audiosynth.Core
{
    public sealed record StyleHistoryEntry(string FilePath, DateTime Time, string BeforeStyle);

    /// <summary>Style history (#22): last 10 complete states before a style is applied,
    /// in %APPDATA%/AudioSynth/history. Browser-like: jumping back then applying a new
    /// style drops the later entries (josy, 2026-12-19).</summary>
    public sealed class StyleHistory
    {
        public const int MaxEntries = 10;
        private readonly string folder;
        private int position = -1; // index of entry we jumped to, -1 = present

        public StyleHistory(string? folder = null)
        {
            this.folder = folder ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AudioSynth", "history");
        }

        public IReadOnlyList<StyleHistoryEntry> Entries()
        {
            if (!Directory.Exists(folder)) return Array.Empty<StyleHistoryEntry>();
            return Directory.GetFiles(folder, "state-*.json")
                .OrderBy(f => f)
                .Select(f =>
                {
                    var name = Path.GetFileNameWithoutExtension(f);
                    var style = "";
                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(f));
                        if (doc.RootElement.TryGetProperty("beforeStyle", out var s))
                            style = s.GetString() ?? "";
                    }
                    catch { /* broken entry still listed by time */ }
                    return new StyleHistoryEntry(f, File.GetLastWriteTime(f), style);
                }).ToList();
        }

        /// <summary>Save state JSON before applying a style. Returns error or null.</summary>
        public string? Save(string stateJson, string beforeStyle, DateTime? now = null)
        {
            try
            {
                Directory.CreateDirectory(folder);
                if (position >= 0)
                {
                    // browser-like: drop entries after the jump position
                    foreach (var e in Entries().Skip(position + 1)) File.Delete(e.FilePath);
                    position = -1;
                }
                var stamp = (now ?? DateTime.Now).ToString("yyyy-MM-dd_HH-mm-ss-fff");
                var path = Path.Combine(folder, $"state-{stamp}.json");
                using var doc = JsonDocument.Parse(stateJson);
                var wrapped = JsonSerializer.Serialize(new
                {
                    beforeStyle,
                    state = doc.RootElement,
                });
                File.WriteAllText(path, wrapped);
                var entries = Entries();
                foreach (var old in entries.Take(Math.Max(0, entries.Count - MaxEntries)))
                    File.Delete(old.FilePath);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        public string? LoadStateJson(StyleHistoryEntry entry)
        {
            try
            {
                var entries = Entries();
                position = entries.ToList().FindIndex(e => e.FilePath == entry.FilePath);
                using var doc = JsonDocument.Parse(File.ReadAllText(entry.FilePath));
                return doc.RootElement.TryGetProperty("state", out var s)
                    ? s.GetRawText() : File.ReadAllText(entry.FilePath);
            }
            catch { return null; }
        }
    }
}
