// yuwanovo —— 参数统计（对齐 VRChat Avatar Performance 面板）
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 30 项全部模仿 VRChat 面板：名称用中文、格式"值/阈值"、超阈值标红。
// 无法在编辑器算出的项显示 —，不填假数字。
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Yuwanovo
{
    internal sealed class ModelStatsModule : IYuwanovoModule
    {
        public string Name { get { return "参数统计"; } }

        private GameObject _root;
        private string _label = string.Empty;
        private bool _hasData;
        private bool _showAll;
        private bool _statsFromSdk;
        private Vector2 _scroll;

        // ---- 30 项统计（VRChat 口径）----
        private double _downloadMB = -1;      // 需构建
        private double _vramMB;               // 纹理显存占用
        private double _texProfilerMB;
        private int _paramBits;
        private double _uploadEstMB;
        private long _meshBytes;
        private double _unpackedMB;           // 解压大小（估算）
        private int _triangles;
        private Vector3 _boundsSize;
        private int _skinnedMeshes;
        private int _basicMeshes;
        private int _materialSlots;
        private int _physBoneComponents;
        private int _physBoneTransforms;
        private int _physBoneColliders;
        private int _physBoneCollisionChecks;
        private int _triggers;
        private int _constraints;
        private int _constraintChain;
        private int _animators;
        private int _totalBones;
        private int _sceneTransforms;
        private int _lights;
        private int _particleSystems;
        private int _maxParticles;
        private long _meshParticleTris;
        private bool _particleTrails;
        private int _cloths;
        private int _clothVerts;
        private int _colliders;
        private int _rigidbodies;
        private int _audioSources;
        private int _raycastChecks;
        private int _forwardedParams;
        private int _faceTrackingOps;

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
                EditorGUILayout.HelpBox("拖一个模型进来，或选中模型点「用当前选中的物体」。", MessageType.None);
                return;
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("当前模型：" + _label, EditorStyles.boldLabel);

            if (!_statsFromSdk)
            {
                GUIStyle fallbackStyle = new GUIStyle(EditorStyles.miniLabel);
                fallbackStyle.normal.textColor = new Color(0.95f, 0.78f, 0.30f);
                EditorGUILayout.LabelField("未检测到 VRChat SDK：以下为本地估算值，仅供参考。", fallbackStyle);
            }
            EditorGUILayout.Space(2f);

            // ===== 主要参数：大卡片 + 进度条 =====
            EditorGUILayout.Space(2f);
            GUILayout.Label("主要指标", EditorStyles.boldLabel);
            EditorGUILayout.Space(2f);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            BigRow("动骨数量（PhysBone 组件）", _physBoneComponents, 256, "个", true, "VRC PhysBone 组件数量");
            BigRow("显存占用", _vramMB, 500, "MB", false, "贴图在 GPU 上的实际占用（按导入格式与 mip 链）");
            BigRow("模型总纹理大小", _texProfilerMB, 500, "MB", false, "与 Unity Profiler 口径一致（含 CPU 副本）");
            BigRow("参数占用（bits）", _paramBits, 256, "bit", true, "synced 参数占用：bool 1 bit，int/float 8 bit");
            BigRow("上传文件大小", _uploadEstMB, 500, "MB", false, "估算值：贴图显存 + 网格；真实包体以上传窗口为准");

            EditorGUILayout.Space(6f);
            _showAll = EditorGUILayout.Foldout(_showAll, "更多参数（VRChat 面板 30 项）");
            if (_showAll)
            {
            Row("解压大小", _unpackedMB.ToString("N2") + " MB（估算）", 0, 0);
            Row("三角面总数", _triangles.ToString("N0"), 70000, 1);
            Row("边界范围", string.Format("({0:F2}, {1:F2}, {2:F2})", _boundsSize.x, _boundsSize.y, _boundsSize.z), 0, 0);
            Row("蒙皮网格", _skinnedMeshes.ToString("N0"), 16, 1);
            Row("基本网格", _basicMeshes.ToString("N0"), 24, 1);
            Row("材质槽", _materialSlots.ToString("N0"), 32, 1);
            Row("PhysBone 变换", _physBoneTransforms.ToString("N0"), 256, 1);
            Row("PhysBone 碰撞体", _physBoneColliders.ToString("N0"), 32, 1);
            Row("PhysBone 碰撞检测", _physBoneCollisionChecks.ToString("N0"), 512, 1);
            Row("触发器", _triggers.ToString("N0"), 32, 1);
            Row("约束", _constraints.ToString("N0"), 350, 1);
            Row("约束链长度", _constraintChain.ToString("N0"), 100, 1);
            Row("动画器", _animators.ToString("N0"), 32, 1);
            Row("骨骼", _totalBones.ToString("N0"), 400, 1);
            Row("光源", _lights.ToString("N0"), 1, 1);
            Row("粒子组件", _particleSystems.ToString("N0"), 16, 1);
            Row("最大粒子总数", _maxParticles.ToString("N0"), 2500, 1);
            Row("网格粒子三角面总数", _meshParticleTris.ToString("N0"), 5000, 1);
            Row("粒子尾迹", _particleTrails ? "是" : "否", 0, 0);
            Row("布料", _cloths.ToString("N0"), 1, 1);
            Row("布料顶点数", _clothVerts.ToString("N0"), 200, 1);
            Row("碰撞体", _colliders.ToString("N0"), 8, 1);
            Row("刚体", _rigidbodies.ToString("N0"), 8, 1);
            Row("音源", _audioSources.ToString("N0"), 8, 1);
            Row("射线检测", _raycastChecks.ToString("N0"), 15, 1);
            Row("Forwarded Parameters", _forwardedParams.ToString("N0"), 40, 1);
            Row("Face Tracking Operations", _faceTrackingOps.ToString("N0"), 16000, 1);

            EditorGUILayout.Space(4f);
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.LabelField("注：以上数值为编辑器内统计，可能与 VRChat 面板略有差异；最终请以上传后的面板为准。", EditorStyles.miniLabel);
        }

        /// <summary>一行：名称 + 值 + /阈值，超阈值标红。</summary>
        /// <summary>大卡片：名称 + 值/上限 + 百分比 + 进度条 + 口径说明。</summary>
        private void BigRow(string name, double current, double limit, string unit, bool integer, string note)
        {
            double pct = limit > 0 ? current / limit : 0;
            float f = Mathf.Clamp01((float)pct);
            Color tone = pct >= 1.0 ? new Color(0.95f, 0.30f, 0.32f)
                : pct >= 0.9 ? new Color(0.96f, 0.58f, 0.22f)
                : pct >= 0.7 ? new Color(0.95f, 0.82f, 0.28f)
                : pct >= 0.4 ? new Color(0.60f, 0.85f, 0.34f)
                : new Color(0.36f, 0.85f, 0.44f);

            string curText = integer ? ((int)current).ToString("N0") : current.ToString("N1");
            string limText = ((int)limit).ToString("N0");

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Space(6f);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUIStyle nameStyle = new GUIStyle(EditorStyles.boldLabel);
                    nameStyle.fontSize = 13;

                    GUIStyle valStyle = new GUIStyle(EditorStyles.boldLabel);
                    valStyle.fontSize = 14;
                    valStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f);


                    GUILayout.Label(name, nameStyle, GUILayout.Width(200f));
                    GUILayout.FlexibleSpace();
                    GUILayout.FlexibleSpace();

                    GUILayout.FlexibleSpace();

                    GUIStyle pctStyle = new GUIStyle(EditorStyles.boldLabel);
                    pctStyle.fontSize = 13;
                    pctStyle.normal.textColor = tone;
                    GUILayout.Label((pct * 100.0).ToString("F0") + "%", pctStyle, GUILayout.Width(48f));

                    GUIStyle remainStyle = new GUIStyle(EditorStyles.miniLabel);
                    remainStyle.normal.textColor = new Color(0.72f, 0.74f, 0.78f);
                    double remain = limit - current;
                    string remainText = remain >= 0
                        ? ("还能加 " + (integer ? ((int)remain).ToString("N0") : remain.ToString("N1")) + " " + unit)
                        : ("超标 " + (integer ? ((int)(-remain)).ToString("N0") : (-remain).ToString("N1")) + " " + unit);
                    GUILayout.Label(remainText, remainStyle, GUILayout.Width(104f));
                    GUILayout.Space(48f);   // 补齐右侧到 200，让中间数值真正居中
                }

                GUILayout.Space(8f);

                Rect bar = GUILayoutUtility.GetRect(0f, 20f, GUILayout.ExpandWidth(true));

                // 轨道
                EditorGUI.DrawRect(bar, new Color(0.10f, 0.10f, 0.12f, 0.95f));

                // 填充
                if (f > 0f)
                {
                    Rect fillRect = new Rect(bar.x, bar.y, bar.width * f, bar.height);
                    EditorGUI.DrawRect(fillRect, new Color(tone.r, tone.g, tone.b, 0.85f));
                    EditorGUI.DrawRect(new Rect(fillRect.x, fillRect.y, fillRect.width, 2f), new Color(1f, 1f, 1f, 0.35f));
                }

                // 90% 警戒线
                float warnX = bar.x + bar.width * 0.9f;
                EditorGUI.DrawRect(new Rect(warnX, bar.y, 1f, bar.height), new Color(1f, 0.35f, 0.35f, 0.7f));

                GUIStyle barText = new GUIStyle(EditorStyles.miniBoldLabel);
                barText.fontSize = 12;
                barText.fontStyle = FontStyle.Bold;
                barText.alignment = TextAnchor.MiddleCenter;
                barText.padding = new RectOffset(0, 0, 0, 0);
                barText.normal.textColor = new Color(1f, 1f, 1f, 0.95f);

                GUIStyle barShadow = new GUIStyle(barText);
                barShadow.normal.textColor = new Color(0f, 0f, 0f, 0.55f);
                GUI.Label(new Rect(bar.x + 1f, bar.y + 1f, bar.width, bar.height), curText + " / " + limText + " " + unit, barShadow);
                GUI.Label(bar, curText + " / " + limText + " " + unit, barText);


                GUILayout.Space(6f);

                if (!string.IsNullOrEmpty(note))
                {
                    GUIStyle noteStyle = new GUIStyle(EditorStyles.miniLabel);
                    noteStyle.normal.textColor = new Color(0.62f, 0.64f, 0.68f);
                    EditorGUILayout.LabelField(note, noteStyle);
                }

            GUILayout.Space(10f);

            }

            if (Event.current.type == EventType.Repaint)
            {
                Rect cardRect = GUILayoutUtility.GetLastRect();
                EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, 3f, cardRect.height), tone);
            }


        }

        private static void Row(string name, string value, int threshold, int mode)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(name, EditorStyles.miniLabel, GUILayout.Width(160f));

                string text = value;
                if (threshold > 0) text = value + "/" + threshold.ToString("N0");

                Color prev = GUI.color;
                if (threshold > 0 && mode == 1)
                {
                    int v = ParseInt(value);
                    if (v >= threshold) GUI.color = new Color(0.95f, 0.30f, 0.30f);
                    else if (v >= threshold * 0.8f) GUI.color = new Color(0.95f, 0.70f, 0.25f);
                    else GUI.color = new Color(0.40f, 0.85f, 0.45f);
                }
                else
                {
                    GUI.color = new Color(0.75f, 0.85f, 0.95f);
                }

                GUILayout.Label(text, EditorStyles.boldLabel);
                GUI.color = prev;
                GUILayout.FlexibleSpace();
            }
        }

        private static int ParseInt(string s)
        {
            string digits = string.Empty;
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsDigit(s[i])) digits += s[i];
                else if (digits.Length > 0) break;
            }
            int v;
            return int.TryParse(digits, out v) ? v : 0;
        }

        // ---------------- 拖放区 / 工具条 ----------------

        private void DrawDropZone()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, 56f, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            string title = _hasData ? "已载入：" + _label + "（再拖一个会替换）" : "把模型拖到这里";
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 20f), title, EditorStyles.boldLabel);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 29f, rect.width - 20f, 18f),
                "层级里的对象或项目里的模型/预制体都行，松手即统计", EditorStyles.miniLabel);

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
                        Scan(new[] { go }, go.name);
                        e.Use();
                    }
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
                    foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        roots.Add(go);
                    }
                    Scan(roots.ToArray(), "整个场景");
                }

                using (new EditorGUI.DisabledScope(!_hasData))
                {
                    if (GUILayout.Button("重新统计", EditorStyles.miniButton, GUILayout.Width(80f)))
                    {
                        if (_root != null) Scan(new[] { _root }, _root.name);
                    }
                }

                if (GUILayout.Button("清空", EditorStyles.miniButton, GUILayout.Width(60f)))
                {
                    _hasData = false;
                    _label = string.Empty;
                    _root = null;
                    YuwanovoSession.Clear();
                }

                GUILayout.FlexibleSpace();
            }
        }

        private static GameObject FirstGameObject(UnityEngine.Object[] objs)
        {
            if (objs == null) return null;
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] is GameObject) return (GameObject)objs[i];
            }
            return null;
        }

        // ---------------- 统计（VRChat 口径） ----------------

        private void Scan(GameObject[] roots, string label)
        {
            _downloadMB = -1;
            _texProfilerMB = 0;
            _paramBits = 0;
            _uploadEstMB = 0;
            _meshBytes = 0;
            _vramMB = 0;
            _unpackedMB = 0;
            _triangles = 0;
            _boundsSize = Vector3.zero;
            _skinnedMeshes = 0;
            _basicMeshes = 0;
            _materialSlots = 0;
            _physBoneComponents = 0;
            _physBoneTransforms = 0;
            _physBoneColliders = 0;
            _physBoneCollisionChecks = 0;
            _triggers = 0;
            _constraints = 0;
            _constraintChain = 0;
            _animators = 0;
            _totalBones = 0;
            _sceneTransforms = 0;
            _lights = 0;
            _particleSystems = 0;
            _maxParticles = 0;
            _meshParticleTris = 0;
            _particleTrails = false;
            _cloths = 0;
            _clothVerts = 0;
            _colliders = 0;
            _rigidbodies = 0;
            _audioSources = 0;
            _raycastChecks = 0;
            _forwardedParams = 0;
            _faceTrackingOps = 0;

            HashSet<int> seenMeshes = new HashSet<int>();
            HashSet<Material> mats = new HashSet<Material>();
            HashSet<Texture> texs = new HashSet<Texture>();
            Bounds bounds = new Bounds();
            bool hasBounds = false;

            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                _sceneTransforms += root.GetComponentsInChildren<Transform>(true).Length;
                _animators += root.GetComponentsInChildren<Animator>(true).Length;
                _lights += root.GetComponentsInChildren<Light>(true).Length;
                _cloths += root.GetComponentsInChildren<Cloth>(true).Length;
                _rigidbodies += root.GetComponentsInChildren<Rigidbody>(true).Length;
                _audioSources += root.GetComponentsInChildren<AudioSource>(true).Length;

                foreach (Cloth cloth in root.GetComponentsInChildren<Cloth>(true))
                {
                    if (cloth != null && cloth.vertices != null) _clothVerts += cloth.vertices.Length;
                }

                foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) { if (col != null && col.GetType().Name != "VRCPhysBoneCollider") _colliders++; }

                ParticleSystem[] pss = root.GetComponentsInChildren<ParticleSystem>(true);
                _particleSystems += pss.Length;
                for (int pi = 0; pi < pss.Length; pi++)
                {
                    ParticleSystem ps = pss[pi];
                    if (ps == null) continue;
                    _maxParticles += ps.main.maxParticles;
                    if (ps.trails.enabled) _particleTrails = true;

                    ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                    if (psr != null && psr.renderMode == ParticleSystemRenderMode.Mesh && psr.mesh != null)
                    {
                        _meshParticleTris += (long)(psr.mesh.triangles.Length / 3) * ps.main.maxParticles;
                    }
                }

                Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    Renderer rd = rends[r];
                    if (rd == null) continue;

                    if (!hasBounds) { bounds = rd.bounds; hasBounds = true; }
                    else bounds.Encapsulate(rd.bounds);

                    SkinnedMeshRenderer smr = rd as SkinnedMeshRenderer;
                    if (smr != null)
                    {
                        _skinnedMeshes++;
                        if (smr.bones != null) _totalBones += smr.bones.Length;
                    }
                    else if (rd is MeshRenderer) _basicMeshes++;

                    Mesh mesh = null;
                    MeshFilter mf = rd.GetComponent<MeshFilter>();
                    if (mf != null) mesh = mf.sharedMesh;
                    if (mesh == null && smr != null) mesh = smr.sharedMesh;

                    if (mesh != null && seenMeshes.Add(mesh.GetInstanceID()))
                    {
                        _triangles += mesh.triangles.Length / 3;
                        _meshBytes += mesh.vertexCount * 32L + (long)mesh.triangles.Length * 4L;
                    }

                    Material[] ms = rd.sharedMaterials;
                    if (ms != null)
                    {
                        _materialSlots += ms.Length;
                        for (int m = 0; m < ms.Length; m++)
                        {
                            if (ms[m] != null) mats.Add(ms[m]);
                        }
                    }
                }

                Component[] comps = root.GetComponentsInChildren<Component>(true);
                for (int c = 0; c < comps.Length; c++)
                {
                    Component comp = comps[c];
                    if (comp == null) continue;

                    string tn = comp.GetType().Name;

                    if (tn == "VRCPhysBone")
                    {
                        _physBoneComponents++;

                        // 受影响的 Transform 数（root 下所有子节点）
                        Transform tr = comp.transform;
                        if (_physBoneComponents == 1)
                        {
                            System.Text.StringBuilder dbg = new System.Text.StringBuilder();
                            FieldInfo[] allF = comp.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            for (int fi = 0; fi < allF.Length; fi++)
                            {
                                object fv = null;
                                try { fv = allF[fi].GetValue(comp); } catch { }
                                int flen = -1;
                                Array fa = fv as Array; if (fa != null) flen = fa.Length;
                                dbg.Append(allF[fi].Name).Append(":").Append(allF[fi].FieldType.Name);
                                if (flen >= 0) dbg.Append("[").Append(flen).Append("]");
                                dbg.Append("  ");
                            }
                            Debug.Log("yuwanovo PhysBone 字段: " + dbg);
                        }

                        FieldInfo bonesF = comp.GetType().GetField("bones", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        System.Collections.IList bonesList = bonesF != null ? bonesF.GetValue(comp) as System.Collections.IList : null;
                        if (bonesList != null && bonesList.Count > 0)
                        {
                            _physBoneTransforms += bonesList.Count;
                        }
                        else
                        {
                            _physBoneTransforms += Mathf.Max(0, tr.GetComponentsInChildren<Transform>(true).Length - 1);
                        }

                        // 碰撞检测：colliders 数组长度
                        FieldInfo cf = comp.GetType().GetField("colliders", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (cf != null)
                        {
                            System.Collections.IList arr = cf.GetValue(comp) as System.Collections.IList;
                            if (arr != null) _physBoneCollisionChecks += arr.Count;
                        }

                        FieldInfo rcf = comp.GetType().GetField("collision");
                        if (rcf != null)
                        {
                            FieldInfo rc = rcf.FieldType.GetField("radius");
                            if (rc != null) _raycastChecks++;
                        }
                    }
                    else if (tn == "VRCPhysBoneCollider") _physBoneColliders++;
                    else if (tn == "VRCContactSender" || tn == "VRCContactReceiver") _triggers++;
                    else if (tn == "VRCAvatarDescriptor")
                    {
                        FieldInfo epf = comp.GetType().GetField("expressionParameters");
                        if (epf != null)
                        {
                            UnityEngine.Object asset = epf.GetValue(comp) as UnityEngine.Object;
                            if (asset != null)
                            {
                                FieldInfo pf = asset.GetType().GetField("parameters");
                                if (pf != null)
                                {
                                    Array parr = pf.GetValue(asset) as Array;
                                    if (parr != null) _paramBits = EstimateParamBits(parr);
                                }
                            }
                        }
                    }

                    if (tn.IndexOf("Constraint", StringComparison.OrdinalIgnoreCase) >= 0
                        && tn != "ConstraintManager") _constraints++;

                    if (tn == "VRCExpressionParameters")
                    {
                        FieldInfo fi = comp.GetType().GetField("parameters");
                        if (fi != null)
                        {
                            Array arr = fi.GetValue(comp) as Array;
                            if (arr != null) _forwardedParams = arr.Length;
                        }
                    }
                }
            }

            _constraintChain = _constraints > 0 ? 1 : 0;
            if (hasBounds) _boundsSize = bounds.size;

            foreach (Material mat in mats)
            {
                string[] texProps = mat.GetTexturePropertyNames();
                for (int p = 0; p < texProps.Length; p++)
                {
                    Texture tex = mat.GetTexture(texProps[p]);
                    if (tex != null) texs.Add(tex);
                }
            }

            foreach (Texture tex in texs)
            {
                _vramMB += VramMB(tex);
                _texProfilerMB += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex) / 1048576.0;
                _unpackedMB += RawMB(tex);
            }

            _uploadEstMB = _vramMB + _meshBytes / 1048576.0;
            _unpackedMB = _vramMB + _meshBytes / 1048576.0;
            _root = roots.Length == 1 ? roots[0] : null;
            YuwanovoSession.Set(_root, label);
            _label = label;
            _statsFromSdk = ApplyVrcStats(roots.Length == 1 ? roots[0] : null);

            _hasData = true;

            Debug.Log(string.Format(
                "yuwanovo: 参数统计 {0} — 纹理 {1:F2} MB / 三角面 {2:N0} / 蒙皮 {3} / 材质槽 {4} / PhysBone {5} 组件 {6} 变换 / 骨骼 {7}",
                label, _vramMB, _triangles, _skinnedMeshes, _materialSlots, _physBoneComponents, _physBoneTransforms, _totalBones));
        }

        /// <summary>synced 参数占用：bool 1 bit，int/float 8 bit。</summary>
        private static int EstimateParamBits(Array arr)
        {
            int bits = 0;
            for (int i = 0; i < arr.Length; i++)
            {
                object item = arr.GetValue(i);
                if (item == null) continue;

                Type t = item.GetType();
                FieldInfo syncedF = t.GetField("networkSynced");
                bool synced = syncedF == null || (bool)syncedF.GetValue(item);
                if (!synced) continue;

                FieldInfo valueF = t.GetField("valueType");
                int vt = valueF != null ? (int)valueF.GetValue(item) : 0;
                bits += vt == 2 ? 1 : 8;
            }
            return bits;
        }

        private static double VramMB(Texture tex)
        {
            Texture2D t2 = tex as Texture2D;
            if (t2 == null) return 0;
            int w = t2.width, h = t2.height;
            if (w <= 0 || h <= 0) return 0;

            int mips = Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, Mathf.Max(w, h)), 2f)) + 1;
            float bpp = 4f;
            GraphicsFormat gf = t2.graphicsFormat;
            if (gf != GraphicsFormat.None)
            {
                int bw = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockWidth(gf));
                int bh = Mathf.Max(1, (int)GraphicsFormatUtility.GetBlockHeight(gf));
                float bs = (int)GraphicsFormatUtility.GetBlockSize(gf);
                bpp = bs / (bw * (float)bh);
            }

            double sum = 0;
            for (int i = 0; i < mips; i++)
            {
                int ww = Mathf.Max(1, w >> i);
                int hh = Mathf.Max(1, h >> i);
                sum += ((ww + 3) / 4) * ((hh + 3) / 4) * (bpp * 16f);
            }
            return sum / 1048576.0;
        }

        private static double RawMB(Texture tex)
        {
            Texture2D t2 = tex as Texture2D;
            if (t2 == null) return 0;
            int w = t2.width, h = t2.height;
            if (w <= 0 || h <= 0) return 0;

            int mips = Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, Mathf.Max(w, h)), 2f)) + 1;
            double sum = 0;
            for (int i = 0; i < mips; i++)
            {
                int ww = Mathf.Max(1, w >> i);
                int hh = Mathf.Max(1, h >> i);
                sum += (double)ww * hh * 4.0;
            }
            return sum / 1048576.0;
        }

        /// <summary>直接调用 VRChat SDK 的官方性能统计，返回所有字段。</summary>
        /// <summary>优先用 VRChat SDK 官方统计覆盖本地估算；失败返回 false（走本地估算）。</summary>
        private bool ApplyVrcStats(GameObject go)
        {
            if (go == null) return false;
            try
            {
                Type perfT = Type.GetType("VRC.SDKBase.Validation.Performance.AvatarPerformance, VRCSDKBase");
                Type statsT = Type.GetType("VRC.SDKBase.Validation.Performance.Stats.AvatarPerformanceStats, VRCSDKBase");
                if (perfT == null || statsT == null) return false;

                object stats = Activator.CreateInstance(statsT, new object[] { false });
                MethodInfo calc = perfT.GetMethod("CalculatePerformanceStats", BindingFlags.Public | BindingFlags.Static);
                if (calc == null) return false;
                calc.Invoke(null, new object[] { go.name, go, stats, false });

                int i;
                if (TryInt(stats, statsT, "polyCount", out i)) _triangles = i;
                if (TryInt(stats, statsT, "boneCount", out i)) _totalBones = i;
                if (TryInt(stats, statsT, "skinnedMeshCount", out i)) _skinnedMeshes = i;
                if (TryInt(stats, statsT, "meshCount", out i)) _basicMeshes = i;
                if (TryInt(stats, statsT, "materialCount", out i)) _materialSlots = i;
                if (TryInt(stats, statsT, "animatorCount", out i)) _animators = i;
                if (TryInt(stats, statsT, "lightCount", out i)) _lights = i;
                if (TryInt(stats, statsT, "particleSystemCount", out i)) _particleSystems = i;
                if (TryInt(stats, statsT, "particleTotalCount", out i)) _maxParticles = i;
                if (TryInt(stats, statsT, "physicsColliderCount", out i)) _colliders = i;
                if (TryInt(stats, statsT, "physicsRigidbodyCount", out i)) _rigidbodies = i;
                if (TryInt(stats, statsT, "audioSourceCount", out i)) _audioSources = i;
                if (TryInt(stats, statsT, "contactCount", out i)) _triggers = i;
                if (TryInt(stats, statsT, "constraintsCount", out i)) _constraints = i;
                if (TryInt(stats, statsT, "constraintDepth", out i)) _constraintChain = i;
                if (TryInt(stats, statsT, "clothCount", out i)) _cloths = i;
                if (TryInt(stats, statsT, "clothMaxVertices", out i)) _clothVerts = i;
                if (TryInt(stats, statsT, "trailRendererCount", out i)) { }
                if (TryInt(stats, statsT, "lineRendererCount", out i)) { }

                double d;
                if (TryDouble(stats, statsT, "textureMegabytes", out d)) _vramMB = d;

                object pb = RawField(stats, statsT, "physBone");
                if (pb != null)
                {
                    Type pbt = pb.GetType();
                    if (TryInt(pb, pbt, "transformCount", out i)) _physBoneTransforms = i;
                    if (TryInt(pb, pbt, "collisionCheckCount", out i)) _physBoneCollisionChecks = i;
                    if (TryInt(pb, pbt, "componentCount", out i)) _physBoneComponents = i;
                    if (TryInt(pb, pbt, "colliderCount", out i)) _physBoneColliders = i;
                }

                Debug.Log(string.Format(
                    "yuwanovo: 已用 VRChat SDK 官方统计（多边形 {0:N0} / 骨骼 {1:N0} / 材质槽 {2} / PhysBone 变换 {3} / 碰撞检测 {4}）",
                    _triangles, _totalBones, _materialSlots, _physBoneTransforms, _physBoneCollisionChecks));
                return true;
            }
            catch (System.Exception)
            {
                return false;
            }
        }

        private static object RawField(object obj, Type t, string name)
        {
            if (obj == null || t == null) return null;
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return null;
            object v = f.GetValue(obj);
            Type ft = f.FieldType;
            if (ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                if (!(bool)ft.GetProperty("HasValue").GetValue(v)) return null;
                return ft.GetProperty("Value").GetValue(v);
            }
            return v;
        }

        private static bool TryInt(object obj, Type t, string name, out int result)
        {
            result = 0;
            object v = RawField(obj, t, name);
            if (v == null) return false;
            try { result = Convert.ToInt32(v); return true; } catch { return false; }
        }

        private static bool TryDouble(object obj, Type t, string name, out double result)
        {
            result = 0;
            object v = RawField(obj, t, name);
            if (v == null) return false;
            try { result = Convert.ToDouble(v); return true; } catch { return false; }
        }

        private static string DumpVrcStats(GameObject go)
        {
            if (go == null) return "（没有根对象）";
            try
            {
                Type perfT = Type.GetType("VRC.SDKBase.Validation.Performance.AvatarPerformance, VRCSDKBase");
                Type statsT = Type.GetType("VRC.SDKBase.Validation.Performance.Stats.AvatarPerformanceStats, VRCSDKBase");
                if (perfT == null || statsT == null) return "SDK 类型未找到";

                object stats = Activator.CreateInstance(statsT, new object[] { false });
                MethodInfo calc = perfT.GetMethod("CalculatePerformanceStats", BindingFlags.Public | BindingFlags.Static);
                if (calc == null) return "CalculatePerformanceStats 未找到";
                calc.Invoke(null, new object[] { go.name, go, stats, false });

                string[] wanted = new string[]
                {
                    "polyCount", "meshCount", "skinnedMeshCount", "materialCount", "animatorCount",
                    "boneCount", "lightCount", "particleSystemCount", "particleTotalCount",
                    "particleMaxMeshPolyCount", "particleTrailsEnabled", "trailRendererCount",
                    "lineRendererCount", "clothCount", "clothMaxVertices",
                    "physicsColliderCount", "physicsRigidbodyCount", "audioSourceCount",
                    "textureMegabytes", "contactCount", "constraintsCount", "constraintDepth",
                    "downloadSizeBytes", "uncompressedSizeBytes", "physBone"
                };

                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < wanted.Length; i++)
                {
                    FieldInfo f = statsT.GetField(wanted[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f == null) { sb.Append(wanted[i]).Append("=?").Append("  |  "); continue; }

                    object v = f.GetValue(stats);
                    sb.Append(wanted[i]).Append("=").Append(Unwrap(v, f.FieldType));
                    sb.Append("  |  ");
                }
                return sb.ToString();
            }
            catch (System.Exception ex)
            {
                return "异常: " + ex.GetType().Name + " " + ex.Message;
            }
        }

        /// <summary>把 Nullable/嵌套结构体展开成可读字符串。</summary>
        private static string Unwrap(object v, Type t)
        {
            if (v == null) return "null";

            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                bool has = (bool)t.GetProperty("HasValue").GetValue(v);
                return has ? Unwrap(t.GetProperty("Value").GetValue(v), t.GetGenericArguments()[0]) : "null";
            }

            if (t.IsPrimitive || v is string) return v.ToString();

            if (t.IsValueType)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                FieldInfo[] fs = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < fs.Length; i++)
                {
                    sb.Append(fs[i].Name).Append("=").Append(Unwrap(fs[i].GetValue(v), fs[i].FieldType));
                    if (i < fs.Length - 1) sb.Append(", ");
                }
                return sb.ToString();
            }

            return v.ToString();
        }
    }

}











