namespace EAappEmulater.Helper;

/// <summary>
/// 管理官方 EA Desktop 隔离副本的检测与准备（供 EAAC 签名校验使用）。
/// </summary>
public static class EADesktopHelper
{
    private const string EaDesktopResourceName = "EAappEmulater.EADesktop.exe";
    private const string EaDesktopRegistrySubKey = @"SOFTWARE\Electronic Arts\EA Desktop";

    private static readonly string PrimaryDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "EAappEmulater");

    private static readonly string FallbackDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EAappEmulater");

    public static string EADesktopFilePath { get; private set; } = Path.Combine(PrimaryDirectory, "EADesktop.exe");

    public static bool IsReady { get; private set; }

    public static void Initialize()
    {
        IsReady = false;

        var officialPath = FindOfficialEADesktopPath();
        if (!string.IsNullOrWhiteSpace(officialPath))
        {
            if (TryPrepareFromFile(officialPath, PrimaryDirectory, out var preparedPath) ||
                TryPrepareFromFile(officialPath, FallbackDirectory, out preparedPath))
            {
                EADesktopFilePath = preparedPath;
                IsReady = true;
                return;
            }
        }

        if (TryPrepareFromEmbeddedResource(PrimaryDirectory, out var embeddedPath) ||
            TryPrepareFromEmbeddedResource(FallbackDirectory, out embeddedPath))
        {
            EADesktopFilePath = embeddedPath;
            IsReady = true;
            return;
        }

        LoggerHelper.Warn(I18nHelper.I18n._("Helper.EADesktopHelper.ResourceNotFound", EaDesktopResourceName));
    }

    private static string FindOfficialEADesktopPath()
    {
        var candidates = new List<string>();

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(EaDesktopRegistrySubKey);
            if (key != null)
            {
                var desktopAppPath = key.GetValue("DesktopAppPath")?.ToString();
                if (!string.IsNullOrWhiteSpace(desktopAppPath))
                    candidates.Add(desktopAppPath);

                var clientPath = key.GetValue("ClientPath")?.ToString();
                if (!string.IsNullOrWhiteSpace(clientPath))
                    candidates.Add(clientPath);
            }
        }
        catch
        {
        }

        candidates.Add(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Electronic Arts",
            "EA Desktop",
            "EA Desktop",
            "EADesktop.exe"));

        var currentProcessPath = Environment.ProcessPath;
        string normalizedCurrentProcessPath = null;
        if (!string.IsNullOrWhiteSpace(currentProcessPath))
        {
            try
            {
                normalizedCurrentProcessPath = Path.GetFullPath(currentProcessPath);
            }
            catch
            {
                normalizedCurrentProcessPath = currentProcessPath;
            }
        }

        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate) || !File.Exists(candidate))
                continue;

            try
            {
                var normalizedCandidate = Path.GetFullPath(candidate);
                if (!string.IsNullOrWhiteSpace(normalizedCurrentProcessPath) &&
                    string.Equals(normalizedCandidate, normalizedCurrentProcessPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var versionInfo = FileVersionInfo.GetVersionInfo(normalizedCandidate);
                if (string.Equals(versionInfo.OriginalFilename, "EAappEmulater.dll", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return normalizedCandidate;
            }
            catch
            {
            }
        }

        return null;
    }

    private static bool TryPrepareFromFile(string sourcePath, string targetDirectory, out string targetPath)
    {
        targetPath = Path.Combine(targetDirectory, "EADesktop.exe");

        try
        {
            Directory.CreateDirectory(targetDirectory);

            var sourceInfo = new FileInfo(sourcePath);
            var targetInfo = new FileInfo(targetPath);

            if (!targetInfo.Exists ||
                targetInfo.Length != sourceInfo.Length ||
                targetInfo.LastWriteTimeUtc != sourceInfo.LastWriteTimeUtc)
            {
                File.Copy(sourcePath, targetPath, true);
            }

            LoggerHelper.Info(I18nHelper.I18n._("Helper.EADesktopHelper.ExtractSuccess", targetPath));
            return true;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.EADesktopHelper.ExtractError", targetPath, ex));
            return false;
        }
    }

    private static bool TryPrepareFromEmbeddedResource(string targetDirectory, out string targetPath)
    {
        targetPath = Path.Combine(targetDirectory, "EADesktop.exe");

        try
        {
            using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(EaDesktopResourceName);
            if (resource == null)
                return false;

            Directory.CreateDirectory(targetDirectory);
            using var output = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None);
            resource.CopyTo(output);

            LoggerHelper.Info(I18nHelper.I18n._("Helper.EADesktopHelper.ExtractSuccess", targetPath));
            return true;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.EADesktopHelper.ExtractError", targetPath, ex));
            return false;
        }
    }
}
