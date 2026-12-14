# 昭阳·金乌「毛绒派对」

[展示场景](Scenes/JinwuPlushParty.unity) · [角色主图](Shaders/JinwuPlush.shadergraph) · [绒层控制](Scripts/JinwuPlushLayers.cs) · [光照与覆盖率](Shaders/JinwuLighting.hlsl)

打开 [JinwuPlushParty 场景](Scenes/JinwuPlushParty.unity) 可以从正面观察角色和配套道具。两臂已在骨架上摆平，网格保留原始绑定矩阵、蒙皮权重和 56 个表情形变。场景与[预制体](Prefabs/JinwuPlushParty.prefab)都使用静态 T Pose。

![Unity 场景实拍](../../../docs/images/jinwu-plush-party.png)

## 观察材质

建议先关掉 **Show Fur** 看基础表面，再打开绒层，沿 `JinwuShell` 和 `JinwuCoverage` 两条路径对照同一个 `_Shell` 值如何影响顶点位置和像素覆盖率。编辑模式下就能切换。

- 选中场景根对象 **Jinwu Plush Party**，切换 **Jinwu Plush Layers → Show Fur**，对比帽沿、拖鞋和道具的轮廓。身体的 `body02/03/04` 与道具的 `weapon01_02/03` 各使用 12 层外壳。基础表面和外壳共用材质，逐层变化的 `_Shell` 同时控制法线外扩距离与噪声裁切。
- 旋转 **Key Light**，观察脸部 SDF 阴影和发丝高光。打开[运行时 Shader Graph](Shaders/JinwuPlush.shadergraph)可沿主光、Ramp 采样、毛绒覆盖率三条连线检查输出。四个 Custom Function 的实现位于 [JinwuLighting.hlsl](Shaders/JinwuLighting.hlsl)。
- 打开 [OriginalMaterials](OriginalMaterials) 里的同名 JSON，可核对每个材质的原始贴图槽、缩放偏移、参数值、资源包和 Path ID。同名异图保留独立文件，例如刘海与后发的 Base 图。

## 资源来源与还原范围

资源取自本机 PC 客户端 `v5.3.6 / build 332`。从资源清单中的 `comchar/char/117001ui_tpose.ys` 出发，按对象引用解析角色、道具和共享贴图。工程保存了 9 个原始网格、15 份原材质记录、40 张二维贴图和 2 个反射 Cubemap。额外的两个网格用于单独绘制绒层子网格。

15 个运行时材质均绑定本项目的 URP Shader Graph。光照分段、反射强度、眼部高光和绒层采样为学习用的视觉重建。预览使用此场景的定向光与正交相机。
