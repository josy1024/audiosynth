using System.IO.Compression;
using System.Security.Cryptography;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Settings editor download and checks, ported from PraxisRecorder (same design).</summary>
public sealed class ConfigEditorToolTests : IDisposable
{
    private const string Version = "0.2.0";
    private readonly string root = Path.Combine(Path.GetTempPath(), "audiosynth-editor-tests", Guid.NewGuid().ToString("N"));

    private string Dir(string name)
    {
        var d = Path.Combine(root, name);
        Directory.CreateDirectory(d);
        return d;
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); } catch (Exception) { /* temp folder */ }
    }

    private static ToolsSettings Options(string? sha = null, bool allow = true, string path = "") => new()
    {
        ConfigEditorVersion = Version,
        ConfigEditorSha256 = sha ?? new string('a', 64),
        AllowDownload = allow,
        ConfigEditorPath = path,
    };

    private ConfigEditorTool Tool(ToolsSettings o, bool runtime = true) => new(
        o, Dir("app"),
        new[]
        {
            new EditorInstallRoot(Path.Combine(root, "programdata", "JsonConfigEditor"), Shared: true),
            new EditorInstallRoot(Path.Combine(root, "localappdata", "AudioSynth", "tools", "JsonConfigEditor"), Shared: false),
        },
        () => runtime);

    private static EditorInstallRoot Shared(ConfigEditorTool t) => t.InstallRoots[0];
    private static EditorInstallRoot Local(ConfigEditorTool t) => t.InstallRoots[1];

    private (string Zip, string Hash) MakeZip(string exeName = ConfigEditorTool.ExeName)
    {
        var src = Dir("zipsrc-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(Path.Combine(src, exeName), "MZ fake");
        Directory.CreateDirectory(Path.Combine(src, "de"));
        File.WriteAllText(Path.Combine(src, "de", "JsonConfigEditor.resources.dll"), "res");
        File.WriteAllText(Path.Combine(src, "README.md"), "hi");
        var zip = Path.Combine(root, Guid.NewGuid().ToString("N") + ".zip");
        ZipFile.CreateFromDirectory(src, zip);
        using var fs = File.OpenRead(zip);
        return (zip, Convert.ToHexStringLower(SHA256.HashData(fs)));
    }

    [Fact]
    public void Default_roots_are_programdata_first_then_own_localappdata()
    {
        var t = ConfigEditorTool.CreateDefault(new ToolsSettings());
        Assert.EndsWith(Path.Combine("JsonConfigEditor"), Shared(t).Path);
        Assert.True(Shared(t).Shared);
        Assert.EndsWith(Path.Combine("AudioSynth", "tools", "JsonConfigEditor"), Local(t).Path);
        Assert.False(Local(t).Shared);
    }

    [Fact]
    public void Download_installs_into_programdata_with_package_for_later_checks()
    {
        var (zip, hash) = MakeZip();
        var t = Tool(Options(hash));

        var exes = t.InstallAnywhere(zip, Version, hash);

        var dir = Path.Combine(Shared(t).Path, Version);
        Assert.Equal(Path.Combine(dir, ConfigEditorTool.ExeName), exes[0]);
        Assert.True(File.Exists(Path.Combine(dir, ConfigEditorTool.PackageName(Version))));
        Assert.Null(ConfigEditorTool.Verify(dir, Version, hash));
        var plan = t.Plan();
        Assert.Equal(EditorPlanKind.Launch, plan.Kind);
        Assert.Equal(exes[0], plan.ExePath);
    }

    [Fact]
    public void Programdata_not_writable_falls_back_to_localappdata()
    {
        var (zip, hash) = MakeZip();
        var t = Tool(Options(hash));
        Write(Shared(t).Path, "not a folder"); // folder cannot be created

        var exes = t.InstallAnywhere(zip, Version, hash);

        Assert.StartsWith(Local(t).Path, exes[0]);
        Assert.Equal(EditorPlanKind.Launch, t.Plan().Kind);
    }

    [Fact]
    public void Candidates_are_explicit_bundled_next_to_exe_then_verified_downloads()
    {
        var (zip, hash) = MakeZip();
        var explicitExe = Path.Combine(root, "mine", ConfigEditorTool.ExeName);
        Write(explicitExe, "x");
        var t = Tool(Options(hash, path: explicitExe));
        t.Install(zip, Local(t), Version, hash);
        t.Install(zip, Shared(t), Version, hash);
        Write(t.BundledExe, "x");
        Write(t.NextToAppExe, "x");

        var c = t.Plan().Candidates!;

        Assert.Equal(5, c.Count);
        Assert.Equal(explicitExe, c[0]);
        Assert.Equal(t.BundledExe, c[1]);
        Assert.Equal(t.NextToAppExe, c[2]);
        Assert.StartsWith(Shared(t).Path, c[3]);
        Assert.StartsWith(Local(t).Path, c[4]);
    }

    [Theory]
    [InlineData("changed")]
    [InlineData("extra")]
    [InlineData("nopackage")]
    public void Tampered_copy_is_never_started(string how)
    {
        var (zip, hash) = MakeZip();
        var t = Tool(Options(hash));
        var exe = t.Install(zip, Shared(t), Version, hash);
        var dir = Path.GetDirectoryName(exe)!;
        switch (how)
        {
            case "changed": File.WriteAllText(exe, "MZ evil"); break;
            case "extra": File.WriteAllText(Path.Combine(dir, "hostfxr.dll"), "evil"); break;
            case "nopackage": File.Delete(Path.Combine(dir, ConfigEditorTool.PackageName(Version))); break;
        }

        var plan = t.Plan();

        Assert.Equal(EditorPlanKind.OfferDownload, plan.Kind);
        Assert.Null(plan.Candidates);
        Assert.Contains("changed", plan.Reason);

        // Downloading again repairs the folder
        t.InstallAnywhere(zip, Version, hash);
        Assert.Equal(EditorPlanKind.Launch, t.Plan().Kind);
    }

    [Fact]
    public void Wrong_hash_is_rejected_and_nothing_installed()
    {
        var (zip, _) = MakeZip();
        var t = Tool(Options());
        var ex = Assert.Throws<InvalidDataException>(() => t.InstallAnywhere(zip, Version, new string('b', 64)));
        Assert.Contains("SHA256", ex.Message);
        Assert.False(Directory.Exists(Path.Combine(Shared(t).Path, Version)));
        Assert.False(Directory.Exists(Path.Combine(Local(t).Path, Version)));
        Assert.Equal(EditorPlanKind.OfferDownload, t.Plan().Kind);
    }

    [Fact]
    public void Old_versions_go_only_in_own_folder_not_in_shared_programdata()
    {
        var (zip, hash) = MakeZip();
        var t = Tool(Options(hash));
        Write(Path.Combine(Shared(t).Path, "0.1.0", ConfigEditorTool.ExeName), "other app");
        Write(Path.Combine(Local(t).Path, "0.1.0", ConfigEditorTool.ExeName), "old");

        t.Install(zip, Shared(t), Version, hash);
        t.Install(zip, Local(t), Version, hash);

        Assert.True(Directory.Exists(Path.Combine(Shared(t).Path, "0.1.0")));
        Assert.False(Directory.Exists(Path.Combine(Local(t).Path, "0.1.0")));
    }

    [Fact]
    public void Release_without_exe_is_rejected()
    {
        var (zip, hash) = MakeZip("other.exe");
        var t = Tool(Options(hash));
        Assert.ThrowsAny<Exception>(() => t.InstallAnywhere(zip, Version, hash));
        Assert.False(Directory.Exists(Path.Combine(Shared(t).Path, Version)));
    }

    [Fact]
    public void Missing_runtime_means_hint_even_if_editor_exists()
    {
        var (zip, hash) = MakeZip();
        var t = Tool(Options(hash), runtime: false);
        t.Install(zip, Shared(t), Version, hash);
        Assert.Equal(EditorPlanKind.NeedsRuntime, t.Plan().Kind);
    }

    [Fact]
    public void Download_off_or_unpinned_means_fallback_no_network()
    {
        Assert.Equal(EditorPlanKind.Fallback, Tool(Options(allow: false)).Plan().Kind);
        Assert.Equal(EditorPlanKind.Fallback, Tool(Options(sha: "")).Plan().Kind);
        Assert.Equal(EditorPlanKind.Fallback, Tool(new ToolsSettings { ConfigEditorVersion = "..\\evil", ConfigEditorSha256 = new string('a', 64) }).Plan().Kind);
        Assert.Equal(EditorPlanKind.OfferDownload, Tool(Options()).Plan().Kind);
    }

    [Fact]
    public void Bundled_editor_is_used_even_without_download_allowed()
    {
        var t = Tool(Options(allow: false));
        Write(t.BundledExe, "x");
        Assert.Equal(t.BundledExe, t.Plan().ExePath);
    }

    [Fact]
    public void Missing_explicit_path_falls_through_to_download_offer()
    {
        var t = Tool(Options(path: Path.Combine(root, "nowhere", ConfigEditorTool.ExeName)));
        var plan = t.Plan();
        Assert.Equal(EditorPlanKind.OfferDownload, plan.Kind);
        Assert.Contains("ConfigEditorPath", plan.Reason);
    }

    [Fact]
    public void Download_url_is_built_from_pinned_version()
    {
        Assert.Equal("https://github.com/josy1024/json-config-editor/releases/download/v0.2.0/JsonConfigEditor-0.2.0-win-x64.zip",
            Tool(Options()).DownloadUrl);
    }

    [Fact]
    public void Shipped_defaults_pin_a_real_release()
    {
        var o = new ToolsSettings();
        Assert.Matches(@"^\d+\.\d+\.\d+$", o.ConfigEditorVersion);
        Assert.Matches("^[0-9a-f]{64}$", o.ConfigEditorSha256);
        Assert.True(o.AllowDownload);
        Assert.True(ConfigEditorTool.SupportsSearch(new Version(o.ConfigEditorVersion))); // the >_ palette jumps to a field
        Assert.Equal(EditorPlanKind.OfferDownload, Tool(o).Plan().Kind);
    }

    [Fact]
    public void The_shipped_settings_pin_the_same_editor_as_the_code()
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")),
            documentOptions: new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true })!["Tools"]!;
        var o = new ToolsSettings();
        Assert.Equal(o.ConfigEditorVersion, (string?)json["ConfigEditorVersion"]);
        Assert.Equal(o.ConfigEditorSha256, (string?)json["ConfigEditorSha256"]);
    }

    [Fact]
    public void Start_info_passes_descriptor_and_owner()
    {
        var psi = ConfigEditorTool.StartInfo(@"C:\t\JsonConfigEditor.exe", @"C:\Program Files\AudioSynth\appsettings.editor.json", 4711);
        Assert.Equal(new[] { @"C:\Program Files\AudioSynth\appsettings.editor.json", "--owner-pid", "4711" }, psi.ArgumentList);
        Assert.False(psi.UseShellExecute);
    }
}
