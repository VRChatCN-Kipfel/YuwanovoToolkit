// yuwanovo —— 贴图调色 Shader（编辑器预览 + 烘焙共用）
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 yuwanovo contributors
// 关键点：
//   1) 在 sRGB 空间做 HSL 运算（跟 Photoshop 一致）
//   2) 「着色」保留原图 HSL 的 L（PS 行为），不是 luma
//   3) 相对色转换按 HSL 做：色相偏移 + 饱和度缩放，保留明暗
Shader "Hidden/Yuwanovo/TextureTuner"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Mode ("模式", Float) = 0            // 0=整体调整 1=相对色转换
        _Hue ("色相", Range(-180, 180)) = 0
        _Saturation ("饱和度", Range(-100, 100)) = 0
        _Lightness ("明度", Range(-100, 100)) = 0
        _Contrast ("对比度", Range(-100, 100)) = 0
        _Gamma ("Gamma", Range(0.1, 3)) = 1
        _Lut ("亮度曲线", 2D) = "white" {}
        _UseLut ("启用曲线", Float) = 0
        _Colorize ("着色", Float) = 0
        _TargetColor ("目标色", Color) = (1, 1, 1, 1)
        _BaseColor ("基准色", Color) = (1, 1, 1, 1)
        _UseTolerance ("启用容差", Float) = 0
        _LightMode ("明度算法", Float) = 0
        _Vibrance ("自然饱和度", Range(-100, 100)) = 0
        _Grayscale ("灰度", Range(-100, 100)) = 0
        _LvInB ("色阶 输入黑场", Vector) = (0,0,0,0)
        _LvInW ("色阶 输入白场", Vector) = (1,1,1,1)
        _LvGamma ("色阶 灰度系数", Vector) = (1,1,1,1)
        _LvOutB ("色阶 输出黑场", Vector) = (0,0,0,0)
        _LvOutW ("色阶 输出白场", Vector) = (1,1,1,1)
        _LvEnable ("色阶启用", Float) = 0
        _CbShadow ("色彩平衡 阴影", Vector) = (0,0,0,0)
        _CbMid ("色彩平衡 中间调", Vector) = (0,0,0,0)
        _CbHigh ("色彩平衡 高光", Vector) = (0,0,0,0)
        _CbEnable ("色彩平衡启用", Float) = 0
        _CbPreserve ("保持明度", Float) = 1
        _ScEnable ("可选颜色启用", Float) = 0
        _ScAbsolute ("绝对模式", Float) = 0
        _Opacity ("不透明度", Range(-100, 100)) = 0
        _HueMode ("色相算法", Float) = 0
        _SatMode ("饱和度算法", Float) = 0
        _ContrastMode ("对比度算法", Float) = 0
        _Tolerance ("容差", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Mode;
            float _Hue;
            float _Saturation;
            float _Lightness;
            float _Contrast;
            float _Gamma;
            sampler2D _Lut;
            float _UseLut;
            float _Colorize;
            float4 _TargetColor;
            float4 _BaseColor;
            float _UseTolerance;
            float _LightMode;
            float _Vibrance;
            float _Grayscale;
            float4 _LvInB;
            float4 _LvInW;
            float4 _LvGamma;
            float4 _LvOutB;
            float4 _LvOutW;
            float _LvEnable;
            float4 _CbShadow;
            float4 _CbMid;
            float4 _CbHigh;
            float _CbEnable;
            float _CbPreserve;
            float _ScEnable;
            float _ScAbsolute;
            float _Opacity;

            // 9 个颜色范围用独立 Vector（比数组在 Material 上更可靠）
            #define SC_AT(i) (i == 0 ? _Sc0 : (i == 1 ? _Sc1 : (i == 2 ? _Sc2 : (i == 3 ? _Sc3 : (i == 4 ? _Sc4 : (i == 5 ? _Sc5 : (i == 6 ? _Sc6 : (i == 7 ? _Sc7 : _Sc8))))))))
            float4 _Sc0;
            float4 _Sc1;
            float4 _Sc2;
            float4 _Sc3;
            float4 _Sc4;
            float4 _Sc5;
            float4 _Sc6;
            float4 _Sc7;
            float4 _Sc8;
            float _HueMode;
            float _SatMode;
            float _ContrastMode;
            float _Tolerance;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            // 不依赖 UnityCG 版本：自己实现 sRGB <-> Linear
            float3 SRGBToLinearSafe(float3 c)
            {
                return float3(
                    c.r <= 0.04045 ? c.r / 12.92 : pow((c.r + 0.055) / 1.055, 2.4),
                    c.g <= 0.04045 ? c.g / 12.92 : pow((c.g + 0.055) / 1.055, 2.4),
                    c.b <= 0.04045 ? c.b / 12.92 : pow((c.b + 0.055) / 1.055, 2.4)
                );
            }

            float3 LinearToSRGBSafe(float3 c)
            {
                return float3(
                    c.r <= 0.0031308 ? c.r * 12.92 : 1.055 * pow(c.r, 1.0 / 2.4) - 0.055,
                    c.g <= 0.0031308 ? c.g * 12.92 : 1.055 * pow(c.g, 1.0 / 2.4) - 0.055,
                    c.b <= 0.0031308 ? c.b * 12.92 : 1.055 * pow(c.b, 1.0 / 2.4) - 0.055
                );
            }
            float3 RgbToHsl(float3 c)
            {
                float mx = max(max(c.r, c.g), c.b);
                float mn = min(min(c.r, c.g), c.b);
                float d = mx - mn;
                float l = (mx + mn) * 0.5;
                float h = 0.0;
                float s = 0.0;

                if (d > 0.00001)
                {
                    s = (l > 0.5) ? (d / (2.0 - mx - mn)) : (d / (mx + mn));

                    if (mx == c.r)      h = (c.g - c.b) / d + (c.g < c.b ? 6.0 : 0.0);
                    else if (mx == c.g) h = (c.b - c.r) / d + 2.0;
                    else                h = (c.r - c.g) / d + 4.0;

                    h *= 0.16666667;
                }

                return float3(h, s, l);
            }

            float HueToRgb(float p, float q, float t)
            {
                t = frac(t);
                if (t < 0.16666667) return p + (q - p) * 6.0 * t;
                if (t < 0.5)        return q;
                if (t < 0.66666667) return p + (q - p) * (0.66666667 - t) * 6.0;
                return p;
            }

            // 原始 HSL→RGB（不做任何裁切）
            float3 HslToRgbRaw(float3 hsl)
            {
                float h = frac(hsl.x);
                float s = saturate(hsl.y);
                float l = saturate(hsl.z);

                if (s <= 0.00001) return float3(l, l, l);

                float q = (l < 0.5) ? (l * (1.0 + s)) : (l + s - l * s);
                float p = 2.0 * l - q;

                return float3(
                    HueToRgb(p, q, h + 0.33333333),
                    HueToRgb(p, q, h),
                    HueToRgb(p, q, h - 0.33333333)
                );
            }

            // HSL→RGB + 色域映射
            // 色域映射：超出 sRGB 时降低饱和度直到回到色域内（色相和明度不变），
            // 避免逐通道裁切造成的色块。
            float3 HslToRgb(float3 hsl)
            {
                float3 rgb = HslToRgbRaw(hsl);

                float mx = max(max(rgb.r, rgb.g), rgb.b);
                float mn = min(min(rgb.r, rgb.g), rgb.b);
                if (mx <= 1.0 && mn >= 0.0) return rgb;

                float s = saturate(hsl.y);
                for (int i = 0; i < 5; i++)
                {
                    s *= 0.7;
                    rgb = HslToRgbRaw(float3(hsl.x, s, hsl.z));
                    mx = max(max(rgb.r, rgb.g), rgb.b);
                    mn = min(min(rgb.r, rgb.g), rgb.b);
                    if (mx <= 1.0 && mn >= 0.0) break;
                }

                return saturate(rgb);
            }

            // 明度：变暗用乘法（L×k），提亮向白色插值（L+(1-L)×p）——和 PS 一致
            // YIQ 色相旋转矩阵（保持亮度，不裁切）
            float3 HueRotateMatrix(float3 c, float angle)
            {
                float U = cos(angle);
                float W = sin(angle);
                float3x3 m = float3x3(
                    0.299 + 0.701 * U + 0.168 * W, 0.587 - 0.587 * U + 0.330 * W, 0.114 - 0.114 * U - 0.497 * W,
                    0.299 - 0.299 * U - 0.328 * W, 0.587 + 0.413 * U + 0.035 * W, 0.114 - 0.114 * U + 0.292 * W,
                    0.299 - 0.300 * U + 1.250 * W, 0.587 - 0.588 * U - 1.050 * W, 0.114 + 0.886 * U - 0.203 * W
                );
                return mul(m, c);
            }

            // 色阶：PS 的输入黑/白场 + 灰度系数 + 输出黑/白场
            // 色彩平衡单通道：sh/mid/hi 为 -1..1，正=向本通道增加
            float LevelOne(float v, float ib, float iw, float gm, float ob, float ow)
            {
                float t = saturate((v - ib) / max(iw - ib, 0.0001));
                t = pow(t, 1.0 / max(gm, 0.01));
                return ob + t * (ow - ob);
            }

            // 单通道调整量（含黑色权重 k 与相对/绝对模式，独立实现）
            // scale = 范围权重（0..1），value = 当前通道值，adjust = C/M/Y 参数，k = 黑色权重
            float ChannelShift(float value, float adjust, float k, float scale, bool relative)
            {
                float delta = -(adjust + k * (1.0 + adjust));
                if (relative) delta *= 1.0 - value;
                return clamp(delta, -value, 1.0 - value) * scale;
            }

            // 色彩平衡（按公开行为实现：三 tone 折叠成一组色阶参数）
            float3 ColorBalanceFold(float3 c, float3 sh, float3 mid, float3 hi, bool preserve)
            {
                float3 res;

                if (!preserve)
                {
                    // 保持明度关：每个通道只看自己的滑块
                    float3 black = saturate(-sh) * 0.5;              // 阴影往负 → 抬高黑场
                    float3 white = 1.0 - saturate(hi) * 0.5;         // 高光往正 → 降低白场
                    float3 m = mid + (sh + hi) * 0.5;
                    res.r = LevelOne(c.r, black.r, white.r, pow(2.0, m.r), 0.0, 1.0);
                    res.g = LevelOne(c.g, black.g, white.g, pow(2.0, m.g), 0.0, 1.0);
                    res.b = LevelOne(c.b, black.b, white.b, pow(2.0, m.b), 0.0, 1.0);
                }
                else
                {
                    // 保持明度开：跨通道相对（差值决定黑/白场，均值决定 gamma）
                    float mxS = max(max(sh.r, sh.g), sh.b);
                    float mnS = min(min(sh.r, sh.g), sh.b);
                    float mxM = max(max(mid.r, mid.g), mid.b);
                    float mnM = min(min(mid.r, mid.g), mid.b);
                    float mxH = max(max(hi.r, hi.g), hi.b);
                    float mnH = min(min(hi.r, hi.g), hi.b);

                    float3 black = saturate((mxS - sh) * 0.5);
                    float3 white = 1.0 - saturate((hi - mnH) * 0.5);
                    float3 m = mid - (mxM + mnM) * 0.5;
                    res.r = LevelOne(c.r, black.r, white.r, pow(2.0, m.r), 0.0, 1.0);
                    res.g = LevelOne(c.g, black.g, white.g, pow(2.0, m.g), 0.0, 1.0);
                    res.b = LevelOne(c.b, black.b, white.b, pow(2.0, m.b), 0.0, 1.0);
                }
                return saturate(res);
            }

            float ApplyLightness(float l)
            {
                if (_Lightness < -0.001)
                {
                    return saturate(l * (1.0 + _Lightness / 100.0));
                }
                if (_Lightness > 0.001)
                {
                    return saturate(l + (1.0 - l) * (_Lightness / 100.0));
                }
                return l;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 src = tex2D(_MainTex, i.uv);

                // 参数全 0 且未启用曲线/着色/相对色时，完全直通（用于诊断与保证无损）
                if (abs(_Hue) < 0.01 && abs(_Saturation) < 0.01 && abs(_Lightness) < 0.01
                    && _Colorize < 0.5 && _Mode < 0.5 && _UseLut < 0.5 && abs(_Opacity) < 0.01)
                {
                    return src;
                }
                float3 rgb = src.rgb;

                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToSRGBSafe(rgb);
                #endif

                float3 hsl = RgbToHsl(rgb);
                float originalL = hsl.z;   // 着色时要用的「原图 L」

                // ---------- 1) 相对色转换（PS「替换颜色」逻辑：按 HSL 距离选范围） ----------
                if (_Mode > 0.5)
                {
                    float3 baseHSL = RgbToHsl(_BaseColor.rgb);
                    float3 targetHSL = RgbToHsl(_TargetColor.rgb);

                    float weight = 1.0;
                    if (_UseTolerance > 0.5)
                    {
                        // 色相为主、饱和次之、明度几乎不参与（同 PS：亮度变化不影响选中）
                        float dh = abs(frac(hsl.x - baseHSL.x + 0.5) - 0.5) * 2.0;   // 0~1
                        float ds = abs(hsl.y - baseHSL.y);
                        float dl = abs(hsl.z - baseHSL.z);
                        float dist = sqrt(dh * dh + ds * ds + dl * dl * 0.09);
                        weight = saturate(1.0 - dist / max(_Tolerance, 0.001));
                        weight = weight * weight;   // 平滑过渡
                    }

                    float3 rel = hsl;
                    rel.x = frac(rel.x + (targetHSL.x - baseHSL.x));
                    rel.y = saturate(rel.y * (targetHSL.y / max(baseHSL.y, 0.001)));
                    // L 保持不变 → 保留原图明暗

                    rgb = lerp(rgb, HslToRgb(rel), weight);
                    hsl = RgbToHsl(rgb);
                }

                // ---------- 2) 整体调整 / 着色（PS 行为） ----------
                

                float3 tuned;
                if (_Colorize > 0.5)
                {
                    // PS 的「着色」：把图去色，再用「色相」「饱和度」滑块重新上色
                    float ch = frac((_Hue + 180.0) / 360.0);        // -180..180 → 0..1
                    float cs = saturate(_Saturation / 100.0);        // 0..100 → 0..1
                    tuned = HslToRgb(float3(ch, cs, ApplyLightness(originalL)));
                }
                else
                {
                    // 普通调整：色相偏移 + 饱和度缩放 + 明度乘系数（同 PS 的 L 乘法）
                    // ---- 色相 ----
                    if (_HueMode < 0.5)
                    {
                        hsl.x = frac(hsl.x + _Hue / 360.0);            // 标准：HSL 环绕
                    }
                    else if (_HueMode < 1.5)
                    {
                        // 矩阵：YIQ 旋转，亮度不变、绝不裁切
                        float3 rot = HueRotateMatrix(HslToRgb(hsl), radians(_Hue));
                        hsl = RgbToHsl(saturate(rot));
                    }
                    else
                    {
                        // 柔和：低饱和（灰/白）区域几乎不转色
                        hsl.x = frac(hsl.x + (_Hue / 360.0) * saturate(hsl.y * 2.0));
                    }

                    // ---- 饱和度 ----

                    float sk = _Saturation / 100.0;
                    if (_SatMode < 0.5)
                    {
                        hsl.y = saturate(hsl.y * (1.0 + sk));           // 标准：整体相乘
                    }
                    else if (_SatMode < 1.5)
                    {
                        // 自然：只提不鲜艳的（同 PS 的 Vibrance）
                        if (sk > 0.0) hsl.y = saturate(hsl.y + (1.0 - hsl.y) * hsl.y * sk * 2.0);
                        else          hsl.y = saturate(hsl.y * (1.0 + sk));
                    }
                    else
                    {
                        // 加权：按亮度加权，暗部少加
                        hsl.y = saturate(hsl.y * (1.0 + sk * hsl.z));
                    }

                    // 自然饱和度：只提升「不饱和」的颜色，已经鲜艳的基本不动（同 PS 的「自然饱和度」）
                    if (abs(_Vibrance) > 0.01)
                    {
                        float vb = _Vibrance / 100.0;
                        if (vb > 0.0) hsl.y = saturate(hsl.y + (1.0 - hsl.y) * hsl.y * vb * 2.0);
                        else          hsl.y = saturate(hsl.y * (1.0 + vb));
                    }
                    if (_LightMode < 0.5)
                    {
                        // 0 = 标准（PS）：变暗乘法、提亮向白插值
                        hsl.z = ApplyLightness(hsl.z);
                        tuned = HslToRgb(hsl);
                    }
                    else
                    {
                        tuned = HslToRgb(hsl);
                        float kk = _Lightness / 100.0;
                        if (_LightMode < 1.5)
                        {
                            // 1 = 等比缩放（保持色相，暗部更闷）
                            tuned = saturate(tuned * (1.0 + kk));
                        }
                        else
                        {
                            // 2 = 线性加减（最直接，容易过曝）
                            tuned = saturate(tuned + kk);
                        }
                    }
                }

                // ---------- 4) 对比度 / Gamma ----------
                // 灰度：以「灰」为轴缩放色差（-100 增色 / 0 不变 / +100 全灰）
                if (abs(_Grayscale) > 0.01)
                {
                    float luma = dot(tuned, float3(0.299, 0.587, 0.114));
                    float satScale = 1.0 - _Grayscale / 100.0;
                    float3 base = float3(luma, luma, luma);
                    float3 c = base + (tuned - base) * satScale;

                    // 增色时可能超出 sRGB 色域：逐步降低增益，避免硬裁切出色块
                    float mxc = max(max(c.r, c.g), c.b);
                    float mnc = min(min(c.r, c.g), c.b);
                    if (mxc > 1.0 || mnc < 0.0)
                    {
                        for (int gi = 0; gi < 4; gi++)
                        {
                            satScale *= 0.7;
                            c = base + (tuned - base) * satScale;
                            mxc = max(max(c.r, c.g), c.b);
                            mnc = min(min(c.r, c.g), c.b);
                            if (mxc <= 1.0 && mnc >= 0.0) break;
                        }
                    }
                    tuned = saturate(c);
                }
                float ck = _Contrast / 100.0;
                if (_ContrastMode < 0.5)
                {
                    tuned = (tuned - 0.5) * (1.0 + ck) + 0.5;          // 标准：0.5 中心线性
                }
                else if (_ContrastMode < 1.5)
                {
                    // 柔和：S 曲线，拉满也不死白死黑
                    if (ck >= 0.0)
                    {
                        // 正：向 S 曲线插值（增强对比，不死白）
                        float3 sc = smoothstep(0.0, 1.0, saturate(tuned));
                        tuned = lerp(tuned, sc, saturate(ck));
                    }
                    else
                    {
                        // 负：向中灰靠拢（降低对比）
                        tuned = lerp(tuned, float3(0.5, 0.5, 0.5), saturate(-ck));
                    }
                }
                else
                {
                    // 曲线：幂函数，保住暗部层次
                    tuned = pow(saturate(tuned), 1.0 / max(1.0 + ck, 0.05));
                }
                tuned = saturate(tuned);

                // ---------- 4.5) 色彩平衡 ----------
                if (_CbEnable > 0.5)
                {
                    float3 cb = ColorBalanceFold(tuned, _CbShadow.xyz, _CbMid.xyz, _CbHigh.xyz, _CbPreserve > 0.5);

                    tuned = saturate(cb);
                }

                // ---------- 4.6) 可选颜色（独立实现：颜色范围权重 + CMYK 墨量调整） ----------
                if (_ScEnable > 0.5)
                {
                    float mn = min(min(tuned.r, tuned.g), tuned.b);
                    float mx = max(max(tuned.r, tuned.g), tuned.b);
                    float md = max(min(tuned.r, tuned.g), min(max(tuned.r, tuned.g), tuned.b));

                    // 范围权重：RGB 共用 max-mid，CMY 共用 mid-min，白/黑/中性各一
                    float wRGB = mx - md;
                    float wCMY = md - mn;
                    float w[9];
                    w[0] = wRGB;   // 红
                    w[1] = wRGB;   // 黄
                    w[2] = wRGB;   // 绿
                    w[3] = wCMY;   // 青
                    w[4] = wCMY;   // 蓝
                    w[5] = wCMY;   // 洋红
                    w[6] = saturate(2.0 * mn - 1.0);                      // 白
                    w[7] = saturate(1.0 - (abs(mx - 0.5) + abs(mn - 0.5))); // 中性
                    w[8] = saturate(1.0 - 2.0 * mx);                      // 黑

                    float3 adj = float3(0.0, 0.0, 0.0);
                    bool rel = _ScAbsolute < 0.5;

                    [unroll]
                    for (int r = 0; r < 9; r++)
                    {
                        if (w[r] <= 0.001) continue;
                        float4 a = SC_AT(r) / 100.0;   // 青 洋红 黄 黑
                        // 每通道用对应参数：R←青，G←洋红，B←黄；黑色 k 进公式
                        adj.r += ChannelShift(tuned.r, a.x, a.w, w[r], rel);
                        adj.g += ChannelShift(tuned.g, a.y, a.w, w[r], rel);
                        adj.b += ChannelShift(tuned.b, a.z, a.w, w[r], rel);
                    }

                    tuned = saturate(tuned + adj);
                }

                // ---------- 5) 色阶（PS：先 RGB 主通道，再单通道） ----------
                if (_LvEnable > 0.5)
                {
                    // 主通道（RGB）
                    tuned.r = LevelOne(tuned.r, _LvInB.w, _LvInW.w, _LvGamma.w, _LvOutB.w, _LvOutW.w);
                    tuned.g = LevelOne(tuned.g, _LvInB.w, _LvInW.w, _LvGamma.w, _LvOutB.w, _LvOutW.w);
                    tuned.b = LevelOne(tuned.b, _LvInB.w, _LvInW.w, _LvGamma.w, _LvOutB.w, _LvOutW.w);
                    // 单通道
                    tuned.r = LevelOne(tuned.r, _LvInB.x, _LvInW.x, _LvGamma.x, _LvOutB.x, _LvOutW.x);
                    tuned.g = LevelOne(tuned.g, _LvInB.y, _LvInW.y, _LvGamma.y, _LvOutB.y, _LvOutW.y);
                    tuned.b = LevelOne(tuned.b, _LvInB.z, _LvInW.z, _LvGamma.z, _LvOutB.z, _LvOutW.z);
                    tuned = saturate(tuned);
                }

                if (_UseLut > 0.5)
                {
                    // 逐通道查表：0..1 的亮度映射
                    tuned.r = tex2D(_Lut, float2(saturate(tuned.r), 0.5)).r;
                    tuned.g = tex2D(_Lut, float2(saturate(tuned.g), 0.5)).r;
                    tuned.b = tex2D(_Lut, float2(saturate(tuned.b), 0.5)).r;
                }
                else if (abs(_Gamma - 1.0) > 0.0001)
                {
                    tuned = pow(tuned, 1.0 / max(_Gamma, 0.01));
                }

                #ifndef UNITY_COLORSPACE_GAMMA
                    tuned = SRGBToLinearSafe(tuned);
                #endif

                // 不透明度：把调色结果和原图按比例混合（100% = 全调，0% = 原图）
                // 不透明度只控制输出 Alpha，不影响调色强度

                // 输出 Alpha = 原 Alpha × 不透明度（烘焙成 PNG 时就是半透明的）
                // 0 = 不变；正 = 变透明；负 = 变不透明
                // -100 = 全透明，0 = 原样，+100 = 全不透明
                float ok = _Opacity / 100.0;
                float outA = (ok < 0.0) ? src.a * (1.0 + ok)
                                        : src.a + (1.0 - src.a) * ok;
                return fixed4(tuned, outA);
            }
            ENDCG
        }
    }
    Fallback Off
}





