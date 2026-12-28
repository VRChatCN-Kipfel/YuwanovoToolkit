// yuwanovo —— 贴图工具箱主窗口
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 结构：顶部导航栏（点开是功能列表） + 页面内容区
// 新增功能：在 CreateModules() 里加一行即可，导航栏自动出现
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Yuwanovo
{
    /// <summary>一个功能页。新功能实现这个接口，注册到 YuwanovoWindow.CreateModules()。</summary>
    internal interface IYuwanovoModule
    {
        /// <summary>导航栏里显示的名字。</summary>
        string Name { get; }

        /// <summary>画这一页的内容。</summary>
        void Draw();
    }

    /// <summary>主窗口：顶部导航栏 + 内容区。</summary>
    public class YuwanovoWindow : EditorWindow
    {
        private const string NavTitle = "yuwanovo";

        private readonly List<IYuwanovoModule> _modules = new List<IYuwanovoModule>();
        private int _current = -1;
        private Vector2 _scroll;
        private bool _optimizeMode;

        [MenuItem("yuwanovo/打开主窗口", false, 1)]
        public static void Open()
        {
            YuwanovoWindow w = GetWindow<YuwanovoWindow>();
            w.titleContent = new GUIContent(NavTitle);
            w.minSize = new Vector2(760, 480);
            w.Show();
            w.Repaint();
        }

        private void OnEnable()
        {
            _modules.Clear();
            CreateModules(_modules);

            TextureTunerModule.RecoverPreviewState();   // 上次预览没还原的话先修回来
            YuwanovoSession.Clear();   // 重新打开窗口 = 新会话，不沿用上次的模型
            AssemblyReloadEvents.beforeAssemblyReload -= TextureTunerModule.StopPreviewGlobal;
            AssemblyReloadEvents.beforeAssemblyReload += TextureTunerModule.StopPreviewGlobal;
            TextureOptimizerModule.ResetState();   // 贴图模块的状态都是 static，必须手动清
            AssemblyReloadEvents.beforeAssemblyReload -= TextureOptimizerModule.ExitSceneIsolation;
            AssemblyReloadEvents.beforeAssemblyReload += TextureOptimizerModule.ExitSceneIsolation;

            // 每次打开都回到默认页（贴图优化器），不做"上次页面"记忆
            _current = 0;
            _optimizeMode = false;
            _scroll = Vector2.zero;
        }

        private void OnDisable()
        {
            // 关窗必须把预览用的贴图引用还原，否则材质会指向已销毁的 RenderTexture
            TextureTunerModule.StopPreviewGlobal();
            AssemblyReloadEvents.beforeAssemblyReload -= TextureTunerModule.StopPreviewGlobal;
            // 关窗/域重载时退出「隔离查看」，恢复 Scene 视图原来的可见性
            TextureOptimizerModule.ExitSceneIsolation();
            AssemblyReloadEvents.beforeAssemblyReload -= TextureOptimizerModule.ExitSceneIsolation;
        }

        /// <summary>功能注册表。顺序 = 导航栏顺序。</summary>
        private static void CreateModules(List<IYuwanovoModule> modules)
        {
            modules.Add(new TextureOptimizerModule());
            modules.Add(new ModelStatsModule());
            modules.Add(new PhysBoneStatsModule());
            modules.Add(new TextureTunerModule());
        }

        private void OnGUI()
        {
            DrawNavBar();
            DrawContent();
        }


        // ---------- 导航栏 ----------

        private void DrawNavBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar, GUILayout.Height(26f)))
            {
                // 导航栏名称本身就是一个下拉按钮：点开 = 功能列表
                Rect navRect = GUILayoutUtility.GetRect(
                    new GUIContent("模型工具"),
                    EditorStyles.toolbarDropDown,
                    GUILayout.Width(168f),
                    GUILayout.Height(22f));

                if (EditorGUI.DropdownButton(navRect, new GUIContent("模型工具"), FocusType.Passive, EditorStyles.toolbarDropDown))
                {
                    BuildNavMenu().DropDown(navRect);
                }

                GUILayout.Space(6f);

                // 当前页名称，让"我在哪"始终可见
                if (_optimizeMode)
                {
                    GUILayout.Label("当前使用工具：贴图优化", EditorStyles.boldLabel);
                }
                else if (_current >= 0 && _current < _modules.Count)
                {
                    GUILayout.Label("当前使用工具：" + _modules[_current].Name, EditorStyles.boldLabel);
                }

                GUILayout.FlexibleSpace();

                // 优化模式只属于「贴图优化器」，别的模块不显示这个开关
                bool textureModule = _current >= 0 && _current < _modules.Count && _modules[_current].Name == "贴图优化器";
                if (textureModule)
                {
                    Color prevBg = GUI.backgroundColor;
                    GUI.backgroundColor = _optimizeMode
                        ? new Color(0.20f, 0.48f, 0.72f)
                        : new Color(0.33f, 0.66f, 0.95f);

                    GUIContent switchLabel = new GUIContent(_optimizeMode ? "切换浏览模式" : "切换优化模式",
                        _optimizeMode ? "点一下回到浏览界面" : "点一下进入贴图优化界面");
                    bool want = GUILayout.Toggle(_optimizeMode, switchLabel, EditorStyles.toolbarButton,
                        GUILayout.Width(112f), GUILayout.Height(22f));

                    GUI.backgroundColor = prevBg;

                    if (want != _optimizeMode)
                    {
                        _optimizeMode = want;
                        _scroll = Vector2.zero;
                        Repaint();
                    }
                }
            }
        }

        private GenericMenu BuildNavMenu()
        {
            var menu = new GenericMenu();
            menu.AddDisabledItem(new GUIContent("模型工具列表"));
            menu.AddSeparator("");
            for (int i = 0; i < _modules.Count; i++)
            {
                int index = i;
                menu.AddItem(
                    new GUIContent(_modules[i].Name),
                    index == _current,
                    () => Select(index));
            }
            return menu;
        }

        private void Select(int index)
        {
            if (index < 0 || index >= _modules.Count) return;
            _current = index;
            _optimizeMode = false;   // 切模块必须退出优化模式，否则会被 DrawContent 拦在前面
            YuwanovoSettings.ModuleIndex = _current;
            _scroll = Vector2.zero;
            Repaint();
        }

        // ---------- 内容区 ----------

        private void DrawContent()
        {
            if (!_optimizeMode) TextureOptimizerModule.ExitSceneIsolation();

            if (_optimizeMode)
            {
                // 优化页自己管理「上半列表 / 下半控件区」，不套外层滚动
                TextureOptimizerModule.DrawOptimizePage(position.height);
                return;
            }

            if (_current < 0 || _current >= _modules.Count) return;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            _modules[_current].Draw();
            EditorGUILayout.EndScrollView();
        }
    }
}















