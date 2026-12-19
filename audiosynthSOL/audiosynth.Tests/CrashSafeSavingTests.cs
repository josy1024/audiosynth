using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#43 / app-settings D17: autosave, session backup, broken-file recovery, crash log, single instance.</summary>
public sealed class CrashSafeSavingTests : IDisposable
{
    private readonly string dir = Path.Combine(Path.GetTempPath(), "audiosynth-crash-" + Guid.NewGuid().ToString("N"));
    private string SessionFile => Path.Combine(dir, "session.json");
    private string BackupFile => Path.Combine(dir, "session.bak");

    public CrashSafeSavingTests() => Directory.CreateDirectory(dir);

    public void Dispose()
    {
        try { Directory.Delete(dir, true); } catch (IOException) { }
    }

    private static SessionState Session(int bpm) =>
        new() { State = new GrooveboxPreset { Name = "Session", Bpm = bpm } };

    // ── Durable write + backup ──────────────────────────────────────────────

    [Fact]
    public void Saving_keeps_the_previous_good_session_as_bak()
    {
        SessionState.Save(SessionFile, Session(100));
        SessionState.Save(SessionFile, Session(130));

        Assert.Equal(130, SessionState.Load(SessionFile)!.State.Bpm);
        Assert.Equal(100, SessionState.Load(BackupFile)!.State.Bpm);
    }

    [Fact]
    public void Saving_leaves_no_temp_files_behind()
    {
        SessionState.Save(SessionFile, Session(100));
        SessionState.Save(SessionFile, Session(110));

        Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
    }

