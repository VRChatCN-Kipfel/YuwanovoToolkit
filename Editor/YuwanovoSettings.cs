// yuwanovo —— 本地设置（每个工程、每个用户各自独立）
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 存在 <工程>/UserSettings/Yuwanovo.TextureOptimizer.json：
//   · 不写注册表、不联网、不依赖任何外部进程
//   · UserSettings 默认不进版本库，所以 A 用户的排除项不会跑到 B 用户那里
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yuwanovo
{
    [Serializable]
    internal sealed class YuwanovoSettingsData
    {
        public int viewMode;                 // 0 = 全部贴图，1 = 按对象分组
        public int groupDepth = 1;           // 0 基：0 = 模型根，1 = 第 2 层…
        public int sortMode;                 // 0 目录 / 1 字母 / 2 中文优先 / 3 占用大小
        public int currentModule;            // 上次打开的导航页
        public string lastBackupDir = string.Empty;   // 最近一次优化备份目录
        public List<string> excluded = new List<string>();   // 贴图 GUID
    }

    internal static class YuwanovoSettings
    {
        private const string FileName = "Yuwanovo.TextureOptimizer.json";

        private static YuwanovoSettingsData _data;
        private static bool _dirty;

        private static string FilePath
        {
            get
            {
                // Application.dataPath = <工程>/Assets
                string root = Directory.GetParent(Application.dataPath).FullName;
                return Path.Combine(Path.Combine(root, "UserSettings"), FileName);
            }
        }

        private static YuwanovoSettingsData Data
        {
            get
            {
                if (_data != null) return _data;

                _data = new YuwanovoSettingsData();
                try
                {
                    string path = FilePath;
                    if (File.Exists(path))
                    {
                        string json = File.ReadAllText(path);
                        if (!string.IsNullOrEmpty(json))
                        {
                            var loaded = JsonUtility.FromJson<YuwanovoSettingsData>(json);
                            if (loaded != null) _data = loaded;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("yuwanovo: 读取设置失败，使用默认值 — " + ex.Message);
                }

                if (_data.excluded == null) _data.excluded = new List<string>();
                return _data;
            }
        }

        public static int ViewMode
        {
            get { return Data.viewMode; }
            set { if (Data.viewMode != value) { Data.viewMode = value; Save(); } }
        }

        public static int GroupDepth
        {
            get { return Data.groupDepth; }
            set { if (Data.groupDepth != value) { Data.groupDepth = value; Save(); } }
        }

        public static int SortMode
        {
            get { return Data.sortMode; }
            set { if (Data.sortMode != value) { Data.sortMode = value; Save(); } }
        }

        public static List<string> Excluded
        {
            get { return Data.excluded; }
        }

        public static int ModuleIndex
        {
            get { return Data.currentModule; }
            set { if (Data.currentModule != value) { Data.currentModule = value; Save(); } }
        }

        public static string LastBackupDir
        {
            get { return Data.lastBackupDir ?? string.Empty; }
            set
            {
                if (Data.lastBackupDir == value) return;
                Data.lastBackupDir = value;
                Save();
            }
        }


        /// <summary>排除列表变更后调用，落盘。</summary>
        public static void SaveExcluded()
        {
            Save();
        }

        private static void Save()
        {
            try
            {
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                File.WriteAllText(path, JsonUtility.ToJson(Data, true));
                _dirty = false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("yuwanovo: 保存设置失败 — " + ex.Message);
            }
        }
    }
}


