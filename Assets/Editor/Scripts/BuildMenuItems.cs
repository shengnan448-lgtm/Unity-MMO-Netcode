using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HybridCLR.Editor;
using HybridCLR.Editor.Commands;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
public static class BuildMenuItems
{
    public const string rootFolderPath = "Builds";
    public const string serverFolderPath = "Server";
    public const string clientFolderPath = "Client";

    [MenuItem("Project/Build/Server")]
    public static void Server()
    {
        Debug.Log("开始构建服务端");
        BuildFilterAssemblies.serverMode = true;
        // 服务器使用 Mono 脚本后端：MongoDB.Driver 依赖 IL2CPP 不支持的反射(如 Module.GetPEKind)，仅 Mono 可用
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        Debug.Log("服务器脚本后端已切换为 Mono");
        // 关闭HybridCLR
        SettingsUtil.Enable = false;
        // 关闭Addressables
        AddressableAssetSettingsDefaultObject.Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;

        List<string> sceneList = new List<string>(EditorSceneManager.sceneCountInBuildSettings);
        for (int i = 0; i < EditorSceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            if (scenePath != null && !scenePath.Contains("Client"))
            {
                Debug.Log("添加场景:" + scenePath);
                sceneList.Add(scenePath);
            }
        }
        string projectRootPath = new DirectoryInfo(Application.dataPath).Parent.FullName;
        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions()
        {
            scenes = sceneList.ToArray(),
            target = BuildTarget.StandaloneWindows64,
            subtarget = (int)StandaloneBuildSubtarget.Server,
            locationPathName = $"{projectRootPath}/{rootFolderPath}/{serverFolderPath}/Server.exe"
        };
        string hideFolder = "Assets/Scripts/HotUpdate";
        HideFolder(hideFolder);
        try
        {
            BuildPipeline.BuildPlayer(buildPlayerOptions);
            Debug.Log("完成构建服务端");
        }
        catch (System.Exception)
        {
            throw;
        }
        finally
        {
            RecoverFolder(hideFolder);
            // 还原HybridCLR
            SettingsUtil.Enable = true;
            // 还原Addressables
            AddressableAssetSettingsDefaultObject.Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.PreferencesValue;
        }
    }
    [MenuItem("Project/Build/NewClient")]
    public static void NewClient()
    {
        Debug.Log("开始构建客户端");
        BuildFilterAssemblies.serverMode = false;
        // 客户端使用 IL2CPP 脚本后端：配合 HybridCLR(华佗) 热更
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.IL2CPP);
        Debug.Log("客户端脚本后端已切换为 IL2CPP");
        string hideFolder = "Assets/Scripts/Server";
        HideFolder(hideFolder);

        // 关闭 Addressables 的 BuildLayout 报告生成:
        // 该报告文件较大(约12MB), 构建时被反复写入/读取, 易被安全软件(360)/文件锁干扰,
        // 导致构建报错 "Cannot read BuildLayout header, BuildLayout has not open for a file"。
        // 该报告仅用于调试分析, 关闭不影响资源构建与远程加载。
        ProjectConfigData.GenerateBuildLayout = false;

