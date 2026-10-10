# 棋盘外框流动与弹性反馈

日期：2026-10-10。

此前 BoardAmbientMotion 只移动和缩放整个棋盘，ChalkSurface 的外框轮廓使用固定波形，没有本地时钟。现在 Hand Drawn Frame 上独立的 BoardFrameMotion 为 shader 提供时间与弹簧位移，四条边和内轮廓持续起伏；交换、适配和涌入会产生弹性回弹。原有手绘厚边、柔光和无文字界面保留。

外框只订阅会话快照，不改变棋盘 Transform、格子布局或规则。暂停同时冻结时钟与弹簧；重开和切关清空旧冲量。子 agent 指出的同步切关旧快照重入已在真实渲染测试中复现并修复，入口会丢弃非当前快照。现有 prefab 已绑定组件，重建和定向迁移菜单均支持该绑定。

关闭整体漂移、隐藏格子后采集两张 1920×1080 Camera 渲染，对每条边扫描 41 条线：

| 边缘 | 平均轮廓位移 px | 最大轮廓位移 px |
| --- | --- | --- |
| 上 | 4.366 | 10 |
| 下 | 4.805 | 11 |
| 左 | 4.976 | 10 |
| 右 | 5.268 | 11 |

完整 Play Mode 34/34 通过，62.98 秒。新增四项通过实际像素轮廓验证四边形变、暂停后逐像素一致、同一时钟下交换回弹和同步切关清除旧冲量。子 agent 最终只读复核通过；Editor 和 Player 的操作与测试由主 agent 执行。

预览为真实 Camera 连续渲染的 64 帧，1280×720，间隔 120ms，裁切到棋盘区域。录制全程关闭 BoardAmbientMotion，棋盘位置、缩放、旋转前后相同，仍为零行动。动图见 Evidence/board-edge-motion.gif，隔离帧和具体结果见 Evidence/frame-motion.json。

Windows x64 Release 已更新，构建 Succeeded，错误 0、警告 1。Player 实际采样 30.04 秒，窗口截图成功；验收工具在采样后结束进程。程序位于 Builds/BioAdaptStation/BioAdaptStation.exe。
