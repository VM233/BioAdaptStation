# Bio Adapt Station

Unity 2022.3.62f3，使用 URP 2D 与 Input System。打开 `Assets/Scenes/Main.unity` 进入 Play Mode 即可试玩九个关卡。

棋盘、感染反馈、弹性动效和临时结算面板已经接入。胜利后点击箭头进入下一关，失败或最后一关点击回转图标重玩。外围 UI 可通过 `IBioAdaptGame` 接入，详见 [棋盘接入](Documentation/BioAdaptStation/Integration.md)。

目录沿用 MarbleBattlers 的分类方式，只建立本工程实际使用的类别。

| 目录 | 内容 |
| --- | --- |
| `Assets/Scripts` | 玩法、配置类型、UI、动画、反馈、Editor 工具与测试 |
| `Assets/GameResources` | 关卡配置、材质与 prefab |
| `Assets/Shaders` | 手绘棋盘与生物 shader |
| `Assets/Scenes` | 试玩场景 |
| `Assets/Settings` | 渲染与工程设置 |
| `Assets/Plugins` | 第三方插件 |
| `Documentation/BioAdaptStation` | 设计约定、接入文档、验收与正式影像证据 |
| `Tools` | 可复用的关卡导入、Unity CLI 安装与烟测工具 |

[目录与命名约定](Documentation/BioAdaptStation/Structure.md) · [实现约定](Documentation/BioAdaptStation/Implementation.md) · [Unity CLI 使用](Tools/UnityTooling.md)

规则测试程序集为 `BioAdaptStation.EditMode.Tests`，运行交互测试程序集为 `BioAdaptStation.PlayMode.Tests`。可在 Unity Test Runner 中执行，或通过官方 Unity CLI 指定工程绝对路径执行。`python Tools/bioadapt_smoke.py` 验证真实键盘和鼠标输入，临时结果写入忽略版本管理的 `Logs/BioAdaptAcceptance`。
