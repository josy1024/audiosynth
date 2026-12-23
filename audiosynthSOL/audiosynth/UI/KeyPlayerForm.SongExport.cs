using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using audiosynth.Core;
using Timer = System.Windows.Forms.Timer;

namespace audiosynth
{
    /// <summary>
    /// The Export button (D85, D86, #56): a menu with the sound as JSON and the song as WAV. The song is
    /// recorded live, start and stop by click; while it runs the button is red and shows the time (D68).
    /// </summary>
    public partial class KeyPlayerForm
    {
        private Button btnExport = null!;
        private string exportIdleText = "";
        private Color exportIdleColor;
        private readonly Timer songTimer = new() { Interval = 250 };
        private SongRecorder? runningSong;  // records right now
        private SongRecorder? unsavedSong;  // finished, not saved yet

        private void BuildExportButton(Button button)
        {
            btnExport = button;
            exportIdleText = button.Text;
            exportIdleColor = button.BackColor;
            songTimer.Tick += (_, _) => SongTick();
        }

        private void ExportClicked()
        {
            if (runningSong != null) { FinishSong(); return; }
            var entries = new System.Collections.Generic.List<PickEntry?>
            {
                new(UiText.ExportSoundEntry, false, ExportSoundUi),
                new(UiText.ExportSongEntry, false, StartSong),
            };
            if (unsavedSong != null) entries.Add(new(UiText.SaveLastSongEntry(unsavedSong.Seconds), false, () => SaveSong()));
            PickMenu.Show(btnExport, entries, UiScaler.Px(16));
        }

        private void StartSong()
        {
            try
            {
                var song = new SongRecorder(SongRecorder.DefaultFolder, synthEngine.SampleRate);
                unsavedSong?.Dispose();
                unsavedSong = null;
                runningSong = song;
                synthEngine.Groovebox.SongRecorder = song;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                lblStatusBar.Text = UiText.SongFailed(ex.Message);
                return;
            }
            btnExport.BackColor = Color.Crimson; // red = it records (D68)
            songTimer.Start();
            SongTick();
            lblStatusBar.Text = UiText.SongRecording;
        }

        private void SongTick()
        {
            if (runningSong is not { } song) return;
            btnExport.Text = UiText.SongStop(song.Seconds);
            // The end can also come by itself: longest length, disk error, or an engine with another sample rate.
            if (song.IsFull || song.Error != null || synthEngine.Groovebox.SongRecorder != song) FinishSong();
        }

        private void StopSong()
        {
            songTimer.Stop();
            if (runningSong is not { } song) return;
            runningSong = null;
            synthEngine.Groovebox.SongRecorder = null;
            song.Stop();
            unsavedSong = song;
            btnExport.Text = exportIdleText;
            btnExport.BackColor = exportIdleColor;
        }

        private void FinishSong()
        {
            StopSong();
            SaveSong();
        }

        /// <summary>Asks where to put the recorded song. After Cancel it stays in the Export menu. True = saved.</summary>
        private bool SaveSong()
        {
            if (unsavedSong is not { } song) return false;
            using var dlg = new SaveFileDialog
            {
                Title = UiText.SongDialogTitle,
                Filter = "WAV audio (*.wav)|*.wav",
                FileName = RecipeImport.Slugify(soundName ?? "My song") + ".wav",
            };
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                lblStatusBar.Text = UiText.SongNotSavedYet;
                return false;
            }
            try
            {
                song.SaveTo(dlg.FileName);
                unsavedSong = null;
                lblStatusBar.Text = UiText.SongSaved(dlg.FileName, song.Seconds, song.SamplesLost > 0, song.Error?.Message);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                lblStatusBar.Text = UiText.SongFailed(ex.Message);
                return false;
            }
        }

        /// <summary>Closing the app with a song that is not saved asks first. False = keep the app open.</summary>
        private bool MayCloseWithSong(CloseReason reason)
        {
            StopSong();
            if (unsavedSong == null) return true;
            if (reason == CloseReason.UserClosing)
            {
                var answer = MessageBox.Show(this, UiText.SongCloseQuestion(unsavedSong.Seconds), "AudioSynth",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel) return false;
                if (answer == DialogResult.Yes && !SaveSong()) return false;
            }
            unsavedSong?.Dispose();
            unsavedSong = null;
            songTimer.Dispose();
            return true;
        }
    }
}