        // 记录原始 Addressables 配置, 构建后还原
        AddressableAssetSettings addrSettings = AddressableAssetSettingsDefaultObject.Settings;
        string originalProfileId = null;
        if (addrSettings != null)
        {
            originalProfileId = addrSettings.activeProfileId;
            // 客户端从远程加载: 切换到 Net profile (Remote.LoadPath = http://localhost:8080/)
            string netProfileId = addrSettings.profileSettings.GetProfileId("Net");
            if (!string.IsNullOrEmpty(netProfileId))
            {
                addrSettings.activeProfileId = netProfileId;
                Debug.Log($"[BuildMenuItems] 已切换 Addressables Profile 到 Net (id={netProfileId})");
            }
            else
            {
                Debug.LogWarning("[BuildMenuItems] 未找到名为 Net 的 Addressables Profile, 保持当前 Profile");
            }
            // 确保 Addressables content 随 player 构建(生成远端包)
            addrSettings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
        }
        try
        {
            // HybridCLR构建准备
            PrebuildCommand.GenerateAll();
            // 搬运dll文本文件
            GenerateDllBytesFile();
            // 清理可能存在的Addressables缓存
            string catalogPath = $"{Application.persistentDataPath}/com.unity.addressables";
            if (Directory.Exists(catalogPath)) Directory.Delete(catalogPath, true);
            List<string> sceneList = new List<string>(EditorSceneManager.sceneCountInBuildSettings);
            for (int i = 0; i < EditorSceneManager.sceneCountInBuildSettings; i++)
            {
                string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
                if (scenePath != null && !scenePath.Contains("Server"))
                {
                    Debug.Log("添加场景:" + scenePath);
                    sceneList.Add(scenePath);
                }
            }

            string projectRootPath = new DirectoryInfo(Application.dataPath).Parent.FullName;
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions()
            {
                scenes = sceneList.ToArray(),
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                locationPathName = $"{projectRootPath}/{rootFolderPath}/{clientFolderPath}/Client.exe"
            };
            BuildPipeline.BuildPlayer(buildPlayerOptions);
            // Addressables会自动构建
            Debug.Log("完成构建客户端");
        }
        catch (System.Exception)
        {
            throw;
        }
        finally
        {
            RecoverFolder(hideFolder);
            // 还原 Addressables 配置
            if (addrSettings != null)
            {
                if (!string.IsNullOrEmpty(originalProfileId)) addrSettings.activeProfileId = originalProfileId;
                addrSettings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.PreferencesValue;
            }
        }
    }


    [MenuItem("Project/Build/UpdateClient")]
    public static void UpdateClient()
    {
        Debug.Log("开始构建客户端更新包");
        BuildFilterAssemblies.serverMode = false;
        // 客户端更新包基于 IL2CPP（与客户端一致）
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.IL2CPP);
        string hideFolder = "Assets/Scripts/Server";
        HideFolder(hideFolder);
        try
        {
            CompileDllCommand.CompileDllActiveBuildTarget();
            GenerateDllBytesFile();
            string path = ContentUpdateScript.GetContentStateDataPath(false);
            AddressableAssetSettings addressableAssetSettings = AddressableAssetSettingsDefaultObject.Settings;
            ContentUpdateScript.BuildContentUpdate(addressableAssetSettings, path);
            Debug.Log("完成构建客户端更新包");
        }
        catch (System.Exception)
        {
            throw;
        }
        finally
        {
            RecoverFolder(hideFolder);
        }

    }

    [MenuItem("Project/Build/GenerateDllBytesFile")]
    public static void GenerateDllBytesFile()
    {
        Debug.Log("开始生成dll文本文件");
        string aotUpdateDllDirPath = System.Environment.CurrentDirectory + "\\" + SettingsUtil.GetAssembliesPostIl2CppStripDir(EditorUserBuildSettings.activeBuildTarget).Replace('/', '\\');
        string hotUpdateDllDirPath = System.Environment.CurrentDirectory + "\\" + SettingsUtil.GetHotUpdateDllsOutputDirByTarget(EditorUserBuildSettings.activeBuildTarget).Replace('/', '\\');
        string aotDllTextDirPath = System.Environment.CurrentDirectory + "\\Assets\\Scripts\\DllBytes\\Aot";
        string hotUpdateDllTextDirPath = System.Environment.CurrentDirectory + "\\Assets\\Scripts\\DllBytes\\HotUpdate";

        foreach (var dllName in SettingsUtil.AOTAssemblyNames)
        {
            string path = $"{aotUpdateDllDirPath}\\{dllName}.dll";
            if (File.Exists(path))
            {
                File.Copy(path, $"{aotDllTextDirPath}\\{dllName}.dll.bytes", true);
            }
            else
            {
                path = $"{hotUpdateDllDirPath}\\{dllName}.dll";
                File.Copy(path, $"{aotDllTextDirPath}\\{dllName}.dll.bytes", true);
            }
        }
        foreach (var dllName in SettingsUtil.HotUpdateAssemblyNamesExcludePreserved)
        {
            File.Copy($"{hotUpdateDllDirPath}\\{dllName}.dll", $"{hotUpdateDllTextDirPath}\\{dllName}.dll.bytes", true);
        }
        AssetDatabase.Refresh();
        Debug.Log("完成生成dll文本文件");
    }

    private static void HideFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            string newPath = $"{folder}~";
            try
            {
                Directory.Move(folder, newPath);
            }
            catch (System.Exception ex)
            {
                // 移动整目录常被安全软件(如360)/文件锁拦截(Directory.Move → IOException Access denied)。
                // 这里降级为警告并继续, 不再中断构建:
                // 客户端/服务器程序集的真正排除已由 BuildFilterAssemblies(IFilterBuildAssemblies) 在构建阶段完成,
                // 因此未移动文件夹不会导致 Server/HotUpdate 代码进入错误的构建产物。
                Debug.LogWarning($"[BuildMenuItems] 未能隐藏 {folder} 文件夹: {ex.Message}。继续构建, 由 BuildFilterAssemblies 过滤程序集。");
                return;
            }
            try { File.Delete($"{folder}.meta"); } catch (System.Exception) { /* meta 删除失败可忽略 */ }
            Debug.Log($"隐藏了{folder}文件夹");
            AssetDatabase.Refresh();
        }
    }
    private static void RecoverFolder(string folder)
    {
        string newPath = $"{folder}~";
        if (Directory.Exists(newPath))
        {
            Directory.Move(newPath, folder);
            Debug.Log($"恢复了{folder}文件夹");
            AssetDatabase.Refresh();
        }
    }
}
