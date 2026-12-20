// yuwanovo —— PhysBone 统计（动骨组件可视化）
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 列出模型里所有 VRCPhysBone：影响骨骼数、碰撞体数、半径；点击可定位。
// 场景视图里会画出骨骼链、影响半径和碰撞体框。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Yuwanovo
{
    internal sealed class PhysBoneStatsModule : IYuwanovoModule
    {
        public string Name { get { return "PhysBone 统计"; } }

        internal sealed class Item
        {
            public Component comp;
            public Transform root;
            public int boneCount;
            public int colliderCount;
            public float radius;
            public bool enabled;
            public string path;
            public string partName;
            public bool expanded;
            public List<Transform> bones = new List<Transform>();
        }

        private readonly List<Item> _items = new List<Item>();
        private GameObject _root;
        private string _label = string.Empty;
        private bool _hasData;
        private Vector2 _scroll;
        private readonly Dictionary<string, bool> _groupOpen = new Dictionary<string, bool>();
        private readonly Dictionary<int, bool> _nodeOpen = new Dictionary<int, bool>();
        private readonly HashSet<Transform> _boneSet = new HashSet<Transform>();
        private readonly HashSet<Transform> _pbSet = new HashSet<Transform>();

        private bool _showAllNodes;
        private int _sortMode;   // 0=名称 1=动骨 2=骨骼 3=碰撞体


        public void Draw()
        {
            if (YuwanovoSession.Root != null && YuwanovoSession.Root != _root)
            {
                Scan(new[] { YuwanovoSession.Root }, YuwanovoSession.Label);
            }


            DrawDropZone();
            DrawToolbar();

            if (!_hasData)
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox("拖一个模型进来，或选中模型点「用当前选中的物体」。\n扫到 PhysBone 后，场景里会画出骨骼链与影响范围。", MessageType.None);
                return;
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("当前模型：" + _label, EditorStyles.boldLabel);

            DrawSummary();
            DrawOptions();

            EditorGUILayout.Space(2f);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawGrouped();
            EditorGUILayout.EndScrollView();

        }

        private void DrawSummary()
        {
            int comps = _items.Count;
            int bones = 0;
            int colliders = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                bones += _items[i].boneCount;
                colliders += _items[i].colliderCount;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Space(4f);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(6f);
                    BigStat("动骨组件", comps.ToString("N0"), GradeColor(comps, 256));
                    GUILayout.Space(18f);
                    BigStat("影响骨骼", bones.ToString("N0"), GradeColor(bones, 400));
                    GUILayout.Space(18f);
                    BigStat("碰撞体", colliders.ToString("N0"), GradeColor(colliders, 32));
                    GUILayout.FlexibleSpace();
                }
            }
        }

        private static void BigStat(string label, string value, Color color)
        {
            using (new EditorGUILayout.VerticalScope())
            {
                GUIStyle val = new GUIStyle(EditorStyles.boldLabel);
                val.fontSize = 18;
                val.normal.textColor = color;
                GUILayout.Label(value, val, GUILayout.Width(80f));

                GUIStyle name = new GUIStyle(EditorStyles.miniLabel);
                name.normal.textColor = new Color(0.62f, 0.65f, 0.70f);
                GUILayout.Label(label, name, GUILayout.Width(80f));
            }
        }

        private static Color GradeColor(int value, int limit)
        {
            float pct = limit > 0 ? (float)value / limit : 0f;
            if (pct >= 1f) return new Color(0.95f, 0.30f, 0.32f);
            if (pct >= 0.7f) return new Color(0.95f, 0.72f, 0.28f);
            return new Color(0.40f, 0.85f, 0.48f);
        }

        private void DrawOptions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {

                _sortMode = GUILayout.Toolbar(_sortMode, new string[] { "名称优先", "动骨优先", "骨骼优先", "碰撞体优先" }, EditorStyles.miniButton, GUILayout.Width(340f));

                if (GUILayout.Button(_showAllNodes ? "完整目录" : "精简目录", EditorStyles.miniButton, GUILayout.Width(80f)))
                {
                    _showAllNodes = !_showAllNodes;
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("定位全部骨骼（慎用）", EditorStyles.miniButton))
                {
                    List<GameObject> gos = new List<GameObject>();
                    for (int i = 0; i < _items.Count; i++)
                    {
                        if (_items[i] != null && _items[i].comp != null) gos.Add(_items[i].comp.gameObject);
                    }
                    Selection.objects = gos.ToArray();
                    if (gos.Count > 0) EditorGUIUtility.PingObject(gos[0]);
                    SceneView.RepaintAll();
                    Debug.Log("yuwanovo: 已选中 " + gos.Count + " 个动骨组件");
                }
            }
        }

        /// <summary>向上找到"部件"层：root 的直接子节点。</summary>
        /// <summary>分组排序用的指标：1=动骨数 2=骨骼数 3=碰撞体数。</summary>
        private static int GroupMetric(List<Item> list, int mode)
        {
            int v = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (mode == 1) v += 1;
                else if (mode == 2) v += list[i].boneCount;
                else if (mode == 3) v += list[i].colliderCount;
            }
            return v;
        }
        private static string PartOf(Transform compTransform, Transform root)
        {
            Transform t = compTransform;
            Transform last = compTransform;
            int guard = 0;
            while (t != null && t != root && guard++ < 64)
            {
                last = t;
                t = t.parent;
            }
            return last != null ? last.name : compTransform.name;
        }

        /// <summary>按部件分组画列表。</summary>
        private void DrawGrouped()
        {
            List<string> order = new List<string>();
            Dictionary<string, List<Item>> groups = new Dictionary<string, List<Item>>();

            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it == null || it.comp == null) continue;

                string key = string.IsNullOrEmpty(it.partName) ? "（未分组）" : it.partName;
                List<Item> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<Item>();
                    groups[key] = list;
                    order.Add(key);
                }
                list.Add(it);
            }

            if (_sortMode == 0)
            {
                order.Sort(StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                order.Sort((a, b) => GroupMetric(groups[b], _sortMode).CompareTo(GroupMetric(groups[a], _sortMode)));
            }

            for (int g = 0; g < order.Count; g++)
            {

                string key = order[g];
                List<Item> list = groups[key];

                int bones = 0;
                int colliders = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    bones += list[i].boneCount;
                    colliders += list[i].colliderCount;
                }

                bool open;
                if (!_groupOpen.TryGetValue(key, out open)) open = false;

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUILayout.VerticalScope(GUILayout.Width(2f), GUILayout.Height(20f)))
                        {
                            GUILayout.FlexibleSpace();
                            Rect barRect = GUILayoutUtility.GetRect(2f, 10f, GUILayout.Width(2f), GUILayout.Height(10f));
                            if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(barRect, GradeColor(bones, 400));
                            GUILayout.FlexibleSpace();
                        }

                        if (GUILayout.Button(open ? "▼" : "▶", EditorStyles.miniButton, GUILayout.Width(20f), GUILayout.Height(20f)))
                        {
                            open = !open;
                            _groupOpen[key] = open;
                        }

                        GUIStyle partStyle = new GUIStyle(EditorStyles.boldLabel);
                        partStyle.fontSize = 13;
                        GUILayout.Label(key, partStyle, GUILayout.Width(200f));

                        GUILayout.Label(list.Count + " 个动骨", EditorStyles.miniLabel, GUILayout.Width(80f));
                        GUILayout.Label(bones.ToString("N0") + " 根骨骼", EditorStyles.miniLabel, GUILayout.Width(90f));
                        GUILayout.Label(colliders + " 碰撞体", EditorStyles.miniLabel, GUILayout.Width(80f));

                        GUILayout.FlexibleSpace();

                        if (GUILayout.Button("定位部件", EditorStyles.miniButton, GUILayout.Width(64f)))
                        {
                            if (list[0].comp == null) return;
                            Transform part = FindPartTransform(list[0].comp.transform, _root != null ? _root.transform : null, key);
                            if (part != null)
                            {
                                Selection.activeGameObject = part.gameObject;
                                EditorGUIUtility.PingObject(part.gameObject);
                                SceneView.RepaintAll();
                            }
                        }
                    }


                    if (open)
                    {
                        if (list.Count == 0 || list[0].comp == null) continue;
                        Transform partRoot = FindPartTransform(list[0].comp.transform, _root != null ? _root.transform : null, key);
                        if (partRoot != null) DrawTree(partRoot, 1);
                        else for (int i = 0; i < list.Count; i++) DrawRow(list[i], i);
                    }
                }
            }
        }

        private static Transform FindPartTransform(Transform compTransform, Transform root, string partName)
        {
            Transform t = compTransform;
            int guard = 0;
            while (t != null && guard++ < 64)
            {
                if (t.name == partName) return t;
                if (root != null && t == root) break;
                t = t.parent;
            }
            return compTransform;
        }

        /// <summary>递归画出整棵层级树（每一层都能展开）。</summary>
        private void DrawTree(Transform t, int depth)
        {
            if (t == null || depth > 24) return;
            if (!HasRelevant(t)) return;

            bool hasChildren = t.childCount > 0;
            bool isPhysBone = HasPhysBone(t);
            bool isBone = false;
            if (!isPhysBone)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].bones.Contains(t)) { isBone = true; break; }
                }
            }

            bool open;
            if (!_nodeOpen.TryGetValue(t.GetInstanceID(), out open)) open = depth <= 2;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(8f + depth * 16f);

                if (hasChildren)
                {

                    if (GUILayout.Button(open ? "▼" : "▶", EditorStyles.miniButton, GUILayout.Width(20f), GUILayout.Height(20f)))
                    {
                        open = !open;
                        _nodeOpen[t.GetInstanceID()] = open;
                    }
                }
                else
                {
                    GUILayout.Space(26f);
                }

                Color prev = GUI.color;
                GUI.color = isPhysBone ? new Color(0.45f, 0.95f, 0.55f)
                    : isBone ? new Color(0.55f, 0.80f, 1f)
                    : new Color(0.78f, 0.80f, 0.84f);

                GUIStyle nameStyle = new GUIStyle(EditorStyles.miniLabel);
                if (isPhysBone) nameStyle.fontStyle = FontStyle.Bold;
                GUILayout.Label(t.name, nameStyle);
                GUI.color = prev;

                if (isPhysBone)
                {
                    Item it = FindItem(t);
                    if (it != null)
                    {
                        GUIStyle info = new GUIStyle(EditorStyles.miniLabel);
                        info.normal.textColor = new Color(0.55f, 0.85f, 0.60f);
                        GUILayout.Label("动骨 · 骨骼 " + it.boneCount + " · 碰撞体 " + it.colliderCount + " · 半径 " + it.radius.ToString("F2"), info, GUILayout.Width(280f));
                    }
                }
                else if (isBone)
                {
                    GUIStyle boneTag = new GUIStyle(EditorStyles.miniLabel);
                    boneTag.normal.textColor = new Color(0.50f, 0.62f, 0.72f);
                    GUILayout.Label("骨骼", boneTag, GUILayout.Width(40f));
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("选", EditorStyles.miniButton, GUILayout.Width(26f)))
                {
                    Selection.activeGameObject = t.gameObject;
                    EditorGUIUtility.PingObject(t.gameObject);
                    SceneView.RepaintAll();
                }
            }

            if (open && hasChildren)
            {
                for (int i = 0; i < t.childCount; i++)
                {
                    DrawTree(t.GetChild(i), depth + 1);
                }
            }
        }

        /// <summary>这棵子树里有没有骨骼/动骨；没有就不显示。</summary>
        private bool HasRelevant(Transform t)
        {
            if (_showAllNodes) return true;
            if (_pbSet.Contains(t) || _boneSet.Contains(t)) return true;
            for (int i = 0; i < t.childCount; i++)
            {
                if (HasRelevant(t.GetChild(i))) return true;
            }
            return false;
        }
        private bool HasPhysBone(Transform t)
        {
            Component[] cs = t.GetComponents<Component>();
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] != null && cs[i].GetType().Name == "VRCPhysBone") return true;
            }
            return false;
        }

        private Item FindItem(Transform t)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].comp != null && _items[i].comp.transform == t) return _items[i];
            }
            return null;
        }

        private void DrawRow(Item it, int index)
        {
            if (it.comp == null) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(it.expanded ? "▼" : "▶", EditorStyles.miniButton, GUILayout.Width(20f), GUILayout.Height(20f)))
                    {
                        it.expanded = !it.expanded;
                    }

                    Color prev = GUI.color;
                    GUI.color = it.enabled ? new Color(0.55f, 0.85f, 0.60f) : new Color(0.75f, 0.55f, 0.45f);
                    GUILayout.Label(it.enabled ? "●" : "○", GUILayout.Width(16f));
                    GUI.color = prev;

                    GUIStyle nameStyle = new GUIStyle(EditorStyles.boldLabel);
                    nameStyle.fontSize = 12;
                    GUILayout.Label(it.comp.gameObject.name, nameStyle, GUILayout.Width(170f));

                    GUILayout.Label("骨骼 " + it.boneCount, EditorStyles.miniLabel, GUILayout.Width(80f));
                    GUILayout.Label("碰撞体 " + it.colliderCount, EditorStyles.miniLabel, GUILayout.Width(80f));
                    GUILayout.Label("半径 " + it.radius.ToString("F2"), EditorStyles.miniLabel, GUILayout.Width(80f));

                    GUILayout.FlexibleSpace();

                    if (GUILayout.Button("定位", EditorStyles.miniButton, GUILayout.Width(50f)))
                    {
                        Selection.activeGameObject = it.comp.gameObject;
                        EditorGUIUtility.PingObject(it.comp.gameObject);
                        SceneView.RepaintAll();
                    }
                }

                if (it.expanded) DrawBoneTree(it);
            }
        }

        /// <summary>按层级缩进画出这个组件下的骨骼，像目录一样一层层往下。</summary>
        private void DrawBoneTree(Item it)
        {
            if (it.bones == null || it.bones.Count == 0)
            {
                EditorGUILayout.LabelField("（没有骨骼）", EditorStyles.miniLabel);
                return;
            }

            // 按层级深度排序，保证父子相邻
            List<KeyValuePair<int, Transform>> ordered = new List<KeyValuePair<int, Transform>>();
            for (int i = 0; i < it.bones.Count; i++)
            {
                Transform b = it.bones[i];
                if (b == null) continue;
                ordered.Add(new KeyValuePair<int, Transform>(DepthOf(it.comp.transform, b), b));
            }
            ordered.Sort((a, b) => a.Key.CompareTo(b.Key));

            int lastDepth = 0;
            for (int i = 0; i < ordered.Count; i++)
            {
                Transform bone = ordered[i].Value;
                int depth = Mathf.Clamp(ordered[i].Key, 0, 12);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(20f + depth * 14f);

                    Color prev = GUI.color;
                    GUI.color = new Color(0.45f, 0.75f, 0.95f);
                    GUILayout.Label(depth > lastDepth ? "└" : "·", GUILayout.Width(12f));
                    GUI.color = prev;

                    GUIStyle boneStyle = new GUIStyle(EditorStyles.miniLabel);
                    boneStyle.normal.textColor = new Color(0.85f, 0.88f, 0.92f);
                    GUILayout.Label(bone.name, boneStyle);

                    int kids = bone.childCount;
                    if (kids > 0)
                    {
                        GUIStyle subStyle = new GUIStyle(EditorStyles.miniLabel);
                        subStyle.normal.textColor = new Color(0.55f, 0.58f, 0.62f);
                        GUILayout.Label("(" + kids + ")", subStyle, GUILayout.Width(34f));
                    }

                    GUILayout.FlexibleSpace();

                    if (GUILayout.Button("选", EditorStyles.miniButton, GUILayout.Width(28f)))
                    {
                        Selection.activeGameObject = bone.gameObject;
                        EditorGUIUtility.PingObject(bone.gameObject);
                        SceneView.RepaintAll();
                    }
                }

                lastDepth = depth;
            }

            EditorGUILayout.Space(2f);
        }

        private static int DepthOf(Transform root, Transform node)
        {
            int depth = 0;
            Transform t = node;
            while (t != null && t != root)
            {
                depth++;
                t = t.parent;
                if (depth > 64) break;
            }
            return depth;
        }

        private void DrawDropZone()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, 56f, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            string title = _hasData ? "已载入：" + _label + "（再拖一个会替换）" : "把模型拖到这里";
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 20f), title, EditorStyles.boldLabel);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 29f, rect.width - 20f, 18f),
                "统计模型里所有 VRCPhysBone 组件", EditorStyles.miniLabel);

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

                using (new EditorGUI.DisabledScope(!_hasData))
                {
                    if (GUILayout.Button("重新扫描", EditorStyles.miniButton, GUILayout.Width(80f)))
                    {
                        if (_root != null) Scan(new[] { _root }, _root.name);
                    }
                }

                if (GUILayout.Button("清空", EditorStyles.miniButton, GUILayout.Width(60f)))
                {
                    _items.Clear();
                    _hasData = false;
                    YuwanovoSession.Clear();
                    _label = string.Empty;
                    _root = null;
                    SceneView.RepaintAll();
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void Scan(GameObject[] roots, string label)
        {
            _items.Clear();

            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                Component[] comps = root.GetComponentsInChildren<Component>(true);
                for (int c = 0; c < comps.Length; c++)
                {
                    Component comp = comps[c];
                    if (comp == null) continue;
                    if (comp.GetType().Name != "VRCPhysBone") continue;

                    Item it = new Item();
                    it.comp = comp;
                    it.enabled = (comp as Behaviour) != null ? ((Behaviour)comp).enabled : true;
                    it.path = GetPath(comp.transform);
                    it.partName = PartOf(comp.transform, root.transform);

                    FieldInfo rf = comp.GetType().GetField("radius", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (rf != null)
                    {
                        object rv = rf.GetValue(comp);
                        if (rv is float) it.radius = (float)rv;
                    }

                    FieldInfo bf = comp.GetType().GetField("bones", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    IList bones = bf != null ? bf.GetValue(comp) as IList : null;
                    if (bones != null && bones.Count > 0)
                    {
                        for (int bi = 0; bi < bones.Count; bi++)
                        {
                            Transform bt = bones[bi] as Transform;
                            if (bt != null) it.bones.Add(bt);
                        }
                    }
                    else
                    {
                        Transform[] kids = comp.transform.GetComponentsInChildren<Transform>(true);
                        for (int bi = 0; bi < kids.Length; bi++)
                        {
                            if (kids[bi] != comp.transform) it.bones.Add(kids[bi]);
                        }
                    }
                    if (bones != null && bones.Count > 0) it.boneCount = bones.Count;
                    else it.boneCount = Mathf.Max(1, comp.transform.GetComponentsInChildren<Transform>(true).Length - 1);

                    FieldInfo cf = comp.GetType().GetField("colliders", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    IList colliders = cf != null ? cf.GetValue(comp) as IList : null;
                    if (colliders != null) it.colliderCount = colliders.Count;

                    _items.Add(it);
                }
            }

            _boneSet.Clear();
            _pbSet.Clear();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].comp != null) _pbSet.Add(_items[i].comp.transform);
                for (int b = 0; b < _items[i].bones.Count; b++)
                {
                    if (_items[i].bones[b] != null) _boneSet.Add(_items[i].bones[b]);
                }
            }

            _root = roots.Length == 1 ? roots[0] : null;
            YuwanovoSession.Set(_root, label);
            _label = label;
            _hasData = true;
            SceneView.RepaintAll();
        }

        private static string GetPath(Transform t)
        {
            string path = t.name;
            while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
            return path;
        }

        internal List<Item> Items { get { return _items; } }
        internal bool HasData { get { return _hasData; } }
    }
}








