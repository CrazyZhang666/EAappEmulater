using EAappEmulater.Core;
using EAappEmulater.Models;

namespace EAappEmulater.Helper;

public static class RegistryHelper
{
    /// <summary>
    /// 读取注册表
    /// </summary>
    public static string GetRegistryTargetVaule(string regPath, string keyName)
    {
        try
        {
            var localMachine = Registry.LocalMachine;

            using var regKey = localMachine.OpenSubKey(regPath);
            if (regKey is null)
                return string.Empty;

            return regKey.GetValue(keyName)?.ToString() ?? string.Empty;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.RegistryHelper.GetRegistryTargetVauleError", regPath, keyName, ex));
            return string.Empty;
        }
    }

    /// <summary>
    /// 写入注册表
    /// </summary>
    public static void SetRegistryTargetVaule(string regPath, string keyName, string value)
    {
        try
        {
            var localMachine = Registry.LocalMachine;

            // 创建注册表，如果已经存在则不影响
            using var regKey = localMachine.CreateSubKey(regPath, true);
            if (regKey is null)
                return;

            regKey.SetValue(keyName, value);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.RegistryHelper.SetRegistryTargetVaule", regPath, keyName, value, ex));
        }
    }

    /// <summary>
    /// 读取注册表EA游戏安装目录
    /// </summary>
    public static string GetRegistryInstallDir(string regPath)
    {
        var dirPath = GetRegistryTargetVaule(regPath, "Install Dir");
        if (string.IsNullOrWhiteSpace(dirPath))
            return string.Empty;

        return Directory.Exists(dirPath) ? dirPath : string.Empty;
    }

    /// <summary>
    /// 读取注册表EA游戏语言信息
    /// </summary>
    /// <param name="regPath"></param>
    /// <returns></returns>
    public static string GetRegistryLocale(string regPath)
    {
        var dirPath = GetRegistryTargetVaule(regPath, "Locale");
        if (string.IsNullOrWhiteSpace(dirPath))
            return string.Empty;

        return dirPath;
    }

    /// <summary>
    /// 获取当前游戏安装语言
    /// </summary>
    public static string GetLocaleByContentId(string contentId)
    {
        if (Base.GameRegistryDb.TryGetValue(contentId, out List<string> regs))
        {
            foreach (var reg in regs)
            {
                var locale = GetRegistryTargetVaule(reg, "Locale");
                if (!string.IsNullOrWhiteSpace(locale))
                    return locale;
            }
        }

        return "en_US";
    }

    /// <summary>
    /// 获取当前游戏安装路径
    /// </summary>
    public static string GetInstallDirByContentId(string contentId)
    {
        if (Base.GameRegistryDb.TryGetValue(contentId, out List<string> regs))
        {
            foreach (var reg in regs)
            {
                var locale = GetRegistryTargetVaule(reg, "Install Dir");
                if (!string.IsNullOrWhiteSpace(locale))
                    return locale;
            }
        }

        return "";
    }

    /// <summary>
    /// 获取Origin/EA App注册表情况并且每次启动都直接写入
    /// </summary>
    public static void CheckAndAddEaAppRegistryKey()
    {
        /*
         * 这样可以解决F1 23等游戏不安装EA Desktop/Origin并且注册表ClientPath路径没有程序则没办法启动的问题
         * 还能顺便解决TTF2等游戏启动的时候会弹出EA App的问题
         * 2026-12更新：EAAC 启动战地1/战地5会校验 Origin\ClientPath 指向的 EADesktop.exe 官方数字签名，
         * 因此初始化及启动 EAAC 游戏时指向隔离的官方 EADesktop.exe；启动非 EAAC 游戏（如 BF4）时切换为 sdiagnhost.exe
         */

        SetOriginClientPath(true);
        RepairBattlefield4Registry();
    }

    /// <summary>
    /// 根据当前启动的游戏类型动态切换 Origin\ClientPath
    /// </summary>
    public static void SetOriginClientPathForGame(GameInfo gameInfo)
    {
        bool needOfficialEaDesktop = gameInfo != null
            && gameInfo.IsEAAC
            && string.Equals(gameInfo.AppName, "EAAntiCheat.GameServiceLauncher.exe", StringComparison.OrdinalIgnoreCase);

        SetOriginClientPath(needOfficialEaDesktop);
    }

