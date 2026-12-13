namespace EAappEmulater.Helper;

/// <summary>
/// 管理内嵌官方 EA Desktop 的释放与清理。
/// </summary>
public static class EADesktopHelper
{
    private const string EaDesktopResourceName = "EAappEmulater.EADesktop.exe";

    public static readonly string DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EAappEmulater");
    public static readonly string EADesktopFilePath = Path.Combine(DataDirectory, "EADesktop.exe");

    private static bool _initialized;

    public static void Initialize()
    {
        _initialized = true;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Cleanup();

        try
        {
            Directory.CreateDirectory(DataDirectory);
            using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(EaDesktopResourceName) ?? throw new InvalidOperationException(I18nHelper.I18n._("Helper.EADesktopHelper.ResourceNotFound", EaDesktopResourceName));
            using var output = new FileStream(EADesktopFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            resource.CopyTo(output);
            LoggerHelper.Info(I18nHelper.I18n._("Helper.EADesktopHelper.ExtractSuccess", EADesktopFilePath));
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.EADesktopHelper.ExtractError", EADesktopFilePath, ex));
        }
    }

    public static void Cleanup()
    {
        if (!_initialized)
            return;

        _initialized = false;

        try
        {
            File.Delete(EADesktopFilePath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.EADesktopHelper.CleanupError", EADesktopFilePath, ex));
        }
    }
}
