// yuwanovo —— 贴图优化器
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 流程：把模型拖进顶部区域 → 遍历其下所有 Renderer 的材质 → 读出每个材质的所有贴图槽 →
//       按贴图去重罗列，并计算显存占用（导入格式 + mip 链）/ 未压缩占用 / 占总显存比例。
// 每个贴图可「定位」资源本身，也可「定位物体」跳到使用它的场景对象。
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace Yuwanovo
{
    internal sealed class TextureOptimizerModule : IYuwanovoModule
    {
        /// <summary>一次引用：哪个渲染器、哪个材质、哪个贴图槽。</summary>
        private sealed class Usage
        {
            public Renderer Renderer;
            public Material Material;
            public string Property;

            public GameObject Target
            {
                get { return Renderer != null ? Renderer.gameObject : null; }
            }

            public string Label
            {
                get
                {
                    string objName = Target != null ? Target.name : "(已丢失)";
                    string matName = Material != null ? Material.name : "(空材质)";
                    return objName + " · " + matName + " · " + Property;
                }
            }

            public string Path
            {
                get
                {
                    if (Target == null) return string.Empty;
                    return GetHierarchyPath(Target.transform);
                }
            }
        }

        /// <summary>一张贴图 + 它在哪些材质槽位被用到 + 占用统计。</summary>
        private sealed class TexSlot
        {
            public Texture Tex;
            public string AssetPath = string.Empty;
            public string Guid = string.Empty;
            public int Width;
            public int Height;
            public string Format = "-";
            public long VramBytes;
            public long UncompressedBytes;
            public bool Excluded;
            public bool HasAlpha;
            public bool KeepCompression = true;
            public bool IsUncompressed;   // 当前是未压缩格式（RGBA32 等）
            public bool CurrentCrunch;   // 当前是否已开 Crunch（包体压缩）
            public bool MipEnabled = true;   // 扫描时缓存：这张图有没有 mip
            public TextureImporterCompression CurrentComp = TextureImporterCompression.Compressed;
            public int TargetSize = 4096;   // 默认不缩：扫描时按原尺寸设置
            public TextureImporterCompression TargetComp = DefaultCompression();
            public bool TargetCrunch = true;
            public int TargetQuality = 100;
            public readonly List<Usage> Usages = new List<Usage>();

            /// <summary>用到本贴图的场景对象（去重）。</summary>
            public List<GameObject> Targets()
            {
                var list = new List<GameObject>();
                var seen = new HashSet<int>();
                for (int i = 0; i < Usages.Count; i++)
                {
                    GameObject go = Usages[i].Target;
                    if (go == null) continue;
                    if (seen.Add(go.GetInstanceID())) list.Add(go);
                }
                return list;
            }
        }

        /// <summary>按场景对象聚合的一组贴图。</summary>
        private sealed class ObjGroup
        {
            public GameObject Go;
            public string Path = string.Empty;
            public readonly List<TexSlot> Slots = new List<TexSlot>();
            public readonly HashSet<int> Seen = new HashSet<int>();
            public long Vram;
            public long Raw;
        }

        public string Name
        {
            get { return "贴图优化器"; }
        }


        // 排除项：按资源 GUID 记住（跨扫描/重启都有效），被排除的贴图不参与任何统计
        private static readonly List<string> _excludedOrder = new List<string>();
        private static readonly HashSet<string> _excludedSet = new HashSet<string>();
        private static bool _excludedInited;
        private static long _excludedVram;
        private static int _excludedCount;
        private static bool _exclFoldout = true;   // 默认展开，方便直接看到排除的是哪几张

        // 排除操作延迟到本帧绘制结束后执行，避免在遍历分组/贴图时改动它们
        private static TexSlot _pendingToggle;
        private static string _pendingRemoveGuid;
        private static bool _pendingClear;

        // ---- 状态 ----
        private static GameObject _root;
        private static GameObject[] _sceneRoots;
        private static string _label = string.Empty;
        private static readonly List<TexSlot> _slots = new List<TexSlot>();
        private static readonly List<string> _matNames = new List<string>();
        private static int _rendererCount;
        private static int _emptySlots;
        private static long _totalVram;
        private static long _totalRaw;
        private static Vector2 _scroll;
        private static bool _matFoldout;
        private static readonly HashSet<int> _openRows = new HashSet<int>();

        // 视图：0 = 全部贴图，1 = 按对象分组
        private static int _viewMode;
        private static bool _viewInited;
        // 分组层级（内部 0 基）：0 = 根对象（模型根），1 = 第 2 层，以此类推；-1 = 叶子对象。
        private static int _groupDepth = 1;
        // 排序：0 = 原版目录顺序，1 = 字母（英文优先），2 = 中文优先
        private static int _sortMode;
        private static int _maxDepth = 1;
        private static readonly List<GameObject> _allTargets = new List<GameObject>();
        private static readonly List<ObjGroup> _groups = new List<ObjGroup>();
        private static readonly HashSet<int> _openGroups = new HashSet<int>();

        // 隔离查看状态：只改 Scene 视图可见性，不改场景对象 / 材质 / 贴图数据；
        // _isolateTargets 存的是实际隔离的最上级分组（模型根/场景根下一级目录），不是根对象，也不是贴图的 Renderer 对象
        private static bool _isolateActive;
        private static readonly List<GameObject> _isolateTargets = new List<GameObject>();
        // 隔离期间临时启用的对象（原本 activeSelf=false）；退出隔离时全部还原
        private static readonly List<GameObject> _isolateActivated = new List<GameObject>();

        // 行内列坐标（每帧从第一行实测，供表头对齐用）
        private static float _colBoxX = -1f;
        private static float _colNameX = -1f;
        private static float _colVramX = -1f;
        private static float _colBtn1X = -1f;
        private static float _colBtn2X = -1f;
        private static float _colBtn3X = -1f;

        private static readonly Color CBarBack = new Color(0.5f, 0.5f, 0.5f, 0.25f);
        private static readonly Color CBarLow = new Color(0.25f, 0.68f, 0.62f, 0.95f);
        private static readonly Color CBarMid = new Color(0.95f, 0.68f, 0.20f, 0.95f);
        private static readonly Color CBarHigh = new Color(0.88f, 0.30f, 0.28f, 0.95f);

        private static bool HasData
        {
            get { return _root != null || _sceneRoots != null; }
        }

        public void Draw()
        {
            // 其它模块先载入了模型 → 自动同步过来
            if (YuwanovoSession.Root != null && YuwanovoSession.Root != _root)
            {
                ExitSceneIsolation();
                Scan(new[] { YuwanovoSession.Root });
            }

            if (!_viewInited)
            {
                _viewMode = YuwanovoSettings.ViewMode;
                _groupDepth = YuwanovoSettings.GroupDepth;
                _sortMode = YuwanovoSettings.SortMode;
                _viewInited = true;
            }

            LoadExcluded();

            DrawDropZone();
            DrawToolbar();

            if (!HasData)
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox(
                    "还没有载入模型。\n\n" +
                    "· 从「层级」面板把角色根对象拖到上面的方框里\n" +
                    "· 或者从「项目」面板拖一个模型/预制体进来\n" +
                    "· 选中物体后按 Ctrl+Alt+S（只扫选中）\n" +
                    "· 按 Ctrl+Alt+W 直接统计整个场景",
                    MessageType.None);
                return;
            }

            DrawSummary();
            DrawMaterialList();
            EditorGUILayout.Space(4f);
            DrawTable();
        }

        // ---------------- 对象定位 ----------------

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return string.Empty;
            var parts = new List<string>();
            while (t != null)
            {
                parts.Add(t.name);
                t = t.parent;
            }
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }

        /// <summary>选中并框住所给对象（Hierarchy 高亮 + Scene 视图聚焦）。</summary>
        internal static void FocusObjects(List<GameObject> targets)
        {
            if (targets == null || targets.Count == 0) return;

            var objs = new Object[targets.Count];
            for (int i = 0; i < targets.Count; i++) objs[i] = targets[i];

            Selection.objects = objs;
            EditorGUIUtility.PingObject(targets[0]);

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null) sv.FrameSelected();
        }

        /// <summary>
        /// 贴图对象所在的最上级分组：在模型根（扫全场景时为场景根）下取一级子物体。
        /// 例如 Kipfel/001.BlackRed/Onepiece 会取 001.BlackRed；目标直接挂在根下时取目标自身。
        /// </summary>
        private static List<GameObject> GetIsolationScope(List<GameObject> targets)
        {
            var roots = new List<GameObject>();
            if (targets == null || targets.Count == 0) return roots;

            var seen = new HashSet<int>();
            Transform modelRoot = _root != null ? _root.transform : null;
            for (int i = 0; i < targets.Count; i++)
            {
                GameObject go = targets[i];
                if (go == null) continue;
                Transform t = go.transform;

                Transform baseRoot = modelRoot;
                if (baseRoot == null)
                {
                    baseRoot = t;
                    while (baseRoot.parent != null) baseRoot = baseRoot.parent;
                }

                // 从目标向上走，停在 baseRoot 的下一级；目标就是 baseRoot 时退回 baseRoot 本身
                Transform child = t;
                Transform cur = t.parent;
                while (cur != null && cur != baseRoot)
                {
                    child = cur;
                    cur = cur.parent;
                }
                GameObject scope = cur == baseRoot ? child.gameObject : baseRoot.gameObject;
                if (seen.Add(scope.GetInstanceID())) roots.Add(scope);
            }
            if (roots.Count == 0)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    if (targets[i] != null) roots.Add(targets[i]);
                }
            }
            return roots;
        }

        /// <summary>当前 Scene 视图的隔离是否仍由本插件开启（用于避免误退出别的隔离）。</summary>
        private static bool IsIsolationMine()
        {
            SceneVisibilityManager svm = SceneVisibilityManager.instance;
            if (!_isolateActive || svm == null || !svm.IsCurrentStageIsolated()) return false;
            if (_isolateTargets.Count == 0) return false;

            bool hadLive = false;
            for (int i = 0; i < _isolateTargets.Count; i++)
            {
                GameObject go = _isolateTargets[i];
                if (go == null) continue;
                hadLive = true;
                if (!svm.IsHidden(go, false)) return true;
            }
            // 对象都被销毁时保守认为隔离还在，便于退出时清理干净
            return !hadLive;
        }

        /// <summary>给定对象集合是否正在被插件隔离（传入的是最上级对象）。</summary>
        private static bool IsIsolationActiveFor(List<GameObject> roots)
        {
            if (!_isolateActive || roots == null || roots.Count == 0) return false;
            if (!IsIsolationMine()) return false;
            if (roots.Count != _isolateTargets.Count) return false;

            for (int i = 0; i < roots.Count; i++)
            {
                GameObject target = roots[i];
                if (target == null) return false;
                bool found = false;
                for (int j = 0; j < _isolateTargets.Count; j++)
                {
                    GameObject mine = _isolateTargets[j];
                    if (mine != null && mine.GetInstanceID() == target.GetInstanceID()) { found = true; break; }
                }
                if (!found) return false;
            }
            return true;
        }

        /// <summary>隔离期间临时启用目标路径上原本关闭的对象（含父级），否则 inactive 对象无法显示。</summary>
        private static void EnableIsolationTargets(List<GameObject> targets)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                GameObject go = targets[i];
                if (go == null) continue;
                Transform t = go.transform;
                while (t != null)
                {
                    GameObject current = t.gameObject;
                    if (!current.activeSelf && !_isolateActivated.Contains(current))
                    {
                        _isolateActivated.Add(current);
                        current.SetActive(true);
                    }
                    t = t.parent;
                }
            }
        }

        /// <summary>恢复隔离期间临时启用的对象（原本都是关闭的）。</summary>
        private static void RestoreIsolationActivation()
        {
            for (int i = 0; i < _isolateActivated.Count; i++)
            {
                GameObject go = _isolateActivated[i];
                if (go != null) go.SetActive(false);
            }
            _isolateActivated.Clear();
        }

        /// <summary>退出插件开启的 Scene 视图隔离，恢复 Unity 原先的可见性与临时启用状态。</summary>
        internal static void ExitSceneIsolation()
        {
            bool hadIsolation = _isolateActive;
            bool hadActivation = _isolateActivated.Count > 0;
            if (!hadIsolation && !hadActivation) return;

            SceneVisibilityManager svm = SceneVisibilityManager.instance;
            if (hadIsolation && svm != null && svm.IsCurrentStageIsolated() && IsIsolationMine())
            {
                svm.ExitIsolation();
            }

            RestoreIsolationActivation();
            _isolateActive = false;
            _isolateTargets.Clear();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        /// <summary>打开/切到 Inspector（检查器），让选中的最上级分组可见；无界面环境跳过。</summary>
        private static void ShowInspectorWindow()
        {
            if (Application.isBatchMode) return;

            // 与 Window > General > Inspector（Ctrl+3）一致；已存在则切到该标签
            if (EditorApplication.ExecuteMenuItem("Window/General/Inspector")) return;

            System.Type inspectorType = System.Type.GetType("UnityEditor.InspectorWindow, UnityEditor.CoreModule");
            if (inspectorType == null)
            {
                System.Reflection.Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    inspectorType = assemblies[i].GetType("UnityEditor.InspectorWindow");
                    if (inspectorType != null) break;
                }
            }
            if (inspectorType != null) EditorWindow.GetWindow(inspectorType);
        }

        /// <summary>隔离当前贴图所在的最上级分组（模型根下一级，含子物体）并框选；当前已隔离同一范围时退出。</summary>
        private static void ToggleSceneIsolation(List<GameObject> targets)
        {
            if (targets == null) return;

            var valid = new List<GameObject>(targets.Count);
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null) valid.Add(targets[i]);
            }
            if (valid.Count == 0) return;

            List<GameObject> scope = GetIsolationScope(valid);
            if (scope.Count == 0) return;

            if (IsIsolationActiveFor(scope))
            {
                ExitSceneIsolation();
                return;
            }

            SceneVisibilityManager svm = SceneVisibilityManager.instance;
            if (svm == null) return;

            // 切换范围前先退出旧隔离、还原上一组的临时启用状态；
            // 如果 Scene 视图在别的隔离里（手动 Shift+H 或另一张图），也先退出。
            if (_isolateActive) ExitSceneIsolation();
            if (svm.IsCurrentStageIsolated()) svm.ExitIsolation();
            if (_isolateActivated.Count > 0) RestoreIsolationActivation();
            _isolateActive = false;
            _isolateTargets.Clear();

            // 目标分组/对象可能本身处于关闭状态；隔离期间临时启用，退出时还原
            EnableIsolationTargets(valid);

            svm.Isolate(scope.ToArray(), true);
            _isolateActive = true;
            for (int i = 0; i < scope.Count; i++) _isolateTargets.Add(scope[i]);

            FocusObjects(scope);
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            ShowInspectorWindow();
        }

        // ---------------- 排除项 ----------------

        private static void LoadExcluded()
        {
            if (_excludedInited) return;
            _excludedInited = true;

            _excludedOrder.Clear();
            _excludedSet.Clear();

            List<string> stored = YuwanovoSettings.Excluded;
            for (int i = 0; i < stored.Count; i++)
            {
                string guid = stored[i];
                if (!string.IsNullOrEmpty(guid) && _excludedSet.Add(guid)) _excludedOrder.Add(guid);
            }
        }

        /// <summary>把内存里的排除列表写回本地设置文件。</summary>
        private static void SyncExcludedToSettings()
        {
            List<string> target = YuwanovoSettings.Excluded;
            target.Clear();
            target.AddRange(_excludedOrder);
            YuwanovoSettings.SaveExcluded();
        }

        private static void SaveExcluded()
        {
            SyncExcludedToSettings();
        }

        private static void AddExclusion(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return;
            if (!_excludedSet.Add(guid)) return;
            _excludedOrder.Add(guid);
            SaveExcluded();
        }

        private static void RemoveExclusion(string guid)
        {
            if (!_excludedSet.Remove(guid)) return;
            _excludedOrder.Remove(guid);
            SaveExcluded();
        }

        private static void ToggleExclusion(TexSlot s)
        {
            if (s == null || string.IsNullOrEmpty(s.Guid)) return;
            if (_excludedSet.Contains(s.Guid)) RemoveExclusion(s.Guid);
            else AddExclusion(s.Guid);
            ApplyExclusions();
        }

        /// <summary>把排除集合应用到当前扫描结果，重算合计并重建分组。</summary>
        private static void ApplyExclusions()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];
                s.Excluded = s.Guid.Length > 0 && _excludedSet.Contains(s.Guid);
            }

            RecomputeTotals();
            BuildGroups();
        }

        private static void RecomputeTotals()
        {
            _totalVram = 0;
            _totalRaw = 0;
            _excludedVram = 0;
            _excludedCount = 0;

            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];

                // 全局合计永远包含全部贴图（"全部贴图"视图就是全部统计）
                _totalVram += s.VramBytes;
                _totalRaw += s.UncompressedBytes;

                // 排除项只用于"按对象分组"的归属合计
                if (s.Excluded)
                {
                    _excludedVram += s.VramBytes;
                    _excludedCount++;
                }
            }
        }

        // ---------------- 拖放区 ----------------

        private void DrawDropZone()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, 56f, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            string title = HasData
                ? "已载入：" + _label + "（再拖一个会替换）"
                : "把模型拖到这里";

            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 20f), title, EditorStyles.boldLabel);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 29f, rect.width - 20f, 18f),
                "层级里的对象或项目里的模型/预制体都行，松手即自动扫描材质与贴图", EditorStyles.miniLabel);

            Event e = Event.current;
            if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) && rect.Contains(e.mousePosition))
            {
                GameObject go = FirstGameObject(DragAndDrop.objectReferences);
                if (go == null)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
                }
                else
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    if (e.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        Load(go);
                        e.Use();
                    }
                }
            }
        }

        private static GameObject FirstGameObject(Object[] objs)
        {
            if (objs == null) return null;
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] is GameObject) return (GameObject)objs[i];
            }
            return null;
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(Selection.activeGameObject == null))
                {
                    if (GUILayout.Button("用当前选中的物体", EditorStyles.miniButton, GUILayout.Width(130f)))
                    {
                        Load(Selection.activeGameObject);
                    }
                }

                if (GUILayout.Button(new GUIContent("扫描整个场景", "统计整个场景里所有贴图的占用"),
                        EditorStyles.miniButton, GUILayout.Width(100f)))
                {
                    LoadScene();
                }

                using (new EditorGUI.DisabledScope(!HasData))
                {
                    if (GUILayout.Button("重新扫描", EditorStyles.miniButton, GUILayout.Width(80f)))
                    {
                        Rescan();
                    }
                }

                if (GUILayout.Button("清空", EditorStyles.miniButton, GUILayout.Width(60f)))
                {
                    ExitSceneIsolation();
                    Clear();
                }

                GUILayout.FlexibleSpace();
            }
        }

        // ---------------- 对外入口 ----------------

        internal static void LoadFromSelection()
        {
            if (Selection.activeGameObject != null) Load(Selection.activeGameObject);
        }

        internal static void LoadScene()
        {
            ExitSceneIsolation();
            LoadSceneCore();
        }

        private static void LoadSceneCore()
        {
            Scene sc = SceneManager.GetActiveScene();
            GameObject[] roots = sc.GetRootGameObjects();
            _root = null;
            _sceneRoots = roots;
            _label = "整个场景 " + sc.name + "（" + sc.path + "，"
                     + roots.Length + " 个根对象）";
            Scan(roots);
        }

        internal static GameObject Root
        {
            get { return _root; }
        }

        internal static int SlotCount
        {
            get { return _slots.Count; }
        }

        internal static long TotalVram
        {
            get { return _totalVram; }
        }

        /// <summary>在"全部贴图"和"按对象分组"之间切换。</summary>
        internal static void ToggleView()
        {
            _viewMode = 1 - _viewMode;
            _viewInited = true;
            YuwanovoSettings.ViewMode = _viewMode;
        }

        internal static int ViewMode
        {
            get { return _viewMode; }
        }

        /// <summary>调整分组层级（-1 = 叶子对象，0 = 场景根，1..N = 第 N 层祖先）。</summary>
        internal static void StepGroupDepth(int delta)
        {
            _groupDepth = Mathf.Clamp(_groupDepth + delta, -1, Mathf.Max(1, _maxDepth));
            _viewInited = true;
            YuwanovoSettings.GroupDepth = _groupDepth;
            BuildGroups();
        }

        internal static int GroupDepth
        {
            get { return _groupDepth; }
        }

        internal static int GroupCount
        {
            get { return _groups.Count; }
        }

        /// <summary>循环切换排序方式：原版目录 → 字母（英文优先）→ 中文优先。</summary>
        internal static void CycleSortMode()
        {
            _sortMode = (_sortMode + 1) % 4;
            _viewInited = true;
            YuwanovoSettings.SortMode = _sortMode;
            SortGroups();
        }

        internal static int SortMode
        {
            get { return _sortMode; }
        }

        /// <summary>清空全部排除项。</summary>
        internal static string ClearExclusions()
        {
            int n = _excludedOrder.Count;
            _excludedOrder.Clear();
            _excludedSet.Clear();
            SaveExcluded();
            ApplyExclusions();
            return "已清空 " + n + " 个排除项";
        }

        /// <summary>当前分组视图的合计（已扣除排除项）。</summary>
        private static long GroupVramSum()
        {
            long sum = 0;
            for (int i = 0; i < _groups.Count; i++) sum += _groups[i].Vram;
            return sum;
        }

        /// <summary>排除/恢复"占用最大的那张还没被排除的贴图"，返回可读的结果说明。</summary>
        internal static string ToggleTopExclusion()
        {
            if (_slots.Count == 0) return "还没有扫描结果";

            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];
                if (s.Excluded || string.IsNullOrEmpty(s.Guid)) continue;

                long before = GroupVramSum();
                int groupsBefore = _groups.Count;

                ToggleExclusion(s);

                return string.Format("排除「{0}」→ 分组合计 {1:F2} → {2:F2} MB（全局合计仍 {3:F2} MB），分组 {4} → {5} 组",
                    s.Tex.name, before / 1048576.0, GroupVramSum() / 1048576.0, _totalVram / 1048576.0,
                    groupsBefore, _groups.Count);
            }

            // 全被排除了：恢复第一张
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Excluded || string.IsNullOrEmpty(_slots[i].Guid)) continue;
                ToggleExclusion(_slots[i]);
                return "全部已排除，已恢复「" + _slots[i].Tex.name + "」→ 合计 " + (_totalVram / 1048576.0).ToString("F2") + " MB";
            }

            return "没有可操作的贴图（缺少资源路径）";
        }

        /// <summary>排序比较器自检：用固定样本打印三种规则下的结果，便于核对。</summary>
        internal static string SelfTestSort()
        {
            string[] names = { "Body", "apple", "Apple", "苹果", "_temp", "1Knife", "猫耳", "Cat_Ear", "!!x", "Zebra", "zebra" };

            var m1 = new List<string>(names);
            m1.Sort((a, b) => CompareName(a, b, 1));

            var m2 = new List<string>(names);
            m2.Sort((a, b) => CompareName(a, b, 2));

            return "mode1(英文优先): " + string.Join(" | ", m1.ToArray())
                 + "\nmode2(中文优先): " + string.Join(" | ", m2.ToArray());
        }

        /// <summary>占用最大的那张贴图，被哪些对象使用。</summary>
        internal static List<GameObject> TopSlotTargets()
        {
            if (_slots.Count == 0) return new List<GameObject>();
            return _slots[0].Targets();
        }

        // ---------------- 扫描 ----------------

        private static void Clear()
        {
            _root = null;
            _sceneRoots = null;
            _label = string.Empty;
            _slots.Clear();
            _matNames.Clear();
            _rendererCount = 0;
            _emptySlots = 0;
            _totalVram = 0;
            _totalRaw = 0;
            _openRows.Clear();
            YuwanovoSession.Clear();
            _groups.Clear();
            _openGroups.Clear();
            _allTargets.Clear();
            _colBoxX = _colNameX = _colVramX = _colBtn1X = _colBtn2X = _colBtn3X = -1f;
        }

        private static void Rescan()
        {
            if (_root != null) Load(_root);
            else if (_sceneRoots != null) LoadSceneCore();
        }

        /// <summary>重开窗口时清空所有会话状态（拖入的模型、列表、选择）。</summary>
        internal static void ResetState()
        {
            ExitSceneIsolation();
            _root = null;
            _sceneRoots = null;
            _label = string.Empty;
            _slots.Clear();
            _matNames.Clear();
            _selected.Clear();
            _openRows.Clear();
            _rendererCount = 0;
            _emptySlots = 0;
            _totalVram = 0;
            _totalRaw = 0;
            _pendingToggle = null;
            _pendingRemoveGuid = null;
            _pendingClear = false;
        }

        private static void Load(GameObject root)
        {
            // 只有模型真正变化（或清空）时才退出隔离；压缩后的 Rescan 仍用同一个 root，保留隔离便于看结果
            if (root == null || _root != root) ExitSceneIsolation();
            Clear();
            if (root == null) return;
            _root = root;
            _label = root.name;
            YuwanovoSession.Set(root, root.name);
            Scan(new[] { root });
        }

        private static void Scan(GameObject[] roots)
        {
            LoadExcluded();

            _slots.Clear();
            _matNames.Clear();
            _rendererCount = 0;
            _emptySlots = 0;

            Dictionary<int, TexSlot> byTex = new Dictionary<int, TexSlot>();
            HashSet<int> seenMat = new HashSet<int>();

            for (int rootIdx = 0; rootIdx < roots.Length; rootIdx++)
            {
                GameObject root = roots[rootIdx];
                if (root == null) continue;

                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                _rendererCount += renderers.Length;

                for (int r = 0; r < renderers.Length; r++)
                {
                    Renderer rd = renderers[r];
                    if (rd == null) continue;
                    Material[] mats = rd.sharedMaterials;   // shared：不实例化材质
                    if (mats == null) continue;

                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null) continue;

                        if (seenMat.Add(mat.GetInstanceID())) _matNames.Add(mat.name);

                        Shader sh = mat.shader;
                        if (sh == null) continue;

                        int count = ShaderUtil.GetPropertyCount(sh);
                        for (int p = 0; p < count; p++)
                        {
                            if (ShaderUtil.GetPropertyType(sh, p) != ShaderUtil.ShaderPropertyType.TexEnv) continue;

                            string prop = ShaderUtil.GetPropertyName(sh, p);
                            Texture tex = mat.GetTexture(prop);
                            if (tex == null)
                            {
                                _emptySlots++;
                                continue;
                            }

                            int key = tex.GetInstanceID();
                            TexSlot slot;
                            if (!byTex.TryGetValue(key, out slot))
                            {
                                slot = new TexSlot();
                                slot.Tex = tex;
                                slot.AssetPath = AssetDatabase.GetAssetPath(tex);
                                slot.Guid = AssetDatabase.AssetPathToGUID(slot.AssetPath);
                                TexSlot s2 = slot;
                                TextureImporter ti2 = null;
                                try { ti2 = AssetImporter.GetAtPath(slot.AssetPath) as TextureImporter; } catch { }
                                if (ti2 != null) s2.CurrentComp = ti2.textureCompression;
                if (ti2 != null) s2.CurrentCrunch = ti2.crunchedCompression;
                                string fmtUpper = (slot.Format ?? string.Empty).ToUpperInvariant();
                                s2.HasAlpha = fmtUpper.Contains("DXT5") || fmtUpper.Contains("BC7") || fmtUpper.Contains("BC3")
                                              || fmtUpper.Contains("RGBA") || fmtUpper.Contains("ARGB") || fmtUpper.Contains("ASTC");
                                slot.Excluded = slot.Guid.Length > 0 && _excludedSet.Contains(slot.Guid);
                                slot.Width = tex.width;
                                slot.Height = tex.height;
                                slot.TargetSize = SizeOptionFor(Mathf.Max(slot.Width, slot.Height));   // 默认=原尺寸，不缩放

                                Texture2D t2 = tex as Texture2D;
                                slot.Format = (t2 != null) ? t2.format.ToString() : tex.GetType().Name;
                                slot.IsUncompressed = (t2 != null) && !GraphicsFormatUtility.IsCompressedFormat(t2.graphicsFormat);

                                ComputeBytes(slot);
                                byTex.Add(key, slot);
                                _slots.Add(slot);
                            }

                            var usage = new Usage();
                            usage.Renderer = rd;
                            usage.Material = mat;
                            usage.Property = prop;
                            slot.Usages.Add(usage);
                        }
                    }
                }
            }

            _slots.Sort((a, b) => b.VramBytes.CompareTo(a.VramBytes));

            RecomputeTotals();

            // 收集所有被引用的对象，供"分组层级"下拉框做层级预览
            _allTargets.Clear();
            var seenGo = new HashSet<int>();
            for (int i = 0; i < _slots.Count; i++)
            {
                for (int u = 0; u < _slots[i].Usages.Count; u++)
                {
                    GameObject go = _slots[i].Usages[u].Target;
                    if (go != null && seenGo.Add(go.GetInstanceID())) _allTargets.Add(go);
                }
            }

            _maxDepth = 1;
            for (int i = 0; i < _allTargets.Count; i++)
            {
                int d = ChainOf(_allTargets[i]).Count - 1;
                if (d > _maxDepth) _maxDepth = d;
            }
            if (_maxDepth > 8) _maxDepth = 8;
            if (_groupDepth > _maxDepth) _groupDepth = _maxDepth;

            BuildGroups();
        }

        /// <summary>按"使用它的场景对象"重新聚合贴图（同一张图被多个对象用时会各自计入）。</summary>
        private static void BuildGroups()
        {
            _groups.Clear();
            _openGroups.Clear();

            Dictionary<int, ObjGroup> byKey = new Dictionary<int, ObjGroup>();

            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot slot = _slots[i];
                if (slot.Excluded) continue;
                for (int u = 0; u < slot.Usages.Count; u++)
                {
                    GameObject go = slot.Usages[u].Target;
                    if (go == null) continue;

                    // 关键：分组键不是叶子对象，而是按「分组层级」选出的那个祖先
                    GameObject key = AncestorAt(go, _groupDepth);
                    if (key == null) key = go;

                    int keyId = key.GetInstanceID();
                    ObjGroup g;
                    if (!byKey.TryGetValue(keyId, out g))
                    {
                        g = new ObjGroup();
                        g.Go = key;
                        g.Path = GetHierarchyPath(key.transform);
                        byKey.Add(keyId, g);
                        _groups.Add(g);
                    }

                    if (g.Seen.Add(slot.Tex.GetInstanceID()))
                    {
                        g.Slots.Add(slot);
                        g.Vram += slot.VramBytes;
                        g.Raw += slot.UncompressedBytes;
                    }
                }
            }

            SortGroups();
        }

        /// <summary>按当前排序方式重排分组。</summary>
        private static void SortGroups()
        {
            switch (_sortMode)
            {
                case 1:
                    _groups.Sort((a, b) => CompareName(NameOf(a), NameOf(b), 1));
                    break;
                case 2:
                    _groups.Sort((a, b) => CompareName(NameOf(a), NameOf(b), 2));
                    break;
                case 3:
                    _groups.Sort((a, b) => b.Vram.CompareTo(a.Vram));
                    break;
                default:
                    _groups.Sort(CompareByHierarchy);
                    break;
            }
        }

        private static string NameOf(ObjGroup g)
        {
            return g.Go != null ? g.Go.name : string.Empty;
        }

        /// <summary>原版目录顺序：按层级里的兄弟序号逐级比较。</summary>
        private static int CompareByHierarchy(ObjGroup x, ObjGroup y)
        {
            if (x.Go == null && y.Go == null) return 0;
            if (x.Go == null) return 1;
            if (y.Go == null) return -1;

            List<int> ax = SiblingPath(x.Go.transform);
            List<int> by = SiblingPath(y.Go.transform);

            int n = Mathf.Min(ax.Count, by.Count);
            for (int i = 0; i < n; i++)
            {
                if (ax[i] != by[i]) return ax[i].CompareTo(by[i]);
            }
            return ax.Count.CompareTo(by.Count);
        }

        private static List<int> SiblingPath(Transform t)
        {
            var path = new List<int>();
            while (t != null)
            {
                path.Add(t.GetSiblingIndex());
                t = t.parent;
            }
            path.Reverse();
            return path;
        }

        private static bool IsCjk(char c)
        {
            return (c >= 0x4E00 && c <= 0x9FFF)      // 基本汉字
                || (c >= 0x3400 && c <= 0x4DBF)      // 扩展 A
                || (c >= 0xF900 && c <= 0xFAFF);     // 兼容汉字
        }

        /// <summary>字符分级：0/1/2 = 三档；sub 用于档内细分（英文大写优先）。</summary>
        private static int CharRank(char c, int mode, out int sub)
        {
            sub = 0;

            bool upper = c >= 'A' && c <= 'Z';
            bool lower = c >= 'a' && c <= 'z';
            bool digit = c >= '0' && c <= '9';

            if (IsCjk(c)) return mode == 1 ? 1 : 0;              // 字母模式：中文第二；中文模式：中文第一
            if (upper || lower)
            {
                sub = upper ? 0 : 1;                             // 同一档里大写优先
                return mode == 1 ? 0 : 1;
            }

            // 特殊字符（数字排在其它符号前，符号按码点）
            sub = digit ? 0 : 1;
            return 2;
        }

        /// <summary>按字符分级比较名字。mode 1 = 英文先，mode 2 = 中文先；最后都是特殊字符。</summary>
        private static int CompareName(string a, string b, int mode)
        {
            if (a == null) a = string.Empty;
            if (b == null) b = string.Empty;

            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                int sa, sb;
                int ra = CharRank(a[i], mode, out sa);
                int rb = CharRank(b[j], mode, out sb);

                if (ra != rb) return ra.CompareTo(rb);
                if (sa != sb) return sa.CompareTo(sb);
                if (a[i] != b[j]) return a[i].CompareTo(b[j]);

                i++;
                j++;
            }
            return (a.Length - i).CompareTo(b.Length - j);
        }

        /// <summary>从场景根到自身的链条（chain[0] = 根）。</summary>
        private static List<Transform> ChainOf(GameObject go)
        {
            var chain = new List<Transform>();
            if (go == null) return chain;
            Transform t = go.transform;
            while (t != null)
            {
                chain.Add(t);
                t = t.parent;
            }
            chain.Reverse();
            return chain;
        }

        /// <summary>取 depth 层的祖先；depth = -1 表示它自己（叶子）。</summary>
        private static GameObject AncestorAt(GameObject go, int depth)
        {
            if (go == null) return null;
            if (depth < 0) return go;

            List<Transform> chain = ChainOf(go);
            if (chain.Count == 0) return go;
            int idx = Mathf.Clamp(depth, 0, chain.Count - 1);
            return chain[idx].gameObject;
        }

        /// <summary>某个层级上会分成多少组，以及第一组的名字（给下拉框做预览）。</summary>
        private static void DepthPreview(int depth, out int count, out string sample)
        {
            var seen = new HashSet<int>();
            sample = string.Empty;
            for (int i = 0; i < _allTargets.Count; i++)
            {
                GameObject a = AncestorAt(_allTargets[i], depth);
                if (a == null) continue;
                if (seen.Add(a.GetInstanceID()) && sample.Length == 0) sample = a.name;
            }
            count = seen.Count;
        }

        /// <summary>mip 层数：优先按导入设置推（与贴图是否已加载无关，保证同一工程算出的数一致）。</summary>
        private static int MipCount(TexSlot s, Texture2D t2)
        {
            if (!string.IsNullOrEmpty(s.AssetPath))
            {
                TextureImporter ti = AssetImporter.GetAtPath(s.AssetPath) as TextureImporter;
                if (ti != null)
                {
                    s.MipEnabled = ti.mipmapEnabled;
                    if (!ti.mipmapEnabled) return 1;
                    int longest = Mathf.Max(1, Mathf.Max(s.Width, s.Height));
                    return Mathf.FloorToInt(Mathf.Log(longest, 2f)) + 1;
                }
            }
            return Mathf.Max(1, t2.mipmapCount);
        }

        private static void ComputeBytes(TexSlot s)
        {
            Texture2D t2 = s.Tex as Texture2D;
            if (t2 == null)
            {
                s.VramBytes = 0;
                s.UncompressedBytes = (long)s.Width * s.Height * 4;
                return;
            }

            GraphicsFormat gf = t2.graphicsFormat;
            int mips = MipCount(s, t2);

            if (gf == GraphicsFormat.None)
            {
                s.VramBytes = 0;
            }
            else
            {
                int bw = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockWidth(gf));
                int bh = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockHeight(gf));
                int blockBytes = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockSize(gf));

                long vram = 0;
                for (int i = 0; i < mips; i++)
                {
                    int w = Mathf.Max(1, s.Width >> i);
                    int h = Mathf.Max(1, s.Height >> i);
                    long bx = (w + bw - 1) / bw;
                    long by = (h + bh - 1) / bh;
                    vram += bx * by * blockBytes;
                }

                if (vram <= 0) vram = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t2);
                s.VramBytes = vram;
            }

            long raw = 0;
            for (int i = 0; i < mips; i++)
            {
                int w = Mathf.Max(1, s.Width >> i);
                int h = Mathf.Max(1, s.Height >> i);
                raw += (long)w * h * 4;
            }
            s.UncompressedBytes = raw;
        }

        // ---------------- 汇总 ----------------

        private static string Mb(long bytes)
        {
            if (bytes >= 1024L * 1024L) return (bytes / (1024.0 * 1024.0)).ToString("F2") + " MB";
            return (bytes / 1024.0).ToString("F0") + " KB";
        }

        private void DrawSummary()
        {
            double savedRatio = _totalRaw > 0 ? 1.0 - (double)_totalVram / _totalRaw : 0.0;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(
                    string.Format("当前显存占用 {0}　　压缩前占用 {1}　　压缩已省 {2:F0}%",
                        Mb(_totalVram), Mb(_totalRaw), savedRatio * 100.0),
                    EditorStyles.boldLabel);

                EditorGUILayout.LabelField(
                    string.Format("渲染器 {0} · 材质 {1} · 贴图 {2} 张 · 空槽 {3} · 最大单张 {4}",
                        _rendererCount, _matNames.Count, _slots.Count, _emptySlots,
                        _slots.Count > 0 ? Mb(_slots[0].VramBytes) : "-"),
                    EditorStyles.miniLabel);

                if (_excludedCount > 0 && _viewMode == 1)
                {
                    EditorGUILayout.LabelField(
                        string.Format("已排除 {0} 张（{1}）不计入分组合计；全局合计仍含全部", _excludedCount, Mb(_excludedVram)),
                        EditorStyles.miniLabel);
                }

                Rect bar = GUILayoutUtility.GetRect(10f, 16f, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(bar, CBarBack);
                    if (_totalRaw > 0)
                    {
                        EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width, bar.height),
                            new Color(0.55f, 0.55f, 0.55f, 0.35f));
                        EditorGUI.DrawRect(
                            new Rect(bar.x, bar.y, bar.width * (float)((double)_totalVram / _totalRaw), bar.height),
                            CBarLow);
                    }
                }
                GUI.Label(new Rect(bar.x + 6f, bar.y - 1f, bar.width - 12f, bar.height),
                    "实心 = 当前显存　半透明 = 压缩前占用", EditorStyles.miniLabel);
            }
        }

        private void DrawMaterialList()
        {
            _matFoldout = EditorGUILayout.Foldout(_matFoldout, "材质列表（" + _matNames.Count + "）", true);
            if (!_matFoldout) return;

            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = 0; i < _matNames.Count; i++)
                {
                    EditorGUILayout.LabelField("· " + _matNames[i], EditorStyles.miniLabel);
                }
            }
        }

        private void DrawExclusionStrip()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                Rect rect = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));
                GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
                GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 18f),
                    _excludedOrder.Count == 0
                        ? "排除项：把贴图拖到这里 → 不计入下面的分组合计（全局合计不受影响）"
                        : "排除项（" + _excludedOrder.Count + " 张 · " + Mb(_excludedVram) + " 已从分组剔除）　继续拖贴图可添加",
                    EditorStyles.miniLabel);

                Event e = Event.current;
                if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) && rect.Contains(e.mousePosition))
                {
                    Object[] objs = DragAndDrop.objectReferences;
                    bool anyTexture = false;
                    for (int i = 0; i < objs.Length; i++)
                    {
                        if (objs[i] is Texture) { anyTexture = true; break; }
                    }

                    if (!anyTexture)
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
                    }
                    else
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                        if (e.type == EventType.DragPerform)
                        {
                            DragAndDrop.AcceptDrag();
                            for (int i = 0; i < objs.Length; i++)
                            {
                                Texture t = objs[i] as Texture;
                                if (t == null) continue;
                                string path = AssetDatabase.GetAssetPath(t);
                                if (!string.IsNullOrEmpty(path)) AddExclusion(AssetDatabase.AssetPathToGUID(path));
                            }
                            ApplyExclusions();
                            e.Use();
                        }
                    }
                }

                if (_excludedOrder.Count == 0) return;

                _exclFoldout = EditorGUILayout.Foldout(_exclFoldout,
                    "已排除 " + _excludedOrder.Count + " 张（" + Mb(_excludedVram) + "）—— 展开可逐张移除", true);

                if (!_exclFoldout) return;

                for (int i = _excludedOrder.Count - 1; i >= 0; i--)
                {
                    string guid = _excludedOrder[i];
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string name = string.IsNullOrEmpty(path) ? ("(缺失 " + guid + ")") : System.IO.Path.GetFileNameWithoutExtension(path);

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Texture2D th = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                        if (th != null)
                        {
                            Texture icon = AssetPreview.GetMiniThumbnail(th);
                            if (icon != null) GUILayout.Label(icon, GUILayout.Width(28f), GUILayout.Height(28f));
                        }

                        GUILayout.Label("· " + name, EditorStyles.miniLabel);
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button("移除", EditorStyles.miniButton, GUILayout.Width(46f), GUILayout.Height(16f)))
                        {
                            _pendingRemoveGuid = guid;
                        }
                    }
                }

                if (GUILayout.Button("清空排除项", EditorStyles.miniButton, GUILayout.Width(90f), GUILayout.Height(16f)))
                {
                    _pendingClear = true;
                }
            }
        }

        // ---------------- 优化模式：批量改导入设置（可还原） ----------------

        [System.Serializable]
        private sealed class ImportBackupEntry
        {
            public string guid;
            public string path;
            public int maxSize;
            public int compression;
            public bool crunch;
            public int quality;
        }

        [System.Serializable]
        private sealed class ImportBackupManifest
        {
            public string created = string.Empty;
            public List<ImportBackupEntry> entries = new List<ImportBackupEntry>();
        }

        private static readonly HashSet<string> _selected = new HashSet<string>();

        private static TextureImporterCompression DefaultCompression()
        {
            System.Array vals = System.Enum.GetValues(typeof(TextureImporterCompression));
            for (int i = 0; i < vals.Length; i++)
            {
                TextureImporterCompression v = (TextureImporterCompression)vals.GetValue(i);
                if (v.ToString().IndexOf("Normal", System.StringComparison.OrdinalIgnoreCase) >= 0) return v;
            }
            return TextureImporterCompression.Compressed;
        }

        private static string CompressionLabel(TextureImporterCompression c)
        {
            switch (c.ToString())
            {
                case "Uncompressed": return "不压缩";
                case "Compressed": return "正常质量";
                case "CompressedHQ": return "高质量";
                case "CompressedLQ": return "低质量";
                case "NormalQuality": return "法线质量";
                default: return c.ToString();
            }
        }

        private static string ProjectRootPath
        {
            get { return Directory.GetParent(Application.dataPath).FullName; }
        }

        // 表头对齐用的列坐标（每帧从第一行实测）
        private static float _optNowX = -1f;
        private static float _optAfterX = -1f;
        private static float _optSaveX = -1f;

        // 压缩枚举的中文标签缓存
        /// <summary>把贴图当前尺寸映射到下拉档位：取"不小于它"的最小档，保证默认不缩放。</summary>
        private static int SizeOptionFor(int px)
        {
            int[] sizes = { 256, 512, 1024, 2048, 4096 };
            for (int i = 0; i < sizes.Length; i++)
            {
                if (px <= sizes[i]) return sizes[i];
            }
            return 4096;
        }
        private static string[] _compNames;
        private static TextureImporterCompression[] _compValues;

        private static void EnsureCompressionList()
        {
            if (_compNames != null) return;

            // 只留三档：保持原样（UI 层） / 正常质量 / 低质量
            // 去掉：不压缩（几乎用不到）、高质量 BC7（显存与正常质量相同，且不支持 Crunch）
            System.Array vals = System.Enum.GetValues(typeof(TextureImporterCompression));
            List<string> names = new List<string>();
            List<TextureImporterCompression> values = new List<TextureImporterCompression>();
            for (int i = 0; i < vals.Length; i++)
            {
                TextureImporterCompression v = (TextureImporterCompression)vals.GetValue(i);
                if (v == TextureImporterCompression.Uncompressed) continue;
                if (v == TextureImporterCompression.CompressedHQ) continue;
                values.Add(v);
                names.Add(CompressionLabel(v));
            }
            _compValues = values.ToArray();
            _compNames = names.ToArray();
        }

        /// <summary>自检：同一张图在四个压缩档位下的估算显存。</summary>
        internal static string SelfTestEstimate()
        {
            if (_slots.Count == 0) return "没有扫描结果，先按 Ctrl+Alt+W 扫描";
            EnsureCompressionList();

            TexSlot s = _slots[0];
            TextureImporterCompression old = s.TargetComp;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(s.Tex.name).Append("（目标 ").Append(s.TargetSize).Append("，当前实测 ").Append(Mb(s.VramBytes)).Append("）：");

            System.Array vals = System.Enum.GetValues(typeof(TextureImporterCompression));
            for (int i = 0; i < vals.Length; i++)
            {
                s.KeepCompression = false;
                s.TargetComp = (TextureImporterCompression)vals.GetValue(i);
                sb.Append(CompressionLabel(s.TargetComp)).Append("=").Append(Mb(EstimateVramAtSize(s, s.TargetSize))).Append("  ");
            }
            s.TargetComp = old;
            s.KeepCompression = true;
            return sb.ToString();
        }
        internal static string DumpCompressionEnum()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            System.Array vals = System.Enum.GetValues(typeof(TextureImporterCompression));
            for (int i = 0; i < vals.Length; i++) sb.Append(vals.GetValue(i)).Append(" | ");
            return "TextureImporterCompression = " + sb;
        }

        private static Vector2 _optListScroll;

        internal static void DrawOptimizePage(float windowHeight)
        {
            if (!HasData)
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox(
                    "还没有载入模型。\n\n先回到「贴图优化器」把模型拖进去（或按 Ctrl+Alt+W 统计整个场景），再回来这里做优化。",
                    MessageType.None);
                return;
            }

            EnsureCompressionList();

            // 顶部：批量勾选
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("全选", EditorStyles.toolbarButton, GUILayout.Width(44f))) SelectAllSlots();
                if (GUILayout.Button("清空", EditorStyles.toolbarButton, GUILayout.Width(44f))) _selected.Clear();
                GUILayout.FlexibleSpace();
                GUILayout.Label("共 " + _slots.Count + " 张 · 已选 " + _selected.Count + " 张", EditorStyles.miniLabel);
            }

            DrawOptimizeHeader();

            // 上半屏：贴图列表（自己有滚动条，占一半高度）
            float listHeight = Mathf.Clamp(windowHeight * 0.56f, 150f, Mathf.Max(170f, windowHeight - 240f));
            _optListScroll = EditorGUILayout.BeginScrollView(_optListScroll, false, true, GUILayout.Height(listHeight));
            for (int i = 0; i < _slots.Count; i++)
            {
                DrawOptimizeRow(_slots[i], i);
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(4f);

            // 下半屏：操作区（后续功能也放这里）
            DrawOptimizeFooter();
        }

        /// <summary>列头：不猜列宽，用上一帧从行里量到的坐标画。</summary>
        private static void DrawOptimizeHeader()
        {
            Rect hdr = GUILayoutUtility.GetRect(0f, 18f, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;

            EditorGUI.DrawRect(hdr, new Color(0f, 0f, 0f, 0.16f));
            GUIStyle st = EditorStyles.miniBoldLabel;
            if (_optNowX > 0f) GUI.Label(new Rect(_optNowX, hdr.y, 70f, hdr.height), "现在", st);
            if (_optAfterX > 0f) GUI.Label(new Rect(_optAfterX, hdr.y, 70f, hdr.height), "改后", st);
            if (_optSaveX > 0f) GUI.Label(new Rect(_optSaveX, hdr.y, 76f, hdr.height), "省", st);
        }

        /// <summary>每张贴图一个独立的小压缩面板：自己的尺寸/压缩/质量 + 现在→改后→省。</summary>
        private static void DrawOptimizeRow(TexSlot s, int index)
        {
            EnsureCompressionList();

            int oldSize = s.TargetSize;
            TextureImporterCompression oldComp = s.TargetComp;
            bool oldCrunch = s.TargetCrunch;
            int oldQuality = s.TargetQuality;

            long after = EstimateVramAtSize(s, s.TargetSize);
            long save = s.VramBytes - after;
            if (save < 0) save = 0;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                // 第一行：勾选 · 缩略图 · 名称 / 尺寸格式引用 ……… 现在 → 改后 −省
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool sel = !string.IsNullOrEmpty(s.Guid) && _selected.Contains(s.Guid);
                    bool selNow = GUILayout.Toggle(sel, GUIContent.none, GUILayout.Width(16f));
                    if (selNow != sel && !string.IsNullOrEmpty(s.Guid)) ToggleSelection(s);

                    Texture icon = AssetPreview.GetMiniThumbnail(s.Tex);
                    if (icon != null) GUILayout.Label(icon, GUILayout.Width(28f), GUILayout.Height(28f));

                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label(s.Tex.name, EditorStyles.boldLabel);
                        GUILayout.Label(s.Width + "×" + s.Height + " · " + s.Format + " · 引用 " + s.Usages.Count + " 处",
                            EditorStyles.miniLabel);
                    }

                    GUILayout.FlexibleSpace();

                    GUILayout.Label(Mb(s.VramBytes), EditorStyles.miniLabel, GUILayout.Width(70f));
                    if (index == 0 && Event.current.type == EventType.Repaint) _optNowX = GUILayoutUtility.GetLastRect().x;


                    GUILayout.Label(save > 0 ? Mb(after) : "不变",
                        save > 0 ? EditorStyles.boldLabel : EditorStyles.miniLabel, GUILayout.Width(70f));
                    if (index == 0 && Event.current.type == EventType.Repaint) _optAfterX = GUILayoutUtility.GetLastRect().x;

                    GUILayout.Label(save > 0 ? ("−" + Mb(save)) : "—", EditorStyles.miniLabel, GUILayout.Width(76f));
                    if (index == 0 && Event.current.type == EventType.Repaint) _optSaveX = GUILayoutUtility.GetLastRect().x;
                }

                // 第二行：这张图自己的压缩参数
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(10f);

                    int[] sizes = { 256, 512, 1024, 2048, 4096 };
                    string[] labels = { "256", "512", "1024", "2048", "4096" };
                    int idx = Mathf.Clamp(System.Array.IndexOf(sizes, s.TargetSize), 0, sizes.Length - 1);
                    idx = EditorGUILayout.Popup(idx, labels, GUILayout.Width(80f));
                    s.TargetSize = sizes[idx];

                    GUILayout.Space(8f);
                    GUILayout.Label("压缩", EditorStyles.miniLabel, GUILayout.Width(30f));
                    string[] compLabels = new string[_compNames.Length + 1];
                    compLabels[0] = "保持原样";
                    System.Array.Copy(_compNames, 0, compLabels, 1, _compNames.Length);
                    int ci = s.KeepCompression ? 0 : (Mathf.Max(0, System.Array.IndexOf(_compValues, s.TargetComp)) + 1);
                    ci = EditorGUILayout.Popup(ci, compLabels, GUILayout.Width(124f));
                    if (ci == 0) s.KeepCompression = true;
                    else
                    {
                        s.KeepCompression = false;
                        s.TargetComp = _compValues[Mathf.Clamp(ci - 1, 0, _compValues.Length - 1)];
                    }

                                        using (new EditorGUI.DisabledScope(s.KeepCompression))
                    {
                        s.TargetCrunch = GUILayout.Toggle(s.TargetCrunch, " Crunch", GUILayout.Width(80f));
                    }

                    GUILayout.Label("质量", EditorStyles.miniLabel, GUILayout.Width(30f));
                    using (new EditorGUI.DisabledScope(s.KeepCompression))
                    {
                        s.TargetQuality = Mathf.RoundToInt(GUILayout.HorizontalSlider(s.TargetQuality, 0f, 100f, GUILayout.Width(90f)));
                        GUILayout.Label(s.TargetQuality.ToString(), EditorStyles.miniLabel, GUILayout.Width(26f));
                    }

                    GUILayout.FlexibleSpace();

                    // 三个等宽方形按钮：定位贴图（项目）/ 定位层级（场景对象）/ 隔离查看（Scene 视图）
                    if (GUILayout.Button(new GUIContent("定位贴图", "在项目面板中高亮这张贴图"),
                            EditorStyles.miniButton, GUILayout.Width(72f), GUILayout.Height(22f)))
                    {
                        EditorGUIUtility.PingObject(s.Tex);
                    }

                    if (GUILayout.Button(new GUIContent("定位层级", "选中并框住使用它（们）的场景对象"),
                            EditorStyles.miniButton, GUILayout.Width(72f), GUILayout.Height(22f)))
                    {
                        FocusObjects(s.Targets());
                    }

                    List<GameObject> isoTargets = s.Targets();
                    List<GameObject> isoScope = GetIsolationScope(isoTargets);
                    using (new EditorGUI.DisabledScope(isoScope.Count == 0))
                    {
                        bool isolated = IsIsolationActiveFor(isoScope);
                        GUIContent isoLabel = new GUIContent(
                            isolated ? "退出隔离" : "隔离查看",
                            isolated
                                ? "退出隔离，恢复 Scene 视图原来的可见性"
                                : "在 Scene 视图里临时只显示这张贴图所在的最上级分组（模型根下一级，如衣服目录），选中框住并打开检查器；原本关闭的分组会临时启用并在退出时还原");
                        if (GUILayout.Button(isoLabel, EditorStyles.miniButton, GUILayout.Width(72f), GUILayout.Height(22f)))
                        {
                            ToggleSceneIsolation(isoTargets);
                        }
                    }
                }

                // 参数一变立刻重绘，保证「现在 → 改后 → 省」实时刷新
                if (oldSize != s.TargetSize || oldComp != s.TargetComp || oldCrunch != s.TargetCrunch || oldQuality != s.TargetQuality)
                {
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                }
            }
        }

        /// <summary>统计"未压缩"的贴图：张数、当前显存、压成 DXT 后的显存。</summary>
        /// <summary>这张图能不能做 DXT 块压缩：宽高都要 ≥4 且是 4 的倍数（否则 Unity 会回落 RGBA32）。</summary>
        /// <summary>单通道格式判断：R8/A8/R16 这类本身已是最优，不该算"未压缩"。</summary>
        private static bool IsSingleChannelFormat(string fmt)
        {
            if (string.IsNullOrEmpty(fmt)) return false;
            return fmt.StartsWith("R8", System.StringComparison.OrdinalIgnoreCase)
                || fmt.StartsWith("A8", System.StringComparison.OrdinalIgnoreCase)
                || fmt.StartsWith("R16", System.StringComparison.OrdinalIgnoreCase)
                || fmt.StartsWith("RHalf", System.StringComparison.OrdinalIgnoreCase)
                || fmt.StartsWith("AHalf", System.StringComparison.OrdinalIgnoreCase);
        }
        private static bool CanCompress(TexSlot s)
        {
            // 单通道格式（R8/A8/R16 等）本身已是最优：1 字节/像素，转 DXT 反而更大
            if (IsSingleChannelFormat(s.Format)) return false;

            return s.Width >= 4 && s.Height >= 4 && (s.Width % 4 == 0) && (s.Height % 4 == 0);
        }

        /// <summary>统计"未压缩且压得动"的贴图；skipped = 压不动的张数（非 4 倍数或过小）。</summary>
        /// <summary>Assets 内的资源才可写（Packages 里的只读，改了也存不回去）。</summary>
        /// <summary>取当前格式的每像素字节数（压缩格式按块折算）。</summary>
        private static float BytesPerPixelOf(Texture2D t2)
        {
            if (t2 == null) return 4f;
            GraphicsFormat gf = t2.graphicsFormat;
            if (gf == GraphicsFormat.None) return 4f;
            int bw = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockWidth(gf));
            int bh = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockHeight(gf));
            float bs = (int)GraphicsFormatUtility.GetBlockSize(gf);
            return bs / (bw * (float)bh);
        }

        /// <summary>按实际格式与 mip 链算显存（这是"实测"，不是估算）。</summary>
        private static long ActualVram(Texture2D t2, bool mipmap)
        {
            if (t2 == null) return 0;
            int w = t2.width;
            int h = t2.height;
            int mips = mipmap ? Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, Mathf.Max(w, h)), 2f)) + 1 : 1;
            float bpp = BytesPerPixelOf(t2);
            long sum = 0;
            for (int i = 0; i < mips; i++)
            {
                int ww = Mathf.Max(1, w >> i);
                int hh = Mathf.Max(1, h >> i);
                sum += (long)(((ww + 3) / 4) * ((hh + 3) / 4) * (bpp * 16f));
            }
            return sum;
        }

        /// <summary>自检闭环：备份 → 改尺寸+压缩+Crunch → 回读实测 → 还原 → 再回读。</summary>
        internal static string SelfTestApply()
        {
            TexSlot pick = null;
            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];
                if (!IsWritable(s.AssetPath)) continue;
                if (s.Width < 256 || s.Height < 256) continue;
                if (s.Width % 4 != 0 || s.Height % 4 != 0) continue;
                pick = s;
                break;
            }
            if (pick == null) return "自检失败：没有可用贴图（需 Assets 内、≥256、4 的倍数）";

            string path = pick.AssetPath;
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return "自检失败：拿不到 importer " + path;

            int bMax = ti.maxTextureSize;
            TextureImporterCompression bComp = ti.textureCompression;
            bool bCrunch = ti.crunchedCompression;
            int bQ = ti.compressionQuality;
            bool bMip = ti.mipmapEnabled;

            Texture2D before = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (before == null) return "自检失败：加载不到贴图 " + path;

            string bFmt = before.format.ToString();
            long bVram = ActualVram(before, bMip);
            int newSize = Mathf.Max(64, bMax / 2);

            // 预测：按当前格式的 bpp + 新尺寸
            float bpp = BytesPerPixelOf(before);
            long predicted = VramAtSizeWithBpp(pick, Mathf.Min(before.width, newSize), Mathf.Min(before.height, newSize), bpp);

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("自检[应用] ").Append(path).Append("\n");
            sb.Append(string.Format("  之前：{0}x{1} {2}  显存 {3}  maxSize={4} comp={5} crunch={6} q={7}\n",
                before.width, before.height, bFmt, Mb(bVram), bMax, bComp, bCrunch, bQ));
            sb.Append(string.Format("  预测：maxSize={0} → {1}\n", newSize, Mb(predicted)));

            bool restored = false;
            try
            {
                ti.maxTextureSize = newSize;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.crunchedCompression = true;
                ti.compressionQuality = 100;
                ti.SaveAndReimport();

                Texture2D applied = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (applied == null)
                {
                    sb.Append("  应用后：加载失败\n");
                }
                else
                {
                    long aVram = ActualVram(applied, ti.mipmapEnabled);
                    double err = predicted > 0 ? (aVram - predicted) * 100.0 / predicted : 0.0;
                    sb.Append(string.Format("  应用后：{0}x{1} {2}  显存 {3}（预测 {4}，误差 {5:F1}%）crunch={6} q={7}\n",
                        applied.width, applied.height, applied.format, Mb(aVram), Mb(predicted), err,
                        ti.crunchedCompression, ti.compressionQuality));
                }
            }
            finally
            {
                ti.maxTextureSize = bMax;
                ti.textureCompression = bComp;
                ti.crunchedCompression = bCrunch;
                ti.compressionQuality = bQ;
                ti.SaveAndReimport();
                restored = true;
            }

            Texture2D after = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (after != null)
            {
                long rVram = ActualVram(after, ti.mipmapEnabled);
                sb.Append(string.Format("  还原后：{0}x{1} {2}  显存 {3}  maxSize={4} comp={5} crunch={6} q={7}  还原={8}\n",
                    after.width, after.height, after.format, Mb(rVram), ti.maxTextureSize, ti.textureCompression,
                    ti.crunchedCompression, ti.compressionQuality,
                    (rVram == bVram && after.format.ToString() == bFmt) ? "成功" : "不一致！"));
            }
            else
            {
                sb.Append("  还原后：加载失败\n");
            }

            sb.Append("  restored=").Append(restored);
            return sb.ToString();
        }
        private static bool IsWritable(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath) && assetPath.StartsWith("Assets/");
        }

        private static void UncompressedStats(out int count, out long now, out long after, out int skippedSize, out int skippedPkg)
        {
            count = 0; now = 0; after = 0; skippedSize = 0; skippedPkg = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];
                if (!s.IsUncompressed && !CanCrunchFormat(s)) { skippedSize++; continue; }   // BC5/BC7 等不支持 Crunch
                if (!s.IsUncompressed && s.CurrentCrunch) continue;
                if (!IsWritable(s.AssetPath)) { skippedPkg++; continue; }
                if (!CanCompress(s)) { skippedSize++; continue; }
                count++;
                now += s.VramBytes;
                after += VramAtSizeWithBpp(s, s.Width, s.Height, s.HasAlpha ? 1f : 0.5f);
            }
        }

        /// <summary>按指定尺寸与每像素字节数算显存（4x4 块对齐 + mip 链）。</summary>
        private static long VramAtSizeWithBpp(TexSlot s, int w, int h, float bpp)
        {
            int mips = Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, Mathf.Max(w, h)), 2f)) + 1;
            if (!string.IsNullOrEmpty(s.AssetPath))
            {
                TextureImporter ti = AssetImporter.GetAtPath(s.AssetPath) as TextureImporter;
                if (ti != null && !ti.mipmapEnabled) mips = 1;
            }

            long sum = 0;
            for (int i = 0; i < mips; i++)
            {
                int ww = Mathf.Max(1, w >> i);
                int hh = Mathf.Max(1, h >> i);
                sum += (long)(((ww + 3) / 4) * ((hh + 3) / 4) * (bpp * 16f));
            }
            return sum;
        }

        /// <summary>一键把"未压缩"的贴图压成正常质量（分辨率、mip、Crunch 都不动）。</summary>
        /// <summary>Crunch 只支持 DXT1/DXT5；BC5/BC7/RGBA32 等设了也会被 Unity 忽略。</summary>
        private static bool CanCrunchFormat(TexSlot s)
        {
            if (s.IsUncompressed) return true;   // 未压缩的会先转成 DXT，再 Crunch
            string f = s.Format ?? string.Empty;
            // Crunch 支持 DXT1/DXT5（即 BC1/BC3）及其别名；BC5/BC6/BC7 不支持
            return f.IndexOf("DXT", System.StringComparison.OrdinalIgnoreCase) >= 0
                || f.IndexOf("BC1", System.StringComparison.OrdinalIgnoreCase) >= 0
                || f.IndexOf("BC2", System.StringComparison.OrdinalIgnoreCase) >= 0
                || f.IndexOf("BC3", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
        private static void CompressUncompressed()
        {
            List<TexSlot> targets = new List<TexSlot>();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (IsWritable(_slots[i].AssetPath) && CanCompress(_slots[i])
                    && (_slots[i].IsUncompressed || CanCrunchFormat(_slots[i]))
                    && (_slots[i].IsUncompressed || !_slots[i].CurrentCrunch)) targets.Add(_slots[i]);
            }
            if (targets.Count == 0) return;

            int uc; long un, ua; int skippedCount; int skippedPkgCount;
            UncompressedStats(out uc, out un, out ua, out skippedCount, out skippedPkgCount);

            bool ok = EditorUtility.DisplayDialog("yuwanovo · 一键压缩",
                string.Format("将处理 {0} 张贴图：\n\n· 未压缩的 → 压成 DXT1/DXT5（显存下降）+ 开 Crunch（包体再降）\n· 已压缩但没开 Crunch 的 → 只补 Crunch（显存不变，包体下降）\n· 分辨率不变（不缩尺寸），mip 设置保持原样\n· 现在 {1} → 压后约 {2}，预计省 {3}\n· 尺寸非 4 倍数/过小、或 Packages 里只读的图会自动跳过\n\n原 .meta 会备份到 Library/Yuwanovo/Backups，可一键还原。",
                    targets.Count, Mb(un), Mb(ua), Mb(un - ua)),
                "压缩", "取消");
            if (!ok) return;

            string stamp = System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string dir = Path.Combine(ProjectRootPath, Path.Combine("Library/Yuwanovo/Backups", stamp));
            Directory.CreateDirectory(dir);

            var manifest = new ImportBackupManifest();
            manifest.created = stamp;

            int done = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                TexSlot s = targets[i];
                string path = AssetDatabase.GUIDToAssetPath(s.Guid);
                if (string.IsNullOrEmpty(path)) continue;

                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                string metaSrc = Path.Combine(ProjectRootPath, path + ".meta");
                if (!File.Exists(metaSrc)) continue;
                File.Copy(metaSrc, Path.Combine(dir, s.Guid + ".meta"), true);

                var entry = new ImportBackupEntry();
                entry.guid = s.Guid;
                entry.path = path;
                entry.maxSize = ti.maxTextureSize;
                entry.compression = (int)ti.textureCompression;
                entry.crunch = ti.crunchedCompression;
                entry.quality = ti.compressionQuality;
                manifest.entries.Add(entry);

                string fmtBefore = s.Format;
                if (!s.IsUncompressed)
                {
                    ti.crunchedCompression = true;       // 已压缩：只补 Crunch（压包体，显存不变）
                    ti.compressionQuality = 100;
                }
                else
                {
                    ti.textureCompression = TextureImporterCompression.Compressed;   // 显存：落到 DXT1/DXT5
                    ti.crunchedCompression = true;                                    // 包体：再压一道 Crunch
                    ti.compressionQuality = 100;
                }
                ti.SaveAndReimport();

                // 诊断：验证压缩是否真的生效
                Texture2D chk = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (chk != null && !GraphicsFormatUtility.IsCompressedFormat(chk.graphicsFormat))
                {
                    Debug.LogWarning("yuwanovo: 压缩未生效 → " + s.Tex.name + "  路径=" + path + "  格式=" + chk.graphicsFormat + "  TextureType=" + ti.textureType + "  平台覆盖=" + (ti.GetPlatformTextureSettings("Standalone").overridden));
                }
                done++;
            }

            File.WriteAllText(Path.Combine(dir, "manifest.json"), JsonUtility.ToJson(manifest, true));
            YuwanovoSettings.LastBackupDir = dir;

            Debug.Log(string.Format("yuwanovo: 一键压缩完成 {0} 张（分辨率未改）；备份 {1}", done, dir));
            Rescan();

            int ucAfter; long unAfter, uaAfter; int skipAfter; int skipPkgAfter;
            UncompressedStats(out ucAfter, out unAfter, out uaAfter, out skipAfter, out skipPkgAfter);

            EditorUtility.DisplayDialog("yuwanovo · 一键压缩完成",
                string.Format("已压缩 {0} 张（分辨率未改）。\n\n还剩可压缩：{1} 张\n尺寸不可压：{2} 张　Packages 内只读：{3} 张\n\n备份在 Library/Yuwanovo/Backups/{4}，可随时还原。",
                    done, ucAfter, skipAfter, skipPkgAfter, stamp),
                "好");
        }
        /// <summary>把选中的、当前已压缩的贴图改回「不压缩」，恢复画质。</summary>
        internal static string RestoreToUncompressed()
        {
            List<TexSlot> targets = new List<TexSlot>();
            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];
                if (!_selected.Contains(s.Guid)) continue;
                if (s.IsUncompressed) continue;
                if (!IsWritable(s.AssetPath)) continue;
                targets.Add(s);
            }
            if (targets.Count == 0) return "没有可还原的贴图（选中的都已经是不压缩）";

            bool ok = EditorUtility.DisplayDialog("yuwanovo · 还原图像",
                string.Format("将把 {0} 张贴图改回「不压缩」，画质恢复到最初。\n\n代价：显存会变成现在的 2~8 倍。\n\n原 .meta 会先备份，可撤销。", targets.Count),
                "还原", "取消");
            if (!ok) return "已取消";

            string stamp = System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string dir = Path.Combine(ProjectRootPath, Path.Combine("Library/Yuwanovo/Backups", stamp));
            Directory.CreateDirectory(dir);

            var manifest = new ImportBackupManifest();
            manifest.created = stamp;

            int done = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                TexSlot s = targets[i];
                string path = AssetDatabase.GUIDToAssetPath(s.Guid);
                if (string.IsNullOrEmpty(path)) continue;

                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                string metaSrc = Path.Combine(ProjectRootPath, path + ".meta");
                if (!File.Exists(metaSrc)) continue;
                File.Copy(metaSrc, Path.Combine(dir, s.Guid + ".meta"), true);

                var entry = new ImportBackupEntry();
                entry.guid = s.Guid;
                entry.path = path;
                entry.maxSize = ti.maxTextureSize;
                entry.compression = (int)ti.textureCompression;
                entry.crunch = ti.crunchedCompression;
                entry.quality = ti.compressionQuality;
                manifest.entries.Add(entry);

                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
                done++;
            }

            File.WriteAllText(Path.Combine(dir, "manifest.json"), JsonUtility.ToJson(manifest, true));
            YuwanovoSettings.LastBackupDir = dir;

            Rescan();
            _selected.Clear();   // 处理完就取消勾选
            return string.Format("已还原 {0} 张贴图（改回不压缩）", done);
        }
        private static void DrawOptimizeFooter()
        {
            int n = 0;
            long now = 0;
            long after = 0;

            for (int i = 0; i < _slots.Count; i++)
            {
                TexSlot s = _slots[i];
                if (!_selected.Contains(s.Guid)) continue;
                n++;
                now += s.VramBytes;
                after += EstimateVramAtSize(s, s.TargetSize);
            }

            // 框一：手动逐张（按上表的尺寸/压缩设置）
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("手动优化（按上表逐张设置）", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(string.Format("已选 {0} 张：{1} → {2}（省 {3}）", n, Mb(now), Mb(after),
                            Mb(now > after ? now - after : 0)), EditorStyles.miniBoldLabel);

                    GUILayout.FlexibleSpace();

                    using (new EditorGUI.DisabledScope(n == 0))
                    {
                        if (GUILayout.Button("应用（" + n + " 张）", GUILayout.Width(96f), GUILayout.Height(20f)))
                        {
                            ApplyOptimization(true);
                        }
                    }
                    // 还原图像：把选中的压缩贴图改回不压缩（画质恢复最初）
                    bool anyCompressedSelected = false;
                    for (int i = 0; i < _slots.Count; i++)
                    {
                        TexSlot s2 = _slots[i];
                        if (_selected.Contains(s2.Guid) && !s2.IsUncompressed && IsWritable(s2.AssetPath)) { anyCompressedSelected = true; break; }
                    }

                    using (new EditorGUI.DisabledScope(!anyCompressedSelected))
                    {
                        if (GUILayout.Button(new GUIContent("还原图像", "把选中的压缩贴图改回不压缩，画质恢复最初（显存会变大）"),
                                GUILayout.Width(84f), GUILayout.Height(20f)))
                        {
                            Debug.Log("yuwanovo: " + RestoreToUncompressed());
                        }
                    }

                    string last = YuwanovoSettings.LastBackupDir;
                    using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(last) || !Directory.Exists(last)))
                    {
                        if (GUILayout.Button("撤销上次修改", GUILayout.Width(92f), GUILayout.Height(20f)))
                        {
                            RestoreLastImport();
                        }
                    }
                }
            }

            EditorGUILayout.Space(4f);

            // 框二：一键压缩（独立的框，只处理未压缩贴图，保持分辨率）
            int uc; int skipSize; int skipPkg;
            long un, ua;
            UncompressedStats(out uc, out un, out ua, out skipSize, out skipPkg);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("一键压缩（保持分辨率 · 只处理未压缩贴图）", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (uc > 0)
                    {
                        string ucText = string.Format("{0} 张 · 现在 {1} → 压后 {2}（省 {3}）", uc, Mb(un), Mb(ua), Mb(un - ua));
                        if (skipSize > 0) ucText += string.Format("；另有 {0} 张跳过（尺寸不符或格式不支持 Crunch）", skipSize);
                        if (skipPkg > 0) ucText += string.Format("；{0} 张在 Packages 内（只读）", skipPkg);
                        GUILayout.Label(ucText, EditorStyles.miniBoldLabel);
                    }
                    else
                    {
                        string emptyText = "暂无贴图可一键压缩";
                        if (skipSize > 0) emptyText += string.Format("（{0} 张尺寸不符或格式不支持 Crunch", skipSize);
                        if (skipPkg > 0) emptyText += string.Format("{0}{1} 张在 Packages 内只读", skipSize > 0 ? "；" : "（", skipPkg);
                        if (skipSize > 0 || skipPkg > 0) emptyText += "，Unity 无法压缩）";
                        GUILayout.Label(emptyText, EditorStyles.miniLabel);
                    }

                    GUILayout.FlexibleSpace();

                    using (new EditorGUI.DisabledScope(uc == 0))
                    {
                        if (GUILayout.Button(uc > 0 ? ("一键压缩（" + uc + " 张）") : "一键压缩",
                                GUILayout.Width(132f), GUILayout.Height(20f)))
                        {
                            CompressUncompressed();
                        }
                    }
                }

            EditorGUILayout.LabelField("未压缩的压成 DXT1/DXT5（省显存），已压缩的补 Crunch（省包体）；尺寸与 mip 都不动，不会变糊。",
                EditorStyles.miniLabel);
            }
        }

        private static void ToggleSelection(TexSlot s)
        {
            if (s == null || string.IsNullOrEmpty(s.Guid)) return;
            if (!_selected.Remove(s.Guid)) _selected.Add(s.Guid);
        }

        private static void SelectAllSlots()
        {
            _selected.Clear();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!string.IsNullOrEmpty(_slots[i].Guid)) _selected.Add(_slots[i].Guid);
            }
        }


        /// <summary>按真实格式块大小 + mip 链，算 Max Size 降到目标值后的显存。</summary>
        /// <summary>目标压缩档位 → 每像素字节数（PC 平台）。</summary>
        private static float TargetBytesPerPixel(TexSlot s)
        {
            switch (s.TargetComp)
            {
                case TextureImporterCompression.Uncompressed: return 4f;    // RGBA32
                case TextureImporterCompression.CompressedHQ: return 1f;    // BC7
                case TextureImporterCompression.CompressedLQ: return 0.5f;  // DXT1
                default: return s.HasAlpha ? 1f : 0.5f;                      // DXT5 / DXT1
            }
        }

        /// <summary>按目标尺寸 + 目标压缩档位估算显存（4x4 块对齐 + mip 链）。</summary>
        private static long EstimateVramAtSize(TexSlot s, int maxSize)
        {
            Texture2D t2 = s.Tex as Texture2D;
            if (t2 == null) return s.VramBytes;

            int w = Mathf.Min(s.Width, maxSize);
            int h = Mathf.Min(s.Height, maxSize);

            // 尺寸和档位都没变 → 直接用实测值
            if (w == s.Width && h == s.Height && (s.KeepCompression || s.TargetComp == s.CurrentComp)) return s.VramBytes;

            int mips = s.MipEnabled ? Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, Mathf.Max(w, h)), 2f)) + 1 : 1;

            float bpp;
            if (s.KeepCompression)
            {
                // 保持原格式：用当前格式的块大小折算每像素字节
                GraphicsFormat gf = t2.graphicsFormat;
                if (gf == GraphicsFormat.None) return s.VramBytes;
                int bw0 = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockWidth(gf));
                int bh0 = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockHeight(gf));
                float blockBytes0 = (int)GraphicsFormatUtility.GetBlockSize(gf);
                bpp = blockBytes0 / (bw0 * (float)bh0);
            }
            else
            {
                bpp = TargetBytesPerPixel(s);
            }
            long sum = 0;
            for (int i = 0; i < mips; i++)
            {
                int ww = Mathf.Max(1, w >> i);
                int hh = Mathf.Max(1, h >> i);
                long blocksX = (ww + 3) / 4;
                long blocksY = (hh + 3) / 4;
                sum += (long)(blocksX * blocksY * (bpp * 16f));
            }
            return sum;
        }

        private static void ApplyOptimization(bool askConfirm)
        {
            List<TexSlot> targets = new List<TexSlot>();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_selected.Contains(_slots[i].Guid)) targets.Add(_slots[i]);
            }
            if (targets.Count == 0) return;

            // 应用前的基线（实测显存 + 预估）
            long beforeTotal = 0;
            long predictedTotal = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                beforeTotal += targets[i].VramBytes;
                predictedTotal += EstimateVramAtSize(targets[i], targets[i].TargetSize);
            }

            if (askConfirm)
            {
                bool ok = EditorUtility.DisplayDialog("yuwanovo · 优化",
                    string.Format("将对 {0} 张贴图应用：每张按它自己的「最大尺寸 / 压缩 / Crunch / 质量」设置。\n\n显存：{1} → 预计 {2}（省 {3}）\n\n原 .meta 会先备份，可一键还原。",
                        targets.Count, Mb(beforeTotal), Mb(predictedTotal),
                        Mb(beforeTotal > predictedTotal ? beforeTotal - predictedTotal : 0)),
                    "应用", "取消");
                if (!ok) return;
            }

            string stamp = System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string dir = Path.Combine(ProjectRootPath, Path.Combine("Library/Yuwanovo/Backups", stamp));
            Directory.CreateDirectory(dir);

            var manifest = new ImportBackupManifest();
            manifest.created = stamp;

            int done = 0;
            List<string> failed = new List<string>();

            for (int i = 0; i < targets.Count; i++)
            {
                TexSlot s = targets[i];
                string path = AssetDatabase.GUIDToAssetPath(s.Guid);
                if (string.IsNullOrEmpty(path)) { failed.Add(s.Tex.name + "：找不到资源路径"); continue; }

                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) { failed.Add(s.Tex.name + "：拿不到导入设置"); continue; }

                string metaSrc = Path.Combine(ProjectRootPath, path + ".meta");
                if (!File.Exists(metaSrc)) { failed.Add(s.Tex.name + "：没有 .meta（包内只读？）"); continue; }

                try
                {
                    File.Copy(metaSrc, Path.Combine(dir, s.Guid + ".meta"), true);

                    var entry = new ImportBackupEntry();
                    entry.guid = s.Guid;
                    entry.path = path;
                    entry.maxSize = ti.maxTextureSize;
                    entry.compression = (int)ti.textureCompression;
                    entry.crunch = ti.crunchedCompression;
                    entry.quality = ti.compressionQuality;
                    manifest.entries.Add(entry);

                    ti.maxTextureSize = s.TargetSize;
                    if (!s.KeepCompression)
                    {
                        ti.textureCompression = s.TargetComp;
                        ti.crunchedCompression = s.TargetCrunch;
                        ti.compressionQuality = s.TargetQuality;
                    }
                    ti.SaveAndReimport();

                    done++;
                }
                catch (System.Exception ex)
                {
                    failed.Add(s.Tex.name + "：" + ex.Message);
                }
            }

            File.WriteAllText(Path.Combine(dir, "manifest.json"), JsonUtility.ToJson(manifest, true));
            if (manifest.entries.Count > 0) YuwanovoSettings.LastBackupDir = dir;

            // 应用后重扫，读回实测值
            Rescan();

            long actualTotal = 0;
            int measured = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                TexSlot f = FindSlotByGuid(targets[i].Guid);
                if (f == null) continue;
                actualTotal += f.VramBytes;
                measured++;
            }

            _selected.Clear();   // 应用完取消勾选，避免下次叠加

            Debug.Log(string.Format("yuwanovo: 已优化 {0} 张；显存 {1} → {2}；备份 {3}", done, Mb(beforeTotal), Mb(actualTotal), dir));

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendFormat("已处理 {0} 张（成功 {1}，失败 {2}）\n\n", targets.Count, done, failed.Count);
            if (measured > 0)
            {
                long savedMe = beforeTotal > actualTotal ? beforeTotal - actualTotal : 0;
                long savedPre = beforeTotal > predictedTotal ? beforeTotal - predictedTotal : 0;
                sb.AppendFormat("显存：{0} → {1}\n实测省：{2}\n预估省：{3}\n\n", Mb(beforeTotal), Mb(actualTotal), Mb(savedMe), Mb(savedPre));
            }
            sb.AppendFormat("备份：Library/Yuwanovo/Backups/{0}\n（可点「撤销上次修改」回滚）", stamp);

            if (failed.Count > 0)
            {
                sb.Append("\n\n失败清单：\n");
                int show = Mathf.Min(failed.Count, 6);
                for (int i = 0; i < show; i++) sb.Append("· ").Append(failed[i]).Append("\n");
                if (failed.Count > show) sb.Append("· …还有 ").Append(failed.Count - show).Append(" 张");
            }

            EditorUtility.DisplayDialog("yuwanovo · 优化完成", sb.ToString(), "好");
        }

        private static TexSlot FindSlotByGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Guid == guid) return _slots[i];
            }
            return null;
        }


        private static void RestoreLastImport()
        {
            string dir = YuwanovoSettings.LastBackupDir;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                Debug.LogWarning("yuwanovo: 没有可还原的备份");
                return;
            }

            string manifestPath = Path.Combine(dir, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("yuwanovo: 备份里缺少 manifest.json");
                return;
            }

            ImportBackupManifest manifest = JsonUtility.FromJson<ImportBackupManifest>(File.ReadAllText(manifestPath));
            if (manifest == null || manifest.entries == null) return;

            int restored = 0;
            for (int i = 0; i < manifest.entries.Count; i++)
            {
                ImportBackupEntry e = manifest.entries[i];
                string metaBackup = Path.Combine(dir, e.guid + ".meta");
                string metaTarget = Path.Combine(ProjectRootPath, e.path + ".meta");
                if (!File.Exists(metaBackup)) continue;

                File.Copy(metaBackup, metaTarget, true);
                AssetDatabase.ImportAsset(e.path, ImportAssetOptions.ForceUpdate);
                restored++;
            }

            AssetDatabase.Refresh();
            Debug.Log("yuwanovo: 已还原 " + restored + " 张贴图的导入设置（备份 " + manifest.created + "）");
            Rescan();
        }

        // ---------------- 贴图列表 ----------------

        private void DrawTable()
        {
            // 视图切换：全部贴图 / 按对象分组
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int picked = GUILayout.Toolbar(_viewMode, new[] { "全部贴图", "按对象分组" },
                    EditorStyles.toolbarButton, GUILayout.Width(190f), GUILayout.Height(18f));
                if (picked != _viewMode)
                {
                    _viewMode = picked;
                    YuwanovoSettings.ViewMode = _viewMode;
                    _scroll = Vector2.zero;
                }

                // 分组层级固定为第 2 层（叶子对象 → 第 2 层祖先，例如 衣服/配件1|配件2|配件3 会并到 衣服）

                // 排序方式
                if (_viewMode == 1)
                {
                    GUILayout.Space(6f);
                    string[] sortOpts = { "排序：原版目录", "排序：字母（英文优先）", "排序：中文优先", "排序：占用大小" };
                    int pickedSort = EditorGUILayout.Popup(_sortMode, sortOpts, EditorStyles.toolbarPopup, GUILayout.Width(170f));
                    if (pickedSort != _sortMode)
                    {
                        _sortMode = pickedSort;
                        YuwanovoSettings.SortMode = _sortMode;
                        SortGroups();
                        _scroll = Vector2.zero;
                    }
                }

                GUILayout.FlexibleSpace();

                if (_viewMode != 0)
                {
                    string lv = _groupDepth < 0 ? "叶子对象" : ("第 " + (_groupDepth + 1) + " 层");
                    GUILayout.Label("按「" + lv + "」累计（共享贴图重复计入；排除项不计入）· 全局总量见上方", EditorStyles.miniLabel);
                }
            }

            if (_viewMode == 0) DrawFlatTable();
            else DrawGroupedTable();

            FlushPendingExclusion();
        }

        private static void FlushPendingExclusion()
        {
            if (_pendingClear)
            {
                _pendingClear = false;
                _excludedOrder.Clear();
                _excludedSet.Clear();
                SaveExcluded();
                ApplyExclusions();
                return;
            }

            if (!string.IsNullOrEmpty(_pendingRemoveGuid))
            {
                string guid = _pendingRemoveGuid;
                _pendingRemoveGuid = null;
                RemoveExclusion(guid);
                ApplyExclusions();
                return;
            }

            if (_pendingToggle != null)
            {
                TexSlot slot = _pendingToggle;
                _pendingToggle = null;
                ToggleExclusion(slot);
            }
        }

        private void DrawFlatTable()
        {
            // 表头不猜列宽：用上一帧从真实行里测到的控件坐标来画，任何窗口宽度/滚动条都对齐。
            Rect hdr = GUILayoutUtility.GetRect(0f, 19f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(hdr, new Color(0f, 0f, 0f, 0.18f));
                EditorGUI.DrawRect(new Rect(hdr.x, hdr.yMax - 1f, hdr.width, 1f), new Color(0f, 0f, 0f, 0.35f));

                GUIStyle st = EditorStyles.miniBoldLabel;
                if (_colBoxX > 0f)
                    GUI.Label(new Rect(_colBoxX + 8f, hdr.y, _colVramX - _colBoxX - 16f, hdr.height),
                        "贴图（" + _slots.Count + "）　尺寸 · 格式 · 引用", st);
                if (_colVramX > 0f)
                    GUI.Label(new Rect(_colVramX, hdr.y, 118f, hdr.height), "显存 / 未压缩", st);
                if (_colBtn1X > 0f)
                    GUI.Label(new Rect(_colBtn1X, hdr.y, 64f, hdr.height), "资源", st);
                if (_colBtn2X > 0f)
                    GUI.Label(new Rect(_colBtn2X, hdr.y, 64f, hdr.height), "物体", st);
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < _slots.Count; i++)
            {
                DrawRow(_slots[i], i);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawGroupedTable()
        {
            if (_groups.Count == 0)
            {
                EditorGUILayout.HelpBox("没有可分组的数据。", MessageType.None);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawExclusionStrip();
            for (int i = 0; i < _groups.Count; i++)
            {
                DrawGroupRow(_groups[i], i);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawGroupRow(ObjGroup g, int index)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
bool open = _openGroups.Contains(index);
                    if (GUILayout.Button((open ? "▾" : "▸"), EditorStyles.miniButton, GUILayout.Width(20f), GUILayout.Height(18f)))
                    {
                        if (open) _openGroups.Remove(index);
                        else _openGroups.Add(index);
                    }

                    GUILayout.Label(new GUIContent(g.Go != null ? g.Go.name : "(已丢失)", g.Path),
                        EditorStyles.boldLabel, GUILayout.MinWidth(120f));

                    GUILayout.FlexibleSpace();

                    GUILayout.Label(g.Slots.Count + " 张", EditorStyles.miniLabel, GUILayout.Width(48f));
                    GUILayout.Label(Mb(g.Vram), EditorStyles.boldLabel, GUILayout.Width(80f));

                    using (new EditorGUI.DisabledScope(g.Go == null))
                    {
                        if (GUILayout.Button(new GUIContent("定位物体", "选中并框住这个对象"),
                                EditorStyles.miniButton, GUILayout.Width(66f), GUILayout.Height(18f)))
                        {
                            FocusObjects(new List<GameObject> { g.Go });
                        }
                    }
                }

                if (!string.IsNullOrEmpty(g.Path))
                {
                    GUILayout.Label(g.Path, EditorStyles.miniLabel);
                }

                if (_openGroups.Contains(index))
                {
                    for (int t = 0; t < g.Slots.Count; t++)
                    {
                        TexSlot s = g.Slots[t];
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Space(10f);

                            Texture icon = AssetPreview.GetMiniThumbnail(s.Tex);
                            if (icon != null) GUILayout.Label(icon, GUILayout.Width(20f), GUILayout.Height(20f));

                            GUILayout.Label(s.Tex.name, EditorStyles.miniLabel, GUILayout.MinWidth(110f));
                            GUILayout.FlexibleSpace();
                            GUILayout.Label(s.Width + "×" + s.Height + " · " + s.Format, EditorStyles.miniLabel, GUILayout.Width(150f));
                            GUILayout.Label(Mb(s.VramBytes), EditorStyles.miniLabel, GUILayout.Width(70f));

                            if (GUILayout.Button("定位贴图", EditorStyles.miniButton, GUILayout.Width(60f), GUILayout.Height(16f)))
                            {
                                EditorGUIUtility.PingObject(s.Tex);
                            }

                            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(s.Guid)))
                            {
                                if (GUILayout.Button(new GUIContent("排除", "不计入分组合计"), EditorStyles.miniButton,
                                        GUILayout.Width(46f), GUILayout.Height(16f)))
                                {
                                    _pendingToggle = s;
                                }
                            }
                        }
                    }
                }
            }
        }

        private void DrawRow(TexSlot s, int index)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
