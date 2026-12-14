# 白银之城 · 女侦探 Munin

[展示场景](Scenes/MuninShowcase.unity) · [角色主图](Shaders/MuninCharacter.shadergraph) · [9 张原生子图](Shaders/Subgraphs) · [节点导读](#着色路径) · [调试视图](#调试视图)

![女侦探的银发高光、帽檐投影与暖色逆光](../../../docs/images/munin-portrait.png)

打开 [MuninShowcase](Scenes/MuninShowcase.unity)，切到 Game 视图。播放后点左上角 Lighting + view 展开面板，可切换 Portrait、Half、Full，调整主光的水平角和仰角、转台与眨眼。Hat 控制帽子和备用前发，Ink 控制轮廓，Rotate 开启自动旋转。编辑模式可选择 Munin Study 在 Inspector 修改同一组参数。

[近景](../../../docs/images/munin-portrait.png) · [全身](../../../docs/images/munin-full.png) · [摘帽与闭眼](../../../docs/images/munin-blink.png) · [投影视图](../../../docs/images/munin-shadow.png)

[半身](../../../docs/images/munin-half.png) · [侧面](../../../docs/images/munin-side.png) · [背面](../../../docs/images/munin-back.png) · [反侧](../../../docs/images/munin-reverse.png) · [关闭逆光](../../../docs/images/munin-no-backlight.png)

## 暖色灯光对照

场景默认展示全身 T Pose。布光依据九张游戏截图调校。用 Portrait 观察暖色高光，再切到 Full 转动角色检查轮廓。相机使用 13° 垂直视角，场景内的 MuninStudio Volume 单独设置 Bloom 与色调映射，避免共享管线的默认映射压暗高光。

**调整主光方向**时，在层级面板选中 `Munin Study`，修改 Inspector 中的 `Azimuth` 和 `Elevation`。控制脚本在编辑模式下也会根据这两个角度更新 `Studio Key`，直接旋转灯光会被重置。播放时可用面板中的两条 Key light 滑杆调整方向。

| 参数 | 场景保存值 | 观察方法 |
| --- | --- | --- |
| Key light | 水平 -31°、仰角 59°、强度 1.22 | 转动主光，观察帽檐投影、鼻影与头发明暗。鼻尖红晕固定在脸部 UV 上 |
| Warmth | 0.74 | 从 0 增大，比较帽顶、发丝和衬衫的暖色变化 |
| Back light | 1 | 设为 0 对照帽冠与肩部，再升回 1 检查轮廓和高光 |
| Cool fill | 1 | 观察背光面的冷紫反射、丝袜边缘和深色衣料层次 |

主光是 URP 方向光。[MuninStudyControls](Scripts/MuninStudyControls.cs) 通过 MaterialPropertyBlock 传入暖度、逆光和补光参数。[MuninStudio](Shaders/Subgraphs/MuninStudio.shadersubgraph) 计算暖色顶逆光和冷紫补光的方向与颜色，主图第 08 组按视角控制边缘光。[MuninBackdrop](Rendering/MuninBackdrop.shader) 只负责展示背景，在屏幕空间绘制水面、地面接触阴影和金色微粒。

## 模型来源

模型版权归白银之城，PMX 编辑为神帝宇。使用用户提供的《白银之城—侦探2.0》，保留[使用规则](SourceArt/使用规则.txt)，仅供本地非商业学习，请勿二次配布。该包版本无法直接对应游戏客户端版本。

[FBX](Models/MuninDetective.fbx) 由 Blender 转换，保留 481 根骨骼、98,274 个三角形、4 套 UV 和 35 个材质槽。61 个顶点形变与 3 个组合形变生成 64 个独立 BlendShape，均从基础网格计算并以零权重导出。材质形变由脚本切换 30 号前发与 31–33 号帽子。原始材质编号和贴图名见 [源数据](SourceArt/MuninDetective.json)。未移植 MMD 物理或 IK。

[预制体](Prefabs/Munin.prefab) 保留原始姿势，展示场景将手臂展开至水平，调整披肩并保留轻微微笑。场景中的 Munin Study 负责传入头部朝向、灯光、投影及交互参数。只实例化预制体时会使用材质默认值。

## 着色路径

35 个角色材质共用 [MuninCharacter.shadergraph](Shaders/MuninCharacter.shadergraph)。主图把常用的光照运算和材质合成直接展开。双击带 Munin 名称的子图节点可以继续查看计算。唯一的 Custom Function 是第 09 组里的 `MainLightColor`，用内嵌代码读取 URP 主光颜色。主光方向取自原生 Main Light Direction 节点并取反，得到从表面指向光源的方向。

**建议从第 10 组开始看发丝。** 先看 Dot Product 的预览，再顺着 One Minus、Saturate 找到两个 Power。指数 62 对应窄高光，9 对应宽高光。第 14 组用遮罩调节亮带强度。双击 Munin Hair 查看它与顶光、投影和发色的混合。回到主图，沿 Specular 和 Rim 两条线就能看到它们各自对最终发色的贡献。

| 主图分组 | 可以追踪的计算 |
| --- | --- |
| 01 底色与透明度 | BaseMap 的 A 依次乘以 Opacity 和 Visible，Cutoff 控制裁剪 |
| 02 法线与主光 | [MuninFrame](Shaders/Subgraphs/MuninFrame.shadersubgraph) 从 UV 和位置导数构建切线基，得到法线、双面朝向与发丝方向。主图计算光向和半角向量的点积 |
| 03–04 明暗分界 | 脸部混合头部朝向和法线受光。LightMask.R 偏移分界，Threshold 和 Softness 控制 Smoothstep，再按结果采样 ToonRamp |
| 05–06 MRA 与高光 | R、G、B 分别参与金属度、粗糙度、环境遮蔽。高光指数为 `2^(8 − 5 × Roughness)`，指数越大亮斑越窄 |
| 07 发影 | 世界坐标乘以投影矩阵。[MuninFringePCF](Shaders/Subgraphs/MuninFringePCF.shadersubgraph) 比较邻近九个深度值，主图用 Contact 缩放遮挡 |
| 08–09 边缘光与漫反射 | 视角遮罩的三次方和五次方控制宽、窄轮廓。[MuninStudio](Shaders/Subgraphs/MuninStudio.shadersubgraph) 提供冷暖光色。第 09 组混合主光、补光、色阶和 AO |
| 10、14 头发 | 双层各向异性高光经遮罩加权后进入 [MuninHair](Shaders/Subgraphs/MuninHair.shadersubgraph)，再与边缘光合成 |
| 11 衣料与配饰 | [MuninWardrobe](Shaders/Subgraphs/MuninWardrobe.shadersubgraph) 区分布料、帽毡、皮革、披风和背饰。内部的 [MuninMetal](Shaders/Subgraphs/MuninMetal.shadersubgraph) 用反射向量构造金属亮带 |
| 12–13 皮肤与眼睛 | [MuninSkin](Shaders/Subgraphs/MuninSkin.shadersubgraph) 包含鼻尖淡化、腮红和肤色混合。[MuninEyes](Shaders/Subgraphs/MuninEyes.shadersubgraph) 包含虹膜焦散、眼神光与眼白 |
| 15 丝袜 | 观察视线与法线点积的 3.6 次方如何影响透色、高光和轮廓 |
| 16–17 输出 | Mode 选择材质，Exposure 调节曝光。[MuninInspect](Shaders/Subgraphs/MuninInspect.shadersubgraph) 在最终颜色和调试通道间切换 |

模型包内没有游戏端 Shader、材质实例参数或 GPU 帧数据。通道解释与光照系数依据贴图和游戏截图近似还原。

### 调试视图

| 视图 | 观察内容 |
| --- | --- |
| Beauty | 最终颜色。切换 Ink 可比较描边前后效果 |
| Albedo | 颜色底图，眼睛高光单独加色 |
| Normals | 世界空间法线。法线贴图按线性 RGB 读取，NormalY 默认 -1，可改为 1 对比凹凸 |
| Band | 主光明暗分界。Threshold 控制位置，Softness 控制宽度。脸部混合头朝向与表面法线 |
| MRA | 查看原始 RGB。尝试按金属度、粗糙度和环境遮蔽解释，PackedWeight 控制影响 |
| Mask | LBMask 的原始 RGB。用红通道轻微偏移色阶和发丝亮度 |
| Detail | 头发各向异性、面部高光或瞳孔焦散。未绑定纹理的槽显示默认白色 |
| Shadow | 朝主光投影的原始遮挡，白色表示受遮挡。Beauty 中只有脸、头发和眼部接收这层阴影 |

在 [MuninBuilder](Editor/MuninBuilder.cs) 的 BuildSlot 中查看每个材质的默认参数。Mode 0–9 依次对应衣料和配件、脸、头发、皮肤、丝袜、虹膜、平色层、眼神光、衣带和眼白。Mode 10–14 分别处理帽毡、皮革、披风、背饰和金属配件。纹理路径按原包命名保留。未确认 UV 对应关系的 Equip01 和 Hair02 贴图留作对照。

[MuninPasses](Rendering/MuninPasses.shader) 只包含 Ink 和 FringeDepth 两个 Pass。Ink 通过共享骨架的第二个蒙皮渲染器绘制描边，细发丝在低分辨率下可能出现断线。[MuninFringe](Scripts/MuninFringe.cs) 调用 FringeDepth，从主光方向绘制刘海、长发与帽子，用 768 × 768 的单通道纹理记录最近深度。角色着色时做九点比较，Contact 控制投影强度。该投影面向单角色展示。

## 编辑器工具

在 **Tools → Silver Palace** 菜单中可使用以下工具。

- **Validate Showcase** 检查材质、骨骼、形变、摘帽联动和眨眼时的顶点位移。
- **Capture Study** 将当前效果的三种构图及侧背面对照保存到项目的 `Temp` 目录。
- **Build Showcase** 重建展示场景、预制体和材质。主光会恢复脚本默认值，即水平 41°、仰角 22°。如需保留手工调校，先另存副本。
