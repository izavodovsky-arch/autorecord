namespace Autorecord.Core.Tests;

public sealed class PublicReleaseInstallerTests
{
    [Fact]
    public void PackageInstallerDoesNotBundleTranscriptionModels()
    {
        var repositoryRoot = FindRepositoryRoot();
        var script = File.ReadAllText(Path.Combine(repositoryRoot, "scripts", "package-installer.ps1"));
        var publishScript = File.ReadAllText(Path.Combine(repositoryRoot, "scripts", "publish.ps1"));
        var source = File.ReadAllText(Path.Combine(repositoryRoot, "tools", "installer", "AutorecordInstaller.cs"));

        Assert.DoesNotContain("gigaam-v3-ru-quality", script, StringComparison.Ordinal);
        Assert.DoesNotContain("pyannote-community-1", script, StringComparison.Ordinal);
        Assert.DoesNotContain("pytorch_model.bin", script, StringComparison.Ordinal);
        Assert.DoesNotContain("artifacts\\vendor\\gigaam-worker", publishScript, StringComparison.Ordinal);
        Assert.DoesNotContain("artifacts\\vendor\\pyannote-community-worker", publishScript, StringComparison.Ordinal);
        Assert.DoesNotContain("workers\\gigaam", publishScript, StringComparison.Ordinal);
        Assert.DoesNotContain("workers\\pyannote-community", publishScript, StringComparison.Ordinal);
        Assert.DoesNotContain("new ModelInfo(", source, StringComparison.Ordinal);
        Assert.Contains("GigaAM v3 не входит в установщик", source, StringComparison.Ordinal);
        Assert.Contains("Autorecord-Setup-NoModels.exe", script, StringComparison.Ordinal);
    }

    [Fact]
    public void InstallerShowsAgreementBeforeExtractingPayload()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = File.ReadAllText(Path.Combine(repositoryRoot, "tools", "installer", "AutorecordInstaller.cs"));

        Assert.Contains("ShowWizard", source, StringComparison.Ordinal);
        Assert.Contains("Лицензионное соглашение", source, StringComparison.Ordinal);
        Assert.Contains("Папка установки", source, StringComparison.Ordinal);
        Assert.Contains("Установка", source, StringComparison.Ordinal);
        Assert.Contains("Установка завершена", source, StringComparison.Ordinal);
        Assert.Contains("Открыть Autorecord", source, StringComparison.Ordinal);
        Assert.Contains("Я согласен", source, StringComparison.Ordinal);
        Assert.Contains("GigaAM v3", source, StringComparison.Ordinal);
        Assert.Contains("Pyannote Community-1", source, StringComparison.Ordinal);
        Assert.Contains("участников", source, StringComparison.Ordinal);
        Assert.Contains("ProgressBar", source, StringComparison.Ordinal);

        var agreementIndex = source.IndexOf("ShowWizard", StringComparison.Ordinal);
        var payloadIndex = source.IndexOf("OpenPayloadStream", StringComparison.Ordinal);
        Assert.True(agreementIndex >= 0 && payloadIndex > agreementIndex);
    }

    [Fact]
    public void InstallerWizardPagesHaveRealInitialSizeBeforeAnchoredControlsAreAdded()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = File.ReadAllText(Path.Combine(repositoryRoot, "tools", "installer", "AutorecordInstaller.cs"));

        Assert.Contains("page.Size = WizardPageSize", source, StringComparison.Ordinal);
        Assert.Contains("new Size(620, 376)", source, StringComparison.Ordinal);
        Assert.Contains("_agreeBox.Text = \"Я согласен", source, StringComparison.Ordinal);
    }

    [Fact]
    public void InstallerNormalizesProgramFilesAndRelaunchesElevatedForProtectedInstallRoot()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = File.ReadAllText(Path.Combine(repositoryRoot, "tools", "installer", "AutorecordInstaller.cs"));

        Assert.Contains("NormalizeInstallRoot", source, StringComparison.Ordinal);
        Assert.Contains("Path.Combine(programFiles, \"Autorecord\")", source, StringComparison.Ordinal);
        Assert.Contains("RequiresElevation", source, StringComparison.Ordinal);
        Assert.Contains("Verb = \"runas\"", source, StringComparison.Ordinal);
        Assert.Contains("AssertInstallRootIsSafe", source, StringComparison.Ordinal);
        Assert.Contains("NormalizeInstallPathBox", source, StringComparison.Ordinal);
        Assert.Contains("_installPathBox.Leave += delegate { NormalizeInstallPathBox(showWarning: false); };", source, StringComparison.Ordinal);
    }

    [Fact]
    public void InstallerBuildsAsWindowsApplicationWithoutConsole()
    {
        var repositoryRoot = FindRepositoryRoot();
        var script = File.ReadAllText(Path.Combine(repositoryRoot, "scripts", "package-installer.ps1"));

        Assert.Contains("/target:winexe", script, StringComparison.Ordinal);
        Assert.DoesNotContain("/target:exe", script, StringComparison.Ordinal);
    }

    [Fact]
    public void PublishScriptCleansOutputSoOldBundledWorkersCannotLeakIntoInstaller()
    {
        var repositoryRoot = FindRepositoryRoot();
        var script = File.ReadAllText(Path.Combine(repositoryRoot, "scripts", "publish.ps1"));

        Assert.Contains("Remove-Item $output -Recurse -Force", script, StringComparison.Ordinal);
    }

    [Fact]
    public void WorkerPackagingScriptBuildsGitHubReleaseAssetsReferencedByCatalog()
    {
        var repositoryRoot = FindRepositoryRoot();
        var scriptPath = Path.Combine(repositoryRoot, "scripts", "package-workers.ps1");
        var script = File.ReadAllText(scriptPath);
        var catalog = File.ReadAllText(Path.Combine(repositoryRoot, "models", "catalog.json"));

        Assert.Contains("autorecord-worker-gigaam-win-x64.zip", script, StringComparison.Ordinal);
        Assert.Contains("autorecord-worker-pyannote-community-win-x64.zip", script, StringComparison.Ordinal);
        Assert.Contains("artifacts\\vendor\\gigaam-worker", script, StringComparison.Ordinal);
        Assert.Contains("artifacts\\vendor\\pyannote-community-worker", script, StringComparison.Ordinal);
        Assert.Contains("autorecord-worker-gigaam-win-x64.zip", catalog, StringComparison.Ordinal);
        Assert.Contains("autorecord-worker-pyannote-community-win-x64.zip", catalog, StringComparison.Ordinal);
    }

    [Fact]
    public void StoreMsixPackagingUsesStoreCatalogAndBundlesWorkers()
    {
        var repositoryRoot = FindRepositoryRoot();
        var script = File.ReadAllText(Path.Combine(repositoryRoot, "scripts", "package-store-msix.ps1"));

        Assert.Contains("models\\catalog.store.json", script, StringComparison.Ordinal);
        Assert.Contains("workers\\gigaam", script, StringComparison.Ordinal);
        Assert.Contains("workers\\pyannote-community", script, StringComparison.Ordinal);
        Assert.Contains("makeappx.exe", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("runFullTrust", script, StringComparison.Ordinal);
        Assert.Contains("Zitramonio.28872D036D604", script, StringComparison.Ordinal);
        Assert.Contains("CN=FBE13DD2-2A26-4B36-B9A1-8B674B7465E5", script, StringComparison.Ordinal);
        Assert.Contains("[char]0x0421", script, StringComparison.Ordinal);
        Assert.DoesNotContain("Autorecord-Setup-NoModels.exe", script, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Autorecord.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root.");
    }
}
