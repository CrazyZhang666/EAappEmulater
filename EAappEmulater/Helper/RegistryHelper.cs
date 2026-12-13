using EAappEmulater.Core;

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

            return regKey.GetValue(keyName).ToString();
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
    /// 将 ClientPath 指向当前用户目录中的官方 EA Desktop。
    /// </summary>
    public static void CheckAndAddEaAppRegistryKey()
    {
        
        /*
         * 这样可以解决F1 23等游戏不安装EA Desktop/Origin并且注册表ClientPath路径没有程序则没办法启动的问题
         * 还能顺便解决TTF2等游戏启动的时候会弹出EA App的问题
         * 使用sdiagnhost能避免cmdkey弹个不停的问题
         * 千万不能为空，否则老一点有检测的游戏都会无法启动
         * 2026-12-13更新，改为指向程序内释放的官方EADesktop.exe，战地1和战地5现在启动会校验EADesktop.exe
         */
        
        try
        {
            using var localMachine = Registry.LocalMachine;
            using var newSubKey = localMachine.CreateSubKey(@"SOFTWARE\Wow6432Node\Origin", true);
            newSubKey.SetValue("ClientPath", EADesktopHelper.EADesktopFilePath, RegistryValueKind.String);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(I18nHelper.I18n._("Helper.RegistryHelper.UpdateClientPathError", ex));
        }
    }
}
