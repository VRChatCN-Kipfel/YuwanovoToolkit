// yuwanovo —— 贴图调色（色相/饱和度/明度/对比度/着色）
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 在 Unity 里直接调，实时预览，满意后烘焙成新贴图并替换引用，可一键还原。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yuwanovo
{
    internal sealed class TextureTunerModule : IYuwanovoModule
    {
        public string Name { get { return "贴图调色"; } }

        private sealed class RefSlot
        {
            public Material mat;
            public string prop;
            public Texture original;
            public string partName;   // 这个材质槽所属的部件（root 的直接子物体）
        }

        // 扫描到的贴图与引用关系
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly Dictionary<Texture2D, List<RefSlot>> _refs = new Dictionary<Texture2D, List<RefSlot>>();

        private static Texture2D _selected;
        private string _label = string.Empty;
        private bool _hasData;

        // 调色参数
        private float _hue;
        private float _saturation;
        private float _lightness;
        private float _contrast;
        private float _gamma = 1f;
        private AnimationCurve _curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        private Texture2D _lut;
        private static Texture2D _previewedTexture;   // 当前正在预览的贴图
        private bool _useCurve = true;
        private int _lightMode;   // 0=标准(PS) 1=等比 2=线性
        private int _hueMode;
        private int _satMode;
        private int _contrastMode;
        private bool _advancedMode;
        private bool _rememberParams = true;   // 记住每张贴图上次的调整
        private readonly Dictionary<Texture2D, ParamSnapshot> _history = new Dictionary<Texture2D, ParamSnapshot>();
        private readonly HashSet<string> _collapsedGroups = new HashSet<string>();
        private GameObject[] _lastRoots;
        private string _lastLabel;
        private float _vibrance;
        private float _grayscale;
        private float _opacity;   // 不透明度：-100 全透明 0 原样 +100 全不透明
        private bool _saveToOriginal = true;   // 保存到原贴图旁边
        private bool _backupOriginal;          // 烘焙前备份原图
        private bool _lvOpen;
        private bool _lvEnable;
        private int _lvChannel;   // 0=RGB 1=红 2=绿 3=蓝
        private readonly float[] _lvInB = new float[4];
        private readonly float[] _lvInW = new float[] { 255f, 255f, 255f, 255f };
        private readonly float[] _lvGamma = new float[] { 1f, 1f, 1f, 1f };
        private readonly float[] _lvOutB = new float[4];
        private readonly float[] _lvOutW = new float[] { 255f, 255f, 255f, 255f };
        private bool _cbOpen;
        private bool _cbEnable;
        private bool _cbPreserve = true;
        private readonly Vector3[] _cb = new Vector3[3];   // 0=阴影 1=中间调 2=高光，x=青红 y=洋红绿 z=黄蓝
        private bool _scOpen;
        private bool _scEnable;
        private bool _scAbsolute;   // 默认 false = 相对（PS 默认）
        private int _scRange;   // 0红 1黄 2绿 3青 4蓝 5洋红 6白 7中性 8黑
        private readonly float[,] _sc = new float[9, 4];   // [范围, 青/洋红/黄/黑]
        private int _mode;   // 0=整体调整 1=相对色转换
        private Color _baseColor = new Color(1f, 0.75f, 0.80f, 1f);
        private bool _useTolerance;
        private float _tolerance = 0.25f;
        private bool _colorize;
        private Color _targetColor = new Color(1f, 0.6f, 0.75f, 1f);

        private bool _livePreview = true;
        private Vector2 _scroll;
        private Vector2 _paramScroll;
        private float _leftWidth = 280f;

        private static Material _tunerMat;
        private static RenderTexture _rt;
        private static readonly List<RefSlot> _previewBackup = new List<RefSlot>();
        private readonly List<RefSlot> _previewTargets = new List<RefSlot>();   // 全场景里引用当前贴图的所有槽
        private static bool _previewing;

        private const string OutputFolder = "Assets/Yuwanovo_Tuned";
        private const string BackupFolder = "Assets/Yuwanovo_Backup";

        public void Draw()
        {
            // 其它模块先载入了模型 → 自动同步过来
            if (YuwanovoSession.Root != null &&
                (_lastRoots == null || _lastRoots.Length != 1 || _lastRoots[0] != YuwanovoSession.Root))
            {
                Scan(new[] { YuwanovoSession.Root }, YuwanovoSession.Label);
            }

            DrawDropZone();
            DrawToolbar();

            if (!_hasData)
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox("拖一个模型进来，或选中模型点「用当前选中的物体」。\n扫描出贴图后，选一张就能调色并实时预览。", MessageType.None);
                return;
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("当前模型：" + _label, EditorStyles.boldLabel);
            EditorGUILayout.Space(2f);

            using (new EditorGUILayout.HorizontalScope())
            {
                // 左：贴图列表
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(_leftWidth)))
                {


                    GUILayout.Label("贴图（" + _textures.Count + "）", EditorStyles.boldLabel);

                    _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.Height(300f));
                    DrawTextureListGrouped();

                    EditorGUILayout.EndScrollView();

                    // 列表与预览之间的横向分隔带
                    Rect hline = GUILayoutUtility.GetRect(_leftWidth, 4f, GUILayout.ExpandWidth(true));
                    if (Event.current.type == EventType.Repaint)
                        EditorGUI.DrawRect(new Rect(hline.x, hline.y + 1f, hline.width + 2f, 2f), new Color(0.35f, 0.35f, 0.35f));   // 右端刚好接到竖线

                    DrawSquarePreview();
                    GUILayout.FlexibleSpace();
                }

                Rect splitter = GUILayoutUtility.GetRect(6f, 6f, GUILayout.ExpandHeight(true));
                if (Event.current.type == EventType.Repaint)
                    EditorGUI.DrawRect(new Rect(splitter.x + 2f, splitter.y - 32f, 2f, splitter.height + 32f), new Color(0.35f, 0.35f, 0.35f));   // 2px 分隔线，向上延伸 32px



                // 右：调色面板
                using (new EditorGUILayout.VerticalScope())
                {
                    using (var sv = new EditorGUILayout.ScrollViewScope(_paramScroll))
                    {
                        _paramScroll = sv.scrollPosition;
                        DrawTuner();
                    }

                }
            }
        }

        /// <summary>把贴图按「所属部件」分组显示，避免一堆相似名字分不清。</summary>
        private void DrawTextureListGrouped()
        {
            // 部件 -> 该部件用到的贴图
            List<string> partOrder = new List<string>();
            Dictionary<string, List<Texture2D>> byPart = new Dictionary<string, List<Texture2D>>();

            for (int i = 0; i < _textures.Count; i++)
            {
                Texture2D tex = _textures[i];
                if (tex == null) continue;

                HashSet<string> seenParts = new HashSet<string>();
                if (_refs.TryGetValue(tex, out List<RefSlot> slots))
                {
                    for (int s = 0; s < slots.Count; s++)
                    {
                        string pn = string.IsNullOrEmpty(slots[s].partName) ? "（未分组）" : slots[s].partName;
                        if (!seenParts.Add(pn)) continue;

                        if (!byPart.TryGetValue(pn, out List<Texture2D> list))
                        {
                            list = new List<Texture2D>();
                            byPart[pn] = list;
                            partOrder.Add(pn);
                        }
                        if (!list.Contains(tex)) list.Add(tex);
                    }
                }

                if (seenParts.Count == 0)
                {
                    if (!byPart.TryGetValue("（未分组）", out List<Texture2D> list))
                    {
                        list = new List<Texture2D>();
                        byPart["（未分组）"] = list;
                        partOrder.Add("（未分组）");
                    }
                    if (!list.Contains(tex)) list.Add(tex);
                }
            }

            partOrder.Sort(StringComparer.OrdinalIgnoreCase);

            // 只有一组时不折叠，多组时每组可折叠
            bool multiGroup = partOrder.Count > 1;

            GUIStyle nameStyle = new GUIStyle(EditorStyles.label);
            nameStyle.clipping = TextClipping.Clip;   // 超长直接裁掉，不出行
            nameStyle.alignment = TextAnchor.MiddleLeft;
            nameStyle.fontSize = 11;

            for (int g = 0; g < partOrder.Count; g++)
            {
                string part = partOrder[g];
                List<Texture2D> list = byPart[part];

                bool open = !multiGroup || !_collapsedGroups.Contains(part);

                if (multiGroup)
                {
                    GUIStyle head = new GUIStyle(EditorStyles.miniButton);
                    head.alignment = TextAnchor.MiddleLeft;
                    head.fontSize = 11;
                    head.fontStyle = FontStyle.Bold;

                    if (GUILayout.Button((open ? "▼ " : "▶ ") + part + "（" + list.Count + "）", head))
                    {
                        if (open) _collapsedGroups.Add(part);
                        else _collapsedGroups.Remove(part);
                    }
                }
                else
                {
                    GUIStyle flat = new GUIStyle(EditorStyles.boldLabel);
                    flat.fontSize = 11;
                    GUILayout.Label(part + "（" + list.Count + "）", flat);
                }

                if (!open) continue;

                for (int i = 0; i < list.Count; i++)
                {
                    Texture2D t = list[i];
                    if (t == null) continue;

                    bool sel = t == _selected;

                    Color oldBg = GUI.backgroundColor;
                    if (sel) GUI.backgroundColor = new Color(0.35f, 0.55f, 0.9f);

                    using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                    {
                        GUI.backgroundColor = oldBg;

                        Texture icon = AssetPreview.GetMiniThumbnail(t);
                        if (icon != null) GUILayout.Label(icon, GUILayout.Width(22f), GUILayout.Height(22f));
                        else GUILayout.Space(22f);

                        if (GUILayout.Button((sel ? "● " : "") + ShortName(t.name), nameStyle, GUILayout.Width(215f), GUILayout.Height(22f)))
                        {
                            if (!sel) SelectTexture(t);
                        }

                    }

                    GUI.backgroundColor = oldBg;
                }

                GUILayout.Space(4f);
            }
        }

        /// <summary>只把「颜色类」贴图槽纳入调色（法线/遮罩/金属度等不是颜色，替换会出错）。</summary>
        private static bool IsColorSlot(string prop)
        {
            if (string.IsNullOrEmpty(prop)) return false;
            string p = prop.ToLowerInvariant();

            if (p.Contains("normal") || p.Contains("bump")) return false;
            if (p.Contains("mask") || p.Contains("metallic") || p.Contains("occlusion")) return false;
            if (p.Contains("matcap") || p.Contains("rim") || p.Contains("shade")) return false;
            if (p.Contains("parallax") || p.Contains("height")) return false;

            return true;
        }
        private static string PartOf(Transform t, Transform root)
        {
            Transform cur = t;
            Transform last = t;
            int guard = 0;
            while (cur != null && cur != root && guard++ < 64)
            {
                last = cur;
                cur = cur.parent;
            }
            return last != null ? last.name : t.name;
        }
        /// <summary>色阶（同 PS：通道 + 输入黑/灰/白 + 输出黑/白）。</summary>
        private void DrawLevels()
        {
            _lvOpen = EditorGUILayout.Foldout(_lvOpen, "色阶", true);
            if (!_lvOpen) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _lvEnable = EditorGUILayout.ToggleLeft("启用色阶", _lvEnable);
                using (new EditorGUI.DisabledScope(!_lvEnable))
                {
                    _lvChannel = GUILayout.Toolbar(_lvChannel, new string[] { "RGB", "红", "绿", "蓝" }, EditorStyles.miniButton);

                    int c = _lvChannel;
                    _lvInB[c] = EditorGUILayout.Slider("输入黑场", _lvInB[c], 0f, 253f);
                    _lvGamma[c] = EditorGUILayout.Slider("灰度系数", _lvGamma[c], 0.1f, 9.99f);
                    _lvInW[c] = EditorGUILayout.Slider("输入白场", _lvInW[c], 2f, 255f);
                    _lvOutB[c] = EditorGUILayout.Slider("输出黑场", _lvOutB[c], 0f, 255f);
                    _lvOutW[c] = EditorGUILayout.Slider("输出白场", _lvOutW[c], 0f, 255f);

                    if (GUILayout.Button("重置本通道", EditorStyles.miniButton))
                    {
                        _lvInB[c] = 0f;
                        _lvGamma[c] = 1f;
                        _lvInW[c] = 255f;
                        _lvOutB[c] = 0f;
                        _lvOutW[c] = 255f;
                    }
                }
            }
        }
        /// <summary>色彩平衡（同 PS：阴影/中间调/高光 × 三对互补色 + 保持明度）。</summary>
        private void DrawColorBalance()
        {
            _cbOpen = EditorGUILayout.Foldout(_cbOpen, "色彩平衡", true);
            if (!_cbOpen) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _cbEnable = EditorGUILayout.ToggleLeft("启用色彩平衡", _cbEnable);
                using (new EditorGUI.DisabledScope(!_cbEnable))
                {
                    _cbPreserve = EditorGUILayout.ToggleLeft("保持明度", _cbPreserve);

                    string[] toneNames = { "阴影", "中间调", "高光" };
                    for (int t = 0; t < 3; t++)
                    {
                        GUILayout.Label(toneNames[t], EditorStyles.miniBoldLabel);
                        Vector3 v = _cb[t];

                        v.x = EditorGUILayout.Slider("青色 ← → 红色", v.x, -100f, 100f);
                        v.y = EditorGUILayout.Slider("洋红 ← → 绿色", v.y, -100f, 100f);
                        v.z = EditorGUILayout.Slider("黄色 ← → 蓝色", v.z, -100f, 100f);

                        _cb[t] = v;
                    }

                    if (GUILayout.Button("重置色彩平衡", EditorStyles.miniButton))
                    {
                        _cb[0] = Vector3.zero;
                        _cb[1] = Vector3.zero;
                        _cb[2] = Vector3.zero;
                    }
                }
            }
        }
        /// <summary>可选颜色（同 PS：9 个范围 × 青/洋红/黄/黑 + 相对/绝对）。</summary>
        private void DrawSelectiveColor()
        {
            _scOpen = EditorGUILayout.Foldout(_scOpen, "可选颜色", true);
            if (!_scOpen) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _scEnable = EditorGUILayout.ToggleLeft("启用可选颜色", _scEnable);
                using (new EditorGUI.DisabledScope(!_scEnable))
                {
                    _scAbsolute = EditorGUILayout.ToggleLeft("绝对模式（PS 默认用相对）", _scAbsolute);

                    string[] ranges = { "红色", "黄色", "绿色", "青色", "蓝色", "洋红", "白色", "中性", "黑色" };
                    _scRange = GUILayout.SelectionGrid(_scRange, ranges, 5, EditorStyles.miniButton);

                    int r = _scRange;
                    _sc[r, 0] = EditorGUILayout.Slider("青色", _sc[r, 0], -100f, 100f);
                    _sc[r, 1] = EditorGUILayout.Slider("洋红", _sc[r, 1], -100f, 100f);
                    _sc[r, 2] = EditorGUILayout.Slider("黄色", _sc[r, 2], -100f, 100f);
                    _sc[r, 3] = EditorGUILayout.Slider("黑色", _sc[r, 3], -100f, 100f);

                    if (GUILayout.Button("重置本范围", EditorStyles.miniButton))
                    {
                        for (int k = 0; k < 4; k++) _sc[r, k] = 0f;
                    }
                }
            }
        }
        /// <summary>窗口角落的浮动预览（不参与布局，滚动时始终可见）。</summary>
        internal static void DrawFloatingPreview(float winW, float winH)
        {
            Texture show = _rt != null ? (Texture)_rt : _selected;
            if (show == null) return;

            const float size = 150f;
            const float margin = 12f;
            Rect r = new Rect(winW - size - margin, winH - size - margin, size, size);

            // 底板
            EditorGUI.DrawRect(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), new Color(0.12f, 0.12f, 0.12f, 0.92f));
            GUI.DrawTexture(r, show, ScaleMode.ScaleToFit, true);

            Handles.BeginGUI();
            Handles.color = new Color(0.45f, 0.45f, 0.45f);
            Handles.DrawAAPolyLine(2f, new Vector3(r.x, r.y), new Vector3(r.xMax, r.y), new Vector3(r.xMax, r.yMax), new Vector3(r.x, r.yMax), new Vector3(r.x, r.y));
            Handles.EndGUI();
        }
        /// <summary>左侧面板底部的方形预览（实时显示调色结果）。</summary>
        private void DrawSquarePreview()
        {
            GUILayout.Space(4f);
            float pv = Mathf.Clamp(_leftWidth - 40f, 140f, 460f);
            float pvOffset = (_leftWidth - pv) * 0.5f;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(pvOffset);
                GUILayout.Label("预览", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
            }

            Rect r = GUILayoutUtility.GetRect(_leftWidth, pv, GUILayout.ExpandWidth(true));
            r.x += pvOffset;   // 与「预览」文字左对齐
            r.width = pv;
            r.height = pv;

            // 背景棋盘（表示透明）
            EditorGUI.DrawRect(r, new Color(0.22f, 0.22f, 0.22f));

            Texture show = _rt != null ? (Texture)_rt : _selected;
            if (show != null)
            {
                GUI.DrawTexture(r, show, ScaleMode.ScaleToFit, true);
            }
            else
            {
                GUI.Label(r, "选中一张贴图后显示", EditorStyles.centeredGreyMiniLabel);
            }

            // 边框
            Handles.BeginGUI();
            Handles.color = new Color(0.55f, 0.55f, 0.55f);
            Handles.DrawAAPolyLine(2f, new Vector3(r.x, r.y), new Vector3(r.xMax, r.y), new Vector3(r.xMax, r.yMax), new Vector3(r.x, r.yMax), new Vector3(r.x, r.y));
            Handles.EndGUI();
        }
        private void DrawTuner()
        {
            if (_selected == null)
            {
                GUILayout.Space(40f);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    GUIStyle hint = new GUIStyle(EditorStyles.label);
                    hint.fontSize = 14;
                    hint.alignment = TextAnchor.MiddleCenter;
                    hint.normal.textColor = new Color(0.65f, 0.65f, 0.65f);
                    GUILayout.Label("← 在左侧选一张贴图开始调色", hint);
                    GUILayout.FlexibleSpace();
                }
                return;
            }

            // 名字太长时截短显示，鼠标悬停看全名
            string showName = ShortName(_selected.name);
            GUIContent title = new GUIContent(showName + "    " + _selected.width + "×" + _selected.height, _selected.name);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

            int refCount = _previewTargets.Count;
            EditorGUILayout.LabelField("被 " + refCount + " 个材质槽引用", EditorStyles.miniLabel);

            EditorGUILayout.Space(4f);

            _mode = GUILayout.Toolbar(_mode, new string[] { "整体调整", "相对色转换" }, EditorStyles.miniButton);

            if (_mode == 0)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _advancedMode = EditorGUILayout.Toggle(_advancedMode, GUILayout.Width(18f));
                    if (GUILayout.Button("高级编辑模式", EditorStyles.label, GUILayout.ExpandWidth(false))) _advancedMode = !_advancedMode;
                    GUILayout.Label("（每个参数单独选算法）", EditorStyles.label);
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                _rememberParams = EditorGUILayout.Toggle(_rememberParams, GUILayout.Width(18f));
                if (GUILayout.Button("记住每张贴图的调整", EditorStyles.label, GUILayout.ExpandWidth(false))) _rememberParams = !_rememberParams;
                GUILayout.Label("（重新打开时自动恢复）", EditorStyles.label);
            }

            EditorGUI.BeginChangeCheck();

            if (_mode == 0)
            {
                _hue = EditorGUILayout.Slider("色相", _hue, -180f, 180f);
                if (_advancedMode)
                    _hueMode = GUILayout.Toolbar(_hueMode, new string[] { "标准", "矩阵", "柔和" }, EditorStyles.miniButton);

                _saturation = EditorGUILayout.Slider("饱和度", _saturation, -100f, 100f);
                if (_advancedMode)
                    _satMode = GUILayout.Toolbar(_satMode, new string[] { "标准", "自然", "加权" }, EditorStyles.miniButton);


                _lightness = EditorGUILayout.Slider("明度", _lightness, -100f, 100f);
                if (_advancedMode)
                    _lightMode = GUILayout.Toolbar(_lightMode, new string[] { "标准(PS)", "等比", "线性" }, EditorStyles.miniButton);

                _contrast = EditorGUILayout.Slider("对比度", _contrast, -100f, 100f);
                if (_advancedMode)
                    _contrastMode = GUILayout.Toolbar(_contrastMode, new string[] { "标准", "柔和", "曲线" }, EditorStyles.miniButton);
                else
                    _lightMode = GUILayout.Toolbar(_lightMode, new string[] { "标准(PS)", "等比", "线性" }, EditorStyles.miniButton);

                _vibrance = EditorGUILayout.Slider("自然饱和度", _vibrance, -100f, 100f);
                _grayscale = EditorGUILayout.Slider("灰度", _grayscale, -100f, 100f);
                _opacity = EditorGUILayout.Slider("不透明度", _opacity, -100f, 100f);

                DrawLevels();

                DrawColorBalance();

                DrawSelectiveColor();


                using (new EditorGUILayout.HorizontalScope())
                {
                    _useCurve = EditorGUILayout.ToggleLeft("亮度曲线", _useCurve, GUILayout.Width(90f));

                    bool wasColorize = _colorize;
                    _colorize = EditorGUILayout.ToggleLeft("着色", _colorize, GUILayout.Width(70f));
                    if (_colorize && !wasColorize && _saturation <= 0.5f)
                    {
                        _saturation = 25f;   // 跟 PS 一样：勾选着色后默认给一点饱和度
                    }
                }
                using (new EditorGUI.DisabledScope(!_useCurve))
                {
                    _curve = EditorGUILayout.CurveField(_curve, Color.white, new Rect(0f, 0f, 1f, 1f), GUILayout.Height(72f));
                }
                EditorGUILayout.LabelField("左端=暗部，右端=亮部；把中间拉高=提亮中间调（相当于 Gamma）", EditorStyles.miniLabel);

                if (_colorize)
                {
                    EditorGUILayout.LabelField("着色：图先去色，用「色相」「饱和度」决定颜色，明暗保留原图（同 PS）", EditorStyles.miniLabel);
                }
            }
            else
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("基准色", GUILayout.Width(50f));
                    _baseColor = EditorGUILayout.ColorField(_baseColor);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("目标色", GUILayout.Width(50f));
                    _targetColor = EditorGUILayout.ColorField(_targetColor);
                }

                GUILayout.Space(4f);
                _useTolerance = EditorGUILayout.ToggleLeft("只影响近似色", _useTolerance);
                using (new EditorGUI.DisabledScope(!_useTolerance))
                {
                    _tolerance = EditorGUILayout.Slider("容差", _tolerance, 0.02f, 1f);
                }

                EditorGUILayout.LabelField("按「基准色 → 目标色」的色相偏移转换，原图明暗保留", EditorStyles.miniLabel);
            }

            bool changed = EditorGUI.EndChangeCheck();
            if (changed && _rememberParams && _selected != null) _history[_selected] = CaptureParams();
            if (changed) ApplyParamsToMaterial();

            EditorGUILayout.Space(6f);

            using (new EditorGUILayout.HorizontalScope())
            {
                _livePreview = GUILayout.Toggle(_livePreview, "实时预览", EditorStyles.miniButton, GUILayout.Width(80f));
                if (GUILayout.Button("重置参数", EditorStyles.miniButton, GUILayout.Width(80f)))
                {
                    ResetParams();
                    ApplyParamsToMaterial();
                }
            }

            EditorGUILayout.Space(6f);

            // 输出设置
            _saveToOriginal = EditorGUILayout.ToggleLeft("保存到原贴图旁边", _saveToOriginal);
            _backupOriginal = EditorGUILayout.ToggleLeft("烘焙前备份原图到 Yuwanovo_Backup", _backupOriginal);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("应用到这张贴图", GUILayout.Height(28f)))
                {
                    BakeSelected();
                }
                if (GUILayout.Button("停止预览", GUILayout.Height(28f)))
                {
                    StopPreview();
                }
            }

            if (_previewing)
            {
                EditorGUILayout.HelpBox("预览中：材质上临时显示的是调色后的效果，原贴图文件没有被修改。", MessageType.Info);
            }
        }

        private void DrawDropZone()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, 56f, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            string title = _hasData ? "已载入：" + _label + "（再拖一个会替换）" : "把模型拖到这里";
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 20f), title, EditorStyles.boldLabel);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 29f, rect.width - 20f, 18f),
                "扫描模型里用到的贴图，选一张即可调色", EditorStyles.miniLabel);

            Event e = Event.current;
            if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) && rect.Contains(e.mousePosition))
            {
                GameObject go = null;
                UnityEngine.Object[] objs = DragAndDrop.objectReferences;
                for (int i = 0; i < objs.Length; i++) if (objs[i] is GameObject) { go = (GameObject)objs[i]; break; }

                if (go == null) { DragAndDrop.visualMode = DragAndDropVisualMode.Rejected; }
                else
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    if (e.type == EventType.DragPerform) { DragAndDrop.AcceptDrag(); Scan(new[] { go }, go.name); e.Use(); }
                }
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(Selection.activeGameObject == null))
                {
                    if (GUILayout.Button("用当前选中的物体", EditorStyles.miniButton, GUILayout.Width(130f)))
                    {
                        Scan(new[] { Selection.activeGameObject }, Selection.activeGameObject.name);
                    }
                }

                if (GUILayout.Button("扫描整个场景", EditorStyles.miniButton, GUILayout.Width(100f)))
                {
                    List<GameObject> roots = new List<GameObject>();
                    foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) roots.Add(go);
                    Scan(roots.ToArray(), "整个场景");
                }

                using (new EditorGUI.DisabledScope(_lastRoots == null || _lastRoots.Length == 0))
                {
                    if (GUILayout.Button("刷新", EditorStyles.miniButton, GUILayout.Width(60f)))
                    {
                        Scan(_lastRoots, _lastLabel);   // 重新扫描（烘焙后再调一次用）
                    }
                }

                if (GUILayout.Button("清空", EditorStyles.miniButton, GUILayout.Width(60f)))
                {
                    StopPreview();
                    _textures.Clear();
                    _refs.Clear();
                    _selected = null;
                    _hasData = false;
                    _label = string.Empty;
                    YuwanovoSession.Clear();
                }

            }
        }

        // ---------------- 扫描 ----------------

        private void Scan(GameObject[] roots, string label)
        {
            StopPreview();
            _textures.Clear();
            _refs.Clear();
            _selected = null;

            Dictionary<Material, string> mats = new Dictionary<Material, string>();

            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    Material[] ms = rends[r].sharedMaterials;
                    if (ms == null) continue;

                    string partName = PartOf(rends[r].transform, root.transform);
                    for (int m = 0; m < ms.Length; m++)
                    {
                        if (ms[m] != null && !mats.ContainsKey(ms[m])) mats[ms[m]] = partName;
                    }
                }
            }

            foreach (KeyValuePair<Material, string> kv in mats)
            {
                Material mat = kv.Key;
                if (mat == null) continue;   // 材质可能已被销毁（域重载/删资源）
                string partName = kv.Value;

                string[] props = mat.GetTexturePropertyNames();
                for (int p = 0; p < props.Length; p++)
                {
                    if (!IsColorSlot(props[p])) continue;
                    Texture tex = mat.GetTexture(props[p]);
                    Texture2D t2 = tex as Texture2D;
                    if (t2 == null) continue;

                    if (!_refs.TryGetValue(t2, out List<RefSlot> list))
                    {
                        list = new List<RefSlot>();
                        _refs[t2] = list;
                        _textures.Add(t2);
                    }

                    bool dup = false;
                    for (int k = 0; k < list.Count; k++)
                    {
                        if (list[k].mat == mat && list[k].prop == props[p]) { dup = true; break; }
                    }
                    if (!dup) list.Add(new RefSlot { mat = mat, prop = props[p], original = tex, partName = partName });
                }
            }

            _textures.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            _label = label;
            _lastRoots = roots;
            _lastLabel = label;
            _hasData = true;
            YuwanovoSession.Set(roots.Length == 1 ? roots[0] : null, label);
        }

        /// <summary>贴图名太长时截短（保留前后，中间省略）。</summary>
        private static string ShortName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            const int keep = 22;
            if (n.Length <= keep) return n;
            return n.Substring(0, keep - 6) + "…" + n.Substring(n.Length - 4);
        }
        private void SelectTexture(Texture2D tex)
        {
            StopPreview();
            if (_rememberParams && _history.TryGetValue(tex, out ParamSnapshot snap))
            {
                RestoreParams(snap);   // 恢复这张贴图上次的调整
            }
            else
            {
                ResetParams();
                if (_rememberParams) _history[tex] = CaptureParams();
            }
            _selected = tex;
            RebuildTargets(tex);
            RefreshPreview();
        }

        /// <summary>全场景反查：所有引用这张贴图的材质槽（不限当前扫描对象）。</summary>
        private void RebuildTargets(Texture2D tex)
        {
            _previewTargets.Clear();
            if (tex == null) return;

            Renderer[] all = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
            for (int r = 0; r < all.Length; r++)
            {
                Material[] mats = all[r].sharedMaterials;
                if (mats == null) continue;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null) continue;
                    string[] props = mat.GetTexturePropertyNames();
                    for (int p = 0; p < props.Length; p++)
                    {
                        if (!IsColorSlot(props[p])) continue;
                        if (mat.GetTexture(props[p]) != tex) continue;

                        bool dup = false;
                        for (int k = 0; k < _previewTargets.Count; k++)
                        {
                            if (_previewTargets[k].mat == mat && _previewTargets[k].prop == props[p]) { dup = true; break; }
                        }
                        if (!dup) _previewTargets.Add(new RefSlot { mat = mat, prop = props[p], original = tex, partName = all[r].gameObject.name });
                    }
                }
            }
        }

        private void ResetParams()
        {
            _hue = 0f;
            _saturation = 0f;
            _lightness = 0f;
            _lightMode = 0;
            _hueMode = 0;
            _satMode = 0;
            _contrastMode = 0;
            _vibrance = 0f;
            _grayscale = 0f;
            _opacity = 0f;
            for (int li = 0; li < 4; li++) { _lvInB[li] = 0f; _lvGamma[li] = 1f; _lvInW[li] = 255f; _lvOutB[li] = 0f; _lvOutW[li] = 255f; }
            _cb[0] = Vector3.zero; _cb[1] = Vector3.zero; _cb[2] = Vector3.zero; _cbEnable = false; _cbPreserve = true;
            for (int si = 0; si < 9; si++) for (int sk = 0; sk < 4; sk++) _sc[si, sk] = 0f;
            _scEnable = false;
            _lvEnable = false;
            _contrast = 0f;
            _gamma = 1f;
            _curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            _useCurve = true;
            _mode = 0;
            _useTolerance = false;
            _tolerance = 0.25f;
            _colorize = false;
            _targetColor = new Color(1f, 0.6f, 0.75f, 1f);
        }

        // ---------------- 预览 ----------------

        private static Shader GetTunerShader()
        {
            Shader s = Shader.Find("Hidden/Yuwanovo/TextureTuner");
            if (s == null)
            {
                string[] guids = AssetDatabase.FindAssets("YuwanovoTuner t:Shader");
                if (guids.Length > 0)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    s = AssetDatabase.LoadAssetAtPath<Shader>(path);
                }
            }
            return s;
        }

        // ---------------- 崩溃恢复：把预览状态记到 EditorPrefs ----------------

        private static string StateKey
        {
            get { return "yuwanovo.tuner.preview." + Application.dataPath.GetHashCode(); }
        }

        private static void SavePreviewState()
        {
            try
            {
                List<string> lines = new List<string>();
                for (int i = 0; i < _previewBackup.Count; i++)
                {
                    RefSlot b = _previewBackup[i];
                    if (b.mat == null) continue;

                    string matPath = AssetDatabase.GetAssetPath(b.mat);
                    string texPath = b.original != null ? AssetDatabase.GetAssetPath(b.original) : "";
                    if (string.IsNullOrEmpty(matPath)) continue;

                    lines.Add(matPath + "|" + b.prop + "|" + texPath);
                }
                EditorPrefs.SetString(StateKey, string.Join("\n", lines.ToArray()));
            }
            catch { }
        }

        private static void ClearPreviewState()
        {
            try { EditorPrefs.DeleteKey(StateKey); } catch { }
        }

        /// <summary>域重载后调用：如果上次预览没来得及还原，把材质贴图恢复回去。</summary>
        internal static void RecoverPreviewState()
        {
            try
            {
                string raw = EditorPrefs.GetString(StateKey, "");
                if (string.IsNullOrEmpty(raw)) return;

                string[] lines = raw.Split('\n');
                int fixedCount = 0;

                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line)) continue;

                    string[] parts = line.Split('|');
                    if (parts.Length < 3) continue;

                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(parts[0]);
                    if (mat == null) continue;

                    Texture tex = null;
                    if (!string.IsNullOrEmpty(parts[2])) tex = AssetDatabase.LoadAssetAtPath<Texture>(parts[2]);

                    // 只有当槽里现在不是那张贴图时才修复（避免误改）
                    if (mat.GetTexture(parts[1]) != tex)
                    {
                        mat.SetTexture(parts[1], tex);
                        EditorUtility.SetDirty(mat);
                        fixedCount++;
                    }
                }

                if (fixedCount > 0)
                {
                    AssetDatabase.SaveAssets();
                    Debug.LogWarning("yuwanovo: 检测到上次预览未正常结束，已自动还原 " + fixedCount + " 个材质槽的贴图引用。");
                }

                ClearPreviewState();
            }
            catch { }
        }
        /// <summary>把曲线烘焙成 256×1 的查找表贴图。</summary>
        private void EnsureLut()
        {
            const int size = 1024;

            if (_lut == null)
            {
                _lut = new Texture2D(size, 1, TextureFormat.RGBAHalf, false, true);
                _lut.hideFlags = HideFlags.DontSave;
                _lut.wrapMode = TextureWrapMode.Clamp;
                _lut.filterMode = FilterMode.Bilinear;
            }

            for (int i = 0; i < size; i++)
            {
                float t = i / (float)(size - 1);
                float v = Mathf.Clamp01(_curve.Evaluate(t));
                _lut.SetPixel(i, 0, new Color(v, v, v, 1f));
            }
            _lut.Apply(false, false);
        }
        /// <summary>一张贴图的参数快照（用于「记住上次调整」）。</summary>
        private sealed class ParamSnapshot
        {
            public float hue, saturation, lightness, contrast, vibrance, grayscale, gamma, tolerance, opacity;
            public int hueMode, satMode, lightMode, contrastMode;
            public bool useCurve, colorize, useTolerance, livePreview;
            public Color targetColor, baseColor;
            public Keyframe[] curveKeys;
            // 三个折叠调整的参数
            public float[] lvInB, lvInW, lvGamma, lvOutB, lvOutW;
            public bool lvEnable;
            public Vector3[] cb;
            public bool cbEnable, cbPreserve;
            public float[] sc;   // 9×4 展平
            public bool scEnable, scAbsolute;
        }

        // 可选颜色 9×4 展平/还原（快照用）
        private float[] FlattenSc()
        {
            float[] a = new float[36];
            for (int i = 0; i < 9; i++)
                for (int k = 0; k < 4; k++)
                    a[i * 4 + k] = _sc[i, k];
            return a;
        }

        private void UnflattenSc(float[] a)
        {
            if (a == null || a.Length < 36) return;
            for (int i = 0; i < 9; i++)
                for (int k = 0; k < 4; k++)
                    _sc[i, k] = a[i * 4 + k];
        }
        private ParamSnapshot CaptureParams()
        {
            return new ParamSnapshot
            {
                hue = _hue, saturation = _saturation, lightness = _lightness, contrast = _contrast,
                vibrance = _vibrance, grayscale = _grayscale, gamma = _gamma, tolerance = _tolerance, opacity = _opacity,
                hueMode = _hueMode, satMode = _satMode, lightMode = _lightMode, contrastMode = _contrastMode,
                useCurve = _useCurve, colorize = _colorize, useTolerance = _useTolerance, livePreview = _livePreview,
                targetColor = _targetColor, baseColor = _baseColor,
                curveKeys = _curve != null ? _curve.keys : null,
                lvInB = (float[])_lvInB.Clone(), lvInW = (float[])_lvInW.Clone(),
                lvGamma = (float[])_lvGamma.Clone(), lvOutB = (float[])_lvOutB.Clone(), lvOutW = (float[])_lvOutW.Clone(),
                lvEnable = _lvEnable,
                cb = (Vector3[])_cb.Clone(), cbEnable = _cbEnable, cbPreserve = _cbPreserve,
                sc = FlattenSc(), scEnable = _scEnable, scAbsolute = _scAbsolute
            };
        }

        private void RestoreParams(ParamSnapshot s)
        {
            if (s == null) return;
            _hue = s.hue; _saturation = s.saturation; _lightness = s.lightness; _contrast = s.contrast;
            _vibrance = s.vibrance; _grayscale = s.grayscale; _gamma = s.gamma; _tolerance = s.tolerance; _opacity = s.opacity;
            _hueMode = s.hueMode; _satMode = s.satMode; _lightMode = s.lightMode; _contrastMode = s.contrastMode;
            _useCurve = s.useCurve; _colorize = s.colorize; _useTolerance = s.useTolerance; _livePreview = s.livePreview;
            _targetColor = s.targetColor; _baseColor = s.baseColor;
            if (s.curveKeys != null) _curve = new AnimationCurve(s.curveKeys);

            if (s.lvInB != null) Array.Copy(s.lvInB, _lvInB, 4);
            if (s.lvInW != null) Array.Copy(s.lvInW, _lvInW, 4);
            if (s.lvGamma != null) Array.Copy(s.lvGamma, _lvGamma, 4);
            if (s.lvOutB != null) Array.Copy(s.lvOutB, _lvOutB, 4);
            if (s.lvOutW != null) Array.Copy(s.lvOutW, _lvOutW, 4);
            _lvEnable = s.lvEnable;
            if (s.cb != null) Array.Copy(s.cb, _cb, 3);
            _cbEnable = s.cbEnable; _cbPreserve = s.cbPreserve;
            UnflattenSc(s.sc);
            _scEnable = s.scEnable; _scAbsolute = s.scAbsolute;
        }
        /// <summary>把当前参数同步到材质（不触发刷新）。</summary>
        private void SyncToMaterial()
        {
            if (_tunerMat == null)
            {
                Shader sh = GetTunerShader();
                if (sh == null)
                {
                    Debug.LogWarning("yuwanovo: 找不到 YuwanovoTuner.shader");
                    return;
                }
                _tunerMat = new Material(sh) { hideFlags = HideFlags.DontSave };
            }

            _tunerMat.SetFloat("_Mode", _mode);
            _tunerMat.SetFloat("_Hue", _hue);
            _tunerMat.SetFloat("_Saturation", _saturation);
            _tunerMat.SetFloat("_Lightness", _lightness);
            _tunerMat.SetFloat("_LightMode", _lightMode);
            _tunerMat.SetFloat("_HueMode", _hueMode);
            _tunerMat.SetFloat("_SatMode", _satMode);
            _tunerMat.SetFloat("_ContrastMode", _contrastMode);
            _tunerMat.SetFloat("_Vibrance", _vibrance);
            _tunerMat.SetFloat("_Grayscale", _grayscale);
            _tunerMat.SetFloat("_Opacity", _opacity);
            _tunerMat.SetFloat("_LvEnable", _lvEnable ? 1f : 0f);
            _tunerMat.SetVector("_LvInB", new Vector4(_lvInB[1] / 255f, _lvInB[2] / 255f, _lvInB[3] / 255f, _lvInB[0] / 255f));
            _tunerMat.SetVector("_LvInW", new Vector4(_lvInW[1] / 255f, _lvInW[2] / 255f, _lvInW[3] / 255f, _lvInW[0] / 255f));
            _tunerMat.SetVector("_LvGamma", new Vector4(_lvGamma[1], _lvGamma[2], _lvGamma[3], _lvGamma[0]));
            _tunerMat.SetVector("_LvOutB", new Vector4(_lvOutB[1] / 255f, _lvOutB[2] / 255f, _lvOutB[3] / 255f, _lvOutB[0] / 255f));
            _tunerMat.SetVector("_LvOutW", new Vector4(_lvOutW[1] / 255f, _lvOutW[2] / 255f, _lvOutW[3] / 255f, _lvOutW[0] / 255f));
            _tunerMat.SetFloat("_CbEnable", _cbEnable ? 1f : 0f);
            _tunerMat.SetFloat("_CbPreserve", _cbPreserve ? 1f : 0f);
            _tunerMat.SetVector("_CbShadow", new Vector4(_cb[0].x / 100f, _cb[0].y / 100f, _cb[0].z / 100f, 0f));
            _tunerMat.SetVector("_CbMid", new Vector4(_cb[1].x / 100f, _cb[1].y / 100f, _cb[1].z / 100f, 0f));
            _tunerMat.SetVector("_CbHigh", new Vector4(_cb[2].x / 100f, _cb[2].y / 100f, _cb[2].z / 100f, 0f));

            _tunerMat.SetFloat("_ScEnable", _scEnable ? 1f : 0f);
            _tunerMat.SetFloat("_ScAbsolute", _scAbsolute ? 1f : 0f);
            for (int si = 0; si < 9; si++)
                _tunerMat.SetVector("_Sc" + si, new Vector4(_sc[si, 0], _sc[si, 1], _sc[si, 2], _sc[si, 3]));
            _tunerMat.SetFloat("_Contrast", _contrast);
            _tunerMat.SetFloat("_Colorize", _colorize ? 1f : 0f);
            _tunerMat.SetColor("_TargetColor", _targetColor);
            _tunerMat.SetFloat("_Gamma", _gamma);
            EnsureLut();
            _tunerMat.SetTexture("_Lut", _lut);
            _tunerMat.SetFloat("_UseLut", _useCurve ? 1f : 0f);
            _tunerMat.SetColor("_BaseColor", _baseColor);
            _tunerMat.SetFloat("_UseTolerance", _useTolerance ? 1f : 0f);
            _tunerMat.SetFloat("_Tolerance", _tolerance);

        }

        private void ApplyParamsToMaterial()
        {
            SyncToMaterial();
            if (_livePreview) RefreshPreview();
        }


        private void RefreshPreview()
        {
            SyncToMaterial();   // 保证 RT 用的是当前参数（换图/重置后必须重同步）
            if (_selected == null) return;

            if (_tunerMat == null) return;   // 着色器缺失时兜底，不调用 ApplyParamsToMaterial（会递归）

            int w = _selected.width;
            int h = _selected.height;

            if (_rt != null && (_rt.width != w || _rt.height != h))
            {
                _rt.Release();
                _rt = null;
            }

            if (_rt == null)
            {
                _rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                _rt.hideFlags = HideFlags.DontSave;
                _rt.Create();
            }

            // 参数变化：只重绘 RT，材质本来就指向这个 RT，不需要重新替换
            Graphics.Blit(_selected, _rt, _tunerMat);

            bool sameTargets = _previewing
                && _previewedTexture == _selected
                && _previewBackup.Count == _previewTargets.Count;
            if (sameTargets)
            {
                SceneView.RepaintAll();
                return;
            }

            // 目标变了（换贴图/重新扫描）：完整重建
            StopPreview();

            List<RefSlot> list = _previewTargets;
            if (list.Count == 0) return;

            for (int i = 0; i < list.Count; i++)
            {
                RefSlot slot = list[i];
                if (slot.mat == null) continue;

                _previewBackup.Add(new RefSlot { mat = slot.mat, prop = slot.prop, original = slot.mat.GetTexture(slot.prop) });
                Undo.RecordObject(slot.mat, "yuwanovo 贴图调色预览");
                slot.mat.SetTexture(slot.prop, _rt);
                EditorUtility.SetDirty(slot.mat);
            }


            _previewedTexture = _selected;
            SavePreviewState();
            _previewing = true;
            SceneView.RepaintAll();
        }

        internal static void StopPreviewGlobal()
        {
            for (int i = 0; i < _previewBackup.Count; i++)
            {
                RefSlot b = _previewBackup[i];
                if (b.mat != null)
                {
                    b.mat.SetTexture(b.prop, b.original);
                    EditorUtility.SetDirty(b.mat);
                }
            }
            _previewBackup.Clear();
            _previewedTexture = null;
            ClearPreviewState();
            _previewing = false;
            SceneView.RepaintAll();
        }

        private void StopPreview()
        {
            StopPreviewGlobal();
        }


        // ---------------- 烘焙 ----------------

        private void BakeSelected()
        {
            if (_selected == null) return;
            if (_tunerMat == null) ApplyParamsToMaterial();
            if (_tunerMat == null) return;

            int w = _selected.width;
            int h = _selected.height;

            // 烘焙用 sRGB RT：shader 输出线性值，写入时自动编码成 sRGB，PNG 才是正确的
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(_selected, rt, _tunerMat);

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            outTex.Apply();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            // 输出位置：原贴图旁边（默认）或 Yuwanovo_Tuned
            string srcPath = AssetDatabase.GetAssetPath(_selected);
            string outFolder = OutputFolder;
            if (_saveToOriginal && !string.IsNullOrEmpty(srcPath))
            {
                outFolder = System.IO.Path.GetDirectoryName(srcPath).Replace(System.IO.Path.DirectorySeparatorChar, '/');
            }
            if (!Directory.Exists(outFolder)) Directory.CreateDirectory(outFolder);

            // 备份原图（可选）
            if (_backupOriginal && !string.IsNullOrEmpty(srcPath) && !srcPath.Contains("_tuned_"))
            {
                string bdir = BackupFolder;
                if (!Directory.Exists(bdir)) Directory.CreateDirectory(bdir);
                string bpath = bdir + "/" + System.IO.Path.GetFileName(srcPath);
                if (!File.Exists(bpath)) File.Copy(srcPath, bpath);
            }

            string fileName = _selected.name + "_tuned_" + System.DateTime.Now.ToString("HHmmss") + ".png";
            string outPath = outFolder + "/" + fileName;

            byte[] png = outTex.EncodeToPNG();
            File.WriteAllBytes(outPath, png);
            UnityEngine.Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(outPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = Mathf.Max(w, h);
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;   // 保留原图 Alpha
                ti.alphaIsTransparency = true;                          // 让 Unity 按 DXT5 压缩（DXT1 会丢 Alpha）
                ti.SaveAndReimport();
            }

            Texture2D baked = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
            if (baked == null)
            {
                EditorUtility.DisplayDialog("yuwanovo", "烘焙后加载失败：" + outPath, "好");
                return;
            }

            StopPreview();

            List<RefSlot> list = _previewTargets;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].mat != null)
                {
                    Undo.RecordObject(list[i].mat, "yuwanovo 应用调色");
                    list[i].mat.SetTexture(list[i].prop, baked);
                    EditorUtility.SetDirty(list[i].mat);
                }
            }

            // 透明度调整默认 0（中性），烘焙后不需要重置
            if (_rememberParams) _history[baked] = CaptureParams();
            _selected = baked;
            RebuildTargets(baked);
            Debug.Log("yuwanovo: 已烘焙 " + outPath + "，并替换 " + (list != null ? list.Count : 0) + " 处引用");

            EditorUtility.DisplayDialog("yuwanovo · 贴图调色",
                "已生成：" + outPath + "\n\n并把 " + (list != null ? list.Count : 0) + " 个材质槽指向了新贴图。\n原贴图没有被修改。",
                "好");
        }

    }

    /// <summary>编辑器启动/域重载后，自动修复上次未还原的预览引用。</summary>
    [InitializeOnLoad]
    internal static class TunerRecovery
    {
        static TunerRecovery()
        {
            EditorApplication.delayCall += () =>
            {
                try { TextureTunerModule.RecoverPreviewState(); } catch { }
            };
        }
    }
}





