Texture icon = AssetPreview.GetMiniThumbnail(s.Tex);
                    if (icon != null)
                    {
                        GUILayout.Label(icon, GUILayout.Width(40f), GUILayout.Height(40f));
                    }

                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label(s.Tex.name, EditorStyles.boldLabel);
                        GUILayout.Label(string.Format("{0}×{1} · {2} · 引用 {3} 处",
                            s.Width, s.Height, s.Format, s.Usages.Count), EditorStyles.miniLabel);
                    }
                    if (index == 0 && Event.current.type == EventType.Repaint) _colNameX = GUILayoutUtility.GetLastRect().x;

                    GUILayout.FlexibleSpace();

                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(120f)))
                    {
                        GUILayout.Label(Mb(s.VramBytes), EditorStyles.boldLabel);
                        GUILayout.Label("未压缩 " + Mb(s.UncompressedBytes), EditorStyles.miniLabel);
                    }
                    if (index == 0 && Event.current.type == EventType.Repaint) _colVramX = GUILayoutUtility.GetLastRect().x;

                    if (GUILayout.Button(new GUIContent("定位贴图", "在项目里高亮这张贴图资源"),
                            EditorStyles.miniButton, GUILayout.Width(66f), GUILayout.Height(18f)))
                    {
                        EditorGUIUtility.PingObject(s.Tex);
                    }
                    if (index == 0 && Event.current.type == EventType.Repaint) _colBtn1X = GUILayoutUtility.GetLastRect().x;

                    List<GameObject> targets = s.Targets();
                    string tip = targets.Count == 0
                        ? "没有可定位的场景对象（资源不在场景里）"
                        : string.Format("选中并框住使用它的 {0} 个对象", targets.Count);

                    using (new EditorGUI.DisabledScope(targets.Count == 0))
                    {
                        if (GUILayout.Button(new GUIContent("定位物体", tip),
                                EditorStyles.miniButton, GUILayout.Width(66f), GUILayout.Height(18f)))
                        {
                            FocusObjects(targets);
                        }
                    }
                    if (index == 0 && Event.current.type == EventType.Repaint) _colBtn2X = GUILayoutUtility.GetLastRect().x;
                }

                float share = _totalVram > 0 ? (float)((double)s.VramBytes / _totalVram) : 0f;
                Rect bar = GUILayoutUtility.GetRect(10f, 15f, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(bar, CBarBack);
                    if (share > 0f)
                    {
                        Rect fill = new Rect(bar.x, bar.y, Mathf.Max(2f, bar.width * share), bar.height);
                        EditorGUI.DrawRect(fill, ColorFor(s.VramBytes));
                    }
                }
                GUI.Label(new Rect(bar.x + 6f, bar.y - 1f, bar.width - 12f, bar.height),
                    string.Format("占总量 {0:F1}%", share * 100f), EditorStyles.miniLabel);

                if (!string.IsNullOrEmpty(s.AssetPath))
                {
                    GUILayout.Label(s.AssetPath, EditorStyles.miniLabel);
                }
                else
                {
                    GUILayout.Label("（无资源路径：内置或运行时生成）", EditorStyles.miniLabel);
                }

                bool open = _openRows.Contains(index);
                if (GUILayout.Button((open ? "▾ " : "▸ ") + "引用明细（" + s.Usages.Count + "）",
                        EditorStyles.miniLabel, GUILayout.Width(150f)))
                {
                    if (open) _openRows.Remove(index);
                    else _openRows.Add(index);
                }

                if (open)
                {
                    for (int u = 0; u < s.Usages.Count; u++)
                    {
                        Usage usage = s.Usages[u];
                        GameObject target = usage.Target;
                        string path = usage.Path;

                        using (new EditorGUILayout.HorizontalScope())
                        {
                            using (new EditorGUI.DisabledScope(target == null))
                            {
                                if (GUILayout.Button(new GUIContent(usage.Label, path),
                                        EditorStyles.miniLabel, GUILayout.ExpandWidth(false)))
                                {
                                    FocusObjects(new List<GameObject> { target });
                                }
                            }

                            if (!string.IsNullOrEmpty(path))
                            {
                                GUILayout.Label(path, EditorStyles.miniLabel);
                            }
                        }
                    }
                }
            }

            // 盒子左边缘（缩略图列的起点），表头第一格也对到这里
            if (index == 0 && Event.current.type == EventType.Repaint)
            {
                _colBoxX = GUILayoutUtility.GetLastRect().x;
            }
        }

        private static Color ColorFor(long bytes)
        {
            if (bytes >= 16L * 1024L * 1024L) return CBarHigh;
            if (bytes >= 4L * 1024L * 1024L) return CBarMid;
            return CBarLow;
        }
    }
}




