    [Fact]
    public void A_leftover_fixed_name_temp_file_does_not_block_saving()
    {
        // The old writer always used "session.json.tmp"; a locked leftover must not stop the save.
        using var locked = new FileStream(SessionFile + ".tmp", FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        SessionState.Save(SessionFile, Session(120));

        Assert.Equal(120, SessionState.Load(SessionFile)!.State.Bpm);
    }

    // ── Broken session at start ─────────────────────────────────────────────

    [Fact]
    public void Broken_session_is_kept_aside_and_the_backup_is_loaded()
    {
        SessionState.Save(SessionFile, Session(100));
        SessionState.Save(SessionFile, Session(130));
        File.WriteAllText(SessionFile, "{ \"State\": { \"Bpm\": 12"); // cut off

        var r = SessionState.LoadWithRecovery(SessionFile, new DateTime(2026, 12, 19, 18, 0, 0));

        Assert.Equal(100, r.Session!.State.Bpm);
        Assert.False(File.Exists(SessionFile));
        var broken = Assert.Single(Directory.GetFiles(dir, "session.broken-*.json"));
        Assert.Equal("{ \"State\": { \"Bpm\": 12", File.ReadAllText(broken));
        Assert.Contains("session.bak", r.Message);
    }

    [Fact]
    public void Broken_session_without_backup_is_still_kept_aside()
    {
        File.WriteAllText(SessionFile, "not json");

        var r = SessionState.LoadWithRecovery(SessionFile, DateTime.Now);

        Assert.Null(r.Session);
        Assert.NotNull(r.Message);
        Assert.Single(Directory.GetFiles(dir, "session.broken-*.json"));
        // A save afterwards must not touch the kept copy.
        SessionState.Save(SessionFile, Session(90));
        Assert.Equal("not json", File.ReadAllText(Assert.Single(Directory.GetFiles(dir, "session.broken-*.json"))));
    }

    [Fact]
    public void Good_session_loads_without_a_message()
    {
        SessionState.Save(SessionFile, Session(125));

        var r = SessionState.LoadWithRecovery(SessionFile, DateTime.Now);

        Assert.Equal(125, r.Session!.State.Bpm);
        Assert.Null(r.Message);
        Assert.False(r.AfterCrash);
    }

    [Fact]
    public void A_session_saved_by_the_crash_handler_says_so_at_the_next_start()
    {
        var s = Session(125);
        s.Crashed = true;
        SessionState.Save(SessionFile, s);

        var r = SessionState.LoadWithRecovery(SessionFile, DateTime.Now);

        Assert.True(r.AfterCrash);
        Assert.Equal(125, r.Session!.State.Bpm);
    }

    [Fact]
    public void No_session_yet_is_not_an_error()
    {
        var r = SessionState.LoadWithRecovery(SessionFile, DateTime.Now);
        Assert.Null(r.Session);
        Assert.Null(r.Message);
    }

    // ── Autosave timing ─────────────────────────────────────────────────────

    private static readonly DateTime T0 = new(2026, 12, 19, 18, 0, 0);

    [Fact]
    public void Autosave_does_not_save_the_state_it_started_with()
    {
        var a = new AutosaveScheduler();
        Assert.False(a.Observe("start", T0));
        Assert.False(a.Observe("start", T0.AddSeconds(120)));
    }

    [Fact]
    public void Autosave_saves_3_s_after_the_last_change()
    {
        var a = new AutosaveScheduler();
        a.Observe("start", T0);
        Assert.False(a.Observe("knob 1", T0.AddSeconds(1)));
        Assert.False(a.Observe("knob 2", T0.AddSeconds(2)));      // still turning
        Assert.False(a.Observe("knob 2", T0.AddSeconds(4.5)));    // 2.5 s quiet
        Assert.True(a.Observe("knob 2", T0.AddSeconds(5)));       // 3 s quiet
        a.Saved("knob 2");
        Assert.False(a.Observe("knob 2", T0.AddSeconds(30)));
    }

    [Fact]
    public void Autosave_saves_every_60_s_while_something_keeps_changing()
    {
        var a = new AutosaveScheduler();
        a.Observe("start", T0);
        bool saved = false;
        for (int s = 1; s <= 70 && !saved; s++)
        {
            saved = a.Observe("change " + s, T0.AddSeconds(s));
            if (saved) Assert.Equal(61, s); // dirty since 1 s, safety save at 60 s later
        }
        Assert.True(saved);
    }

    [Fact]
    public void Turning_a_knob_back_to_the_saved_value_needs_no_save()
    {
        var a = new AutosaveScheduler();
        a.Observe("start", T0);
        a.Observe("changed", T0.AddSeconds(1));
        Assert.False(a.Observe("start", T0.AddSeconds(2)));
        Assert.False(a.Observe("start", T0.AddSeconds(10)));
    }

    // ── Crash log ───────────────────────────────────────────────────────────

    [Fact]
    public void Crash_log_is_written_and_only_the_last_10_are_kept()
    {
        var logs = Path.Combine(dir, "logs");
        for (int i = 0; i < 12; i++)
            CrashLog.Write(logs, new InvalidOperationException("boom " + i), T0.AddMinutes(i));

        var files = Directory.GetFiles(logs, "crash-*.txt").OrderBy(f => f).ToArray();
        Assert.Equal(CrashLog.MaxFiles, files.Length);
        Assert.Contains("boom 11", File.ReadAllText(files[^1]));
        Assert.Contains("boom 2", File.ReadAllText(files[0]));
    }

    [Fact]
    public void Crash_log_never_throws()
    {
        // A file where the folder should be: writing fails, the crash handler must go on.
        var blocked = Path.Combine(dir, "blocked");
        File.WriteAllText(blocked, "");
        Assert.Null(CrashLog.Write(blocked, new Exception("x"), T0));
    }

    // ── Single instance ─────────────────────────────────────────────────────

    [Fact]
    public void Only_the_first_instance_gets_the_lock()
    {
        var name = "AudioSynth-test-" + Guid.NewGuid().ToString("N");
        using var first = SingleInstance.TryAcquire(name);
        Assert.NotNull(first);
        Mutex? second = new Mutex(); // overwritten by the other thread
        var t = new Thread(() => second = SingleInstance.TryAcquire(name)); // a real second owner, never inlined
        t.Start();
        t.Join();
        Assert.Null(second);
    }
}
