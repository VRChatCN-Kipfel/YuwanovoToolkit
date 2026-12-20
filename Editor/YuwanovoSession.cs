// yuwanovo —— 一次会话内共享"当前模型"
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 在任一模块里拖入/选中模型后，其它模块切过去会自动沿用同一个模型；
// 关闭插件窗口（OnEnable）时清空，不做跨会话记忆。
using UnityEngine;

namespace Yuwanovo
{
    internal static class YuwanovoSession
    {
        public static GameObject Root;
        public static string Label = string.Empty;

        public static void Set(GameObject root, string label)
        {
            Root = root;
            Label = label ?? (root != null ? root.name : string.Empty);
        }

        public static void Clear()
        {
            Root = null;
            Label = string.Empty;
        }
    }
}
