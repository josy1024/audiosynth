using System.Diagnostics;
using System.IO.Compression;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace audiosynth
{
    public enum EditorPlanKind
    {
        /// <summary>Editor is there (checked): start it, candidates in order.</summary>
        Launch,
        /// <summary>.NET 10 Desktop Runtime missing: hint + link, then the text editor.</summary>
        NeedsRuntime,
        /// <summary>Editor missing (or changed) and may be downloaded: ask first.</summary>
        OfferDownload,
        /// <summary>No editor possible (download off, no version/hash): text editor.</summary>
        Fallback,
    }

    public sealed record EditorPlan(EditorPlanKind Kind, IReadOnlyList<string>? Candidates = null, string? Reason = null)
    {
        public string? ExePath => Candidates is { Count: > 0 } c ? c[0] : null;
    }

    /// <summary>Where the editor may be installed. Shared = several apps / users share the folder.</summary>
    public sealed record EditorInstallRoot(string Path, bool Shared);

    /// <summary>
    /// Settings editor (json-config-editor, own repo): find it, download it on demand from GitHub, start it.
    /// Same design as PraxisRecorder (docs/SPEC-ConfigEditor.md there):
    /// <list type="bullet">
    /// <item>Explicit: <c>Tools:ConfigEditorPath</c> (the user's own choice, not checked).</item>
    /// <item>Bundled: &lt;exe folder&gt;\tools\JsonConfigEditor (installer, offline) or next to audiosynth.exe.</item>
    /// <item>Downloaded: first %ProgramData%\JsonConfigEditor\&lt;version&gt;, else %LOCALAPPDATA%\AudioSynth\tools\JsonConfigEditor\&lt;version&gt;.
    ///   %LOCALAPPDATA% is often not executable on company PCs (AppLocker / WDAC), %ProgramData% often is.</item>
    /// </list>
    /// Version and SHA256 are pinned. Downloaded copies are checked before EVERY start: the release zip matches
    /// the hash and the folder holds exactly its files. In %ProgramData% every user may create folders,
    /// so another user could otherwise plant their own exe.
    /// </summary>
    public sealed partial class ConfigEditorTool
    {
        public const string ExeName = "JsonConfigEditor.exe";
        public const string RepoUrl = "https://github.com/josy1024/json-config-editor";
        public const string RuntimeDownloadUrl = "https://dotnet.microsoft.com/download/dotnet/10.0";
        /// <summary>Real zips are about 1 MB. Much bigger = wrong file: stop instead of filling the disk.</summary>
        public const long MaxZipBytes = 50L * 1024 * 1024;
        /// <summary>Attempts for the rename after unpacking (about 15 s together, virus scanner).</summary>
        private const int MoveAttempts = 20;

        private readonly ToolsSettings options;
        private readonly string baseDir;
        private readonly IReadOnlyList<EditorInstallRoot> installRoots;
        private readonly Func<bool> hasDesktopRuntime;

        public ConfigEditorTool(ToolsSettings options, string baseDir, IReadOnlyList<EditorInstallRoot> installRoots, Func<bool> hasDesktopRuntime)
        {
            this.options = options;
            this.baseDir = baseDir;
            this.installRoots = installRoots;
            this.hasDesktopRuntime = hasDesktopRuntime;
        }

        /// <summary>Default: %ProgramData%\JsonConfigEditor before %LOCALAPPDATA%\AudioSynth\tools\JsonConfigEditor.</summary>
        public static ConfigEditorTool CreateDefault(ToolsSettings options) => new(
            options,
            AppContext.BaseDirectory,
            new[]
            {
                new EditorInstallRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "JsonConfigEditor"), Shared: true),
                new EditorInstallRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AudioSynth", "tools", "JsonConfigEditor"), Shared: false),
            },
            () => DesktopRuntime.IsInstalled());

        public string BundledExe => Path.Combine(baseDir, "tools", "JsonConfigEditor", ExeName);
        public string NextToAppExe => Path.Combine(baseDir, ExeName);
        public IReadOnlyList<EditorInstallRoot> InstallRoots => installRoots;

        /// <summary>Pinned version, null if empty or not a clean x.y.z (it becomes a folder name).</summary>
        public string? Version => (options.ConfigEditorVersion ?? "").Trim() is var v && VersionPattern().IsMatch(v) ? v : null;

        public string? DownloadUrl => Version is { } v ? $"{RepoUrl}/releases/download/v{v}/{PackageName(v)}" : null;

        /// <summary>Release zip; it stays in the version folder after installing (for the check before each start).</summary>
        public static string PackageName(string version) => $"JsonConfigEditor-{version}-win-x64.zip";

        private string? ExpectedHash => (options.ConfigEditorSha256 ?? "").Trim() is var h && HashPattern().IsMatch(h) ? h.ToLowerInvariant() : null;

        public static string VersionDir(EditorInstallRoot root, string version) => Path.Combine(root.Path, version);

        /// <summary>Startable copies in order: explicit path, bundled, then checked downloads. Problems = why a copy was rejected.</summary>
        public (List<string> Exes, List<string> Problems) FindExisting()
        {
            var exes = new List<string>();
            var problems = new List<string>();
            if (!string.IsNullOrWhiteSpace(options.ConfigEditorPath))
            {
                string p = Environment.ExpandEnvironmentVariables(options.ConfigEditorPath.Trim());
                if (Directory.Exists(p)) p = Path.Combine(p, ExeName);
                if (File.Exists(p)) exes.Add(p);
                else problems.Add($"Tools:ConfigEditorPath {p} not found");
            }
            if (File.Exists(BundledExe)) exes.Add(BundledExe);
            if (File.Exists(NextToAppExe)) exes.Add(NextToAppExe);
            if (Version is not { } v || ExpectedHash is not { } hash) return (exes, problems);
            foreach (var root in installRoots)
            {
                var dir = VersionDir(root, v);
                if (!File.Exists(Path.Combine(dir, ExeName))) continue;
                if (Verify(dir, v, hash) is { } problem) problems.Add($"{dir}: {problem}");
                else exes.Add(Path.Combine(dir, ExeName));
            }
            return (exes, problems);
        }

        /// <summary>What a click on ⚙ should do.</summary>
        public EditorPlan Plan()
        {
            if (!hasDesktopRuntime())
                return new(EditorPlanKind.NeedsRuntime, Reason: "The settings editor needs the .NET 10 Desktop Runtime.");
            var (exes, problems) = FindExisting();
            if (exes.Count > 0) return new(EditorPlanKind.Launch, exes);
            if (!options.AllowDownload)
                return new(EditorPlanKind.Fallback, Reason: "Editor download is off (Tools:AllowDownload) — opened the settings file in the text editor.");
            if (Version == null)
                return new(EditorPlanKind.Fallback, Reason: "No editor version set (Tools:ConfigEditorVersion) — opened the settings file in the text editor.");
            if (ExpectedHash == null)
                return new(EditorPlanKind.Fallback, Reason: "No valid SHA256 for the editor (Tools:ConfigEditorSha256) — opened the settings file in the text editor.");
            return new(EditorPlanKind.OfferDownload, Reason: problems.Count > 0 ? "Existing editor was changed and will not be started: " + string.Join("; ", problems) : null);
        }

        /// <summary>
        /// Download the release zip and put it into the first writable install root (ProgramData, else LocalAppData).
        /// Returns the startable exe paths (new one first). Throws on network errors, wrong hash (<see cref="InvalidDataException"/>) etc.
        /// </summary>
        public async Task<IReadOnlyList<string>> DownloadAsync(HttpClient http, IProgress<long>? progress, CancellationToken ct)
        {
            var version = Version ?? throw new InvalidOperationException("No valid editor version set.");
            var expected = ExpectedHash ?? throw new InvalidOperationException("No valid SHA256 set.");
            // The zip is only data in %TEMP%; nothing is ever run from there
            var zip = Path.Combine(Path.GetTempPath(), $"jce-{Guid.NewGuid():N}.zip");
            try
            {
                using (var resp = await http.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    resp.EnsureSuccessStatusCode();
                    if (resp.Content.Headers.ContentLength > MaxZipBytes) throw new InvalidDataException("Download is far too big, not an editor release.");
                    await using var src = await resp.Content.ReadAsStreamAsync(ct);
                    await using var dst = File.Create(zip);
                    var buf = new byte[1 << 16];
                    long received = 0;
                    int n;
                    while ((n = await src.ReadAsync(buf, ct)) > 0)
                    {
                        received += n;
                        if (received > MaxZipBytes) throw new InvalidDataException("Download is far too big, not an editor release.");
                        await dst.WriteAsync(buf.AsMemory(0, n), ct);
                        progress?.Report(received);
                    }
                }

                // Hash, unpacking and renaming (waiting for the virus scanner) off the UI thread
                return await Task.Run(() => InstallAnywhere(zip, version, expected), ct);
            }
            finally
            {
                try { File.Delete(zip); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }

        /// <summary>Install into the first root that works. Then all checked copies, the new one first.</summary>
        internal IReadOnlyList<string> InstallAnywhere(string zip, string version, string expectedHash)
        {
            CheckHash(zip, expectedHash); // wrong hash: never unpack anywhere
            var errors = new List<string>();
            foreach (var root in installRoots)
            {
                try
                {
                    var exe = Install(zip, root, version, expectedHash);
                    var (others, _) = FindExisting();
                    return new[] { exe }.Concat(others.Where(o => !string.Equals(o, exe, StringComparison.OrdinalIgnoreCase))).ToList();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    errors.Add($"{root.Path}: {ex.Message}");
                }
            }
            throw new IOException("The editor could not be stored anywhere: " + string.Join("; ", errors));
        }

        /// <summary>Check the zip and install it into one root (also for tests without network).</summary>
        internal string Install(string zip, EditorInstallRoot root, string version, string expectedHash)
        {
            CheckHash(zip, expectedHash);
            Directory.CreateDirectory(root.Path);
            var tmp = Path.Combine(root.Path, $".tmp-{Guid.NewGuid():N}");
            try
            {
                // ExtractToDirectory rejects entries outside the target folder (../)
                ZipFile.ExtractToDirectory(zip, tmp);
                if (!File.Exists(Path.Combine(tmp, ExeName))) throw new InvalidDataException($"The release has no {ExeName}.");
                File.Copy(zip, Path.Combine(tmp, PackageName(version)));
                if (root.Shared) Harden(tmp);

                var target = VersionDir(root, version);
                for (var attempt = 1; ; attempt++)
                {
                    try
                    {
                        if (Directory.Exists(target)) Directory.Delete(target, recursive: true); // changed or half-done leftovers
                        Directory.Move(tmp, target);
                        break;
                    }
                    catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && attempt < MoveAttempts)
                    {
                        Thread.Sleep(Math.Min(1000, 100 * attempt));
                    }
                }

                // ProgramData may hold versions of other apps: delete nothing there. Old versions in our own folder go.
                if (!root.Shared)
                    foreach (var old in Directory.GetDirectories(root.Path))
                    {
                        var name = Path.GetFileName(old);
                        if (string.Equals(name, version, StringComparison.OrdinalIgnoreCase) || name.StartsWith('.')) continue;
                        TryDeleteDir(old);
                    }

                if (Verify(target, version, expectedHash) is { } problem) throw new InvalidDataException("Installed editor does not match: " + problem);
                return Path.Combine(target, ExeName);
            }
            finally
            {
                TryDeleteDir(tmp);
            }
        }

        /// <summary>
        /// The folder holds the release zip with the pinned hash and exactly its files next to it, byte for byte.
        /// null = fine, else the reason. No extra files (for example a planted hostfxr.dll).
        /// </summary>
        public static string? Verify(string dir, string version, string expectedHash)
        {
            try
            {
                var package = Path.Combine(dir, PackageName(version));
                if (!File.Exists(package)) return "release zip for the check is missing";
                string actual;
                using (var fs = File.OpenRead(package)) actual = Convert.ToHexStringLower(SHA256.HashData(fs));
                if (!string.Equals(actual, expectedHash, StringComparison.OrdinalIgnoreCase)) return "release zip does not match the SHA256";

                using var archive = ZipFile.OpenRead(package);
                var expected = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in archive.Entries)
                    if (!string.IsNullOrEmpty(e.Name)) expected[e.FullName.Replace('/', '\\')] = e;

                var present = Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                    .Select(f => Path.GetRelativePath(dir, f))
                    .Where(f => !string.Equals(f, PackageName(version), StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (present.FirstOrDefault(f => !expected.ContainsKey(f)) is { } extra) return $"changed: extra file {extra}";
                if (expected.Keys.FirstOrDefault(k => !present.Contains(k, StringComparer.OrdinalIgnoreCase)) is { } missing) return $"changed: file missing {missing}";

                foreach (var (rel, entry) in expected)
                {
                    var file = Path.Combine(dir, rel);
                    if (new FileInfo(file).Length != entry.Length) return $"changed: {rel}";
                    using var a = entry.Open();
                    using var b = File.OpenRead(file);
                    if (!SHA256.HashData(a).AsSpan().SequenceEqual(SHA256.HashData(b))) return $"changed: {rel}";
                }
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                return "cannot be checked: " + ex.Message;
            }
        }

        /// <summary>
        /// Shared folder: cut the inheritance from ProgramData (every user may create there).
        /// Write only for the installing user, Administrators and SYSTEM; everybody else reads and runs.
        /// If this fails, the check before each start still protects.
        /// </summary>
        private static void Harden(string dir)
        {
            if (!OperatingSystem.IsWindows()) return;
            try
            {
                var sec = new DirectorySecurity();
                sec.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
                const InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
                void Allow(IdentityReference who, FileSystemRights rights) =>
                    sec.AddAccessRule(new FileSystemAccessRule(who, rights, inherit, PropagationFlags.None, AccessControlType.Allow));
                Allow(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl);
                Allow(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl);
                Allow(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl);
                Allow(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadAndExecute);
                new DirectoryInfo(dir).SetAccessControl(sec);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or IOException or SystemException) { }
        }

        private static void CheckHash(string zip, string expectedHash)
        {
            string actual;
            using (var fs = File.OpenRead(zip)) actual = Convert.ToHexStringLower(SHA256.HashData(fs));
            if (!string.Equals(actual, expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"SHA256 of the editor does not match (expected {expectedHash[..12]}…, got {actual[..12]}…). Download discarded.");
        }

        /// <summary>Call: descriptor as the only path; the editor closes together with audiosynth.</summary>
        /// <param name="section">Open at this section, also in an editor that is already open.</param>
        /// <param name="search">Show and frame this field; only for an editor with <see cref="SupportsSearch(string)"/>.</param>
        public static ProcessStartInfo StartInfo(string exe, string descriptor, int ownerPid, string? section = null, string? search = null)
        {
            var psi = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! };
            psi.ArgumentList.Add(descriptor);
            psi.ArgumentList.Add("--owner-pid");
            psi.ArgumentList.Add(ownerPid.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (section != null)
            {
                psi.ArgumentList.Add("--section");
                psi.ArgumentList.Add(section);
            }
            if (search != null) psi.ArgumentList.Add("--search=" + search);
            return psi;
        }

        /// <summary>Older editors stop with "unknown option" at --search. The bundled or explicit one can be any version,
        /// so the exe itself is asked.</summary>
        public static bool SupportsSearch(string exe)
        {
            try
            {
                var v = FileVersionInfo.GetVersionInfo(exe);
                return SupportsSearch(new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart));
            }
            catch (FileNotFoundException) { return false; }
        }

        internal static bool SupportsSearch(Version editor) => editor >= new Version(0, 5, 0);

        private static void TryDeleteDir(string path)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        [GeneratedRegex(@"^\d{1,4}\.\d{1,4}\.\d{1,4}(-[0-9A-Za-z.-]{1,32})?$")]
        private static partial Regex VersionPattern();

        [GeneratedRegex("^[0-9a-fA-F]{64}$")]
        private static partial Regex HashPattern();
    }

    /// <summary>Is the .NET Desktop Runtime installed? The editor is framework-dependent; audiosynth itself is self-contained.</summary>
    public static class DesktopRuntime
    {
        public static bool IsInstalled(int major = 10)
        {
            var prefix = major + ".";
            foreach (var root in Roots())
            {
                try
                {
                    var dir = Path.Combine(root, "shared", "Microsoft.WindowsDesktop.App");
                    if (Directory.Exists(dir) && Directory.GetDirectories(dir, prefix + "*").Length > 0) return true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
            }
            try
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
                using var fx = hklm.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App");
                if (fx?.GetValueNames().Any(v => v.StartsWith(prefix, StringComparison.Ordinal)) == true) return true;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
            return false;
        }

        private static IEnumerable<string> Roots()
        {
            if (Environment.GetEnvironmentVariable("DOTNET_ROOT") is { Length: > 0 } env) yield return env;
            string? location = null;
            try
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
                location = hklm.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64")?.GetValue("InstallLocation") as string;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
            if (!string.IsNullOrWhiteSpace(location)) yield return location;
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");
        }
    }
}