    /// <summary>
    /// 设置 HKLM\SOFTWARE\Wow6432Node\Origin\ClientPath
    /// </summary>
    public static void SetOriginClientPath(bool useOfficialEaDesktop)
    {
        try
        {
            using var localMachine = Registry.LocalMachine;
            using var newSubKey = localMachine.CreateSubKey(@"SOFTWARE\Wow6432Node\Origin", true);

            if (newSubKey is not null)
            {
                var clientPath = useOfficialEaDesktop && EADesktopHelper.IsReady && File.Exists(EADesktopHelper.EADesktopFilePath)
                    ? EADesktopHelper.EADesktopFilePath
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "sdiagnhost.exe");

                newSubKey.SetValue("ClientPath", clientPath, RegistryValueKind.String);
                LoggerHelper.Info($"已切换 Origin ClientPath: {clientPath}");
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.RegistryHelper.UpdateClientPathError", ex));
        }
    }

    /// <summary>
    /// 自动修复战地4注册表中损坏的 GDFBinary 路径与尾部缺失的 Install Dir 斜杠
    /// </summary>
    public static void RepairBattlefield4Registry()
    {
        var bf4SubKeys = new[]
        {
            @"SOFTWARE\EA Games\Battlefield 4",
            @"SOFTWARE\WOW6432Node\EA Games\Battlefield 4"
        };

        foreach (var subKeyPath in bf4SubKeys)
        {
            try
            {
                using var regKey = Registry.LocalMachine.OpenSubKey(subKeyPath, true);
                if (regKey is null)
                    continue;

                var installDir = regKey.GetValue("Install Dir")?.ToString();
                if (string.IsNullOrWhiteSpace(installDir) || !Directory.Exists(installDir))
                    continue;

                var normalizedInstallDir = installDir.TrimEnd('\\') + "\\";
                if (!string.Equals(installDir, normalizedInstallDir, StringComparison.Ordinal))
                {
                    regKey.SetValue("Install Dir", normalizedInstallDir, RegistryValueKind.String);
                    LoggerHelper.Info($"已修复战地4注册表 Install Dir ({subKeyPath}): {normalizedInstallDir}");
                }

                var locale = regKey.GetValue("Locale")?.ToString();
                if (string.IsNullOrWhiteSpace(locale))
                    locale = regKey.GetValue("locale")?.ToString();
                if (string.IsNullOrWhiteSpace(locale))
                    locale = "en_US";

                var installerDir = Path.Combine(normalizedInstallDir, "__Installer");
                if (!Directory.Exists(installerDir))
                    continue;

                RepairGdfBinaryValue(regKey, subKeyPath, "GDFBinary", installerDir, locale, false);
                RepairGdfBinaryValue(regKey, subKeyPath, "GDFBinary64", installerDir, locale, true);
            }
            catch (Exception ex)
            {
                LoggerHelper.Error($"修复战地4注册表失败 ({subKeyPath}): {ex.Message}");
            }
        }
    }

    private static void RepairGdfBinaryValue(RegistryKey regKey, string subKeyPath, string valueName, string installerDir, string locale, bool is64Bit)
    {
        var currentPath = regKey.GetValue(valueName)?.ToString();
        if (!string.IsNullOrWhiteSpace(currentPath) && File.Exists(currentPath))
            return;

        var preferredFileName = is64Bit ? $"GDFBinary_{locale}_64.dll" : $"GDFBinary_{locale}.dll";
        var preferredPath = Path.Combine(installerDir, preferredFileName);

        string resolvedPath = null;
        if (File.Exists(preferredPath))
        {
            resolvedPath = preferredPath;
        }
        else if (is64Bit)
        {
            resolvedPath = Directory.GetFiles(installerDir, "GDFBinary_*_64.dll").FirstOrDefault();
        }
        else
        {
            resolvedPath = Directory.GetFiles(installerDir, "GDFBinary_*.dll")
                .FirstOrDefault(path => !Path.GetFileName(path).EndsWith("_64.dll", StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(resolvedPath) && File.Exists(resolvedPath))
        {
            regKey.SetValue(valueName, resolvedPath, RegistryValueKind.String);
            LoggerHelper.Info($"已修复战地4注册表 {valueName} ({subKeyPath}): {resolvedPath}");
        }
    }
}
