# 目录与命名

## 代码

参考 MarbleBattlers，将第一方代码统一放在 `Assets/Scripts`，按职责分组。C# 类名、命名空间和现有五个程序集名称保持一致，资源移动保留 `.meta` 中的 GUID。

| 目录 | 职责 |
| --- | --- |
| `GameCore/Adaptation` | 纯 C# 棋盘、规则解析、会话数据与只读快照，属于 `BioAdaptStation.Domain` |
| `GameCore/Session` | `GameController` 与 `IBioAdaptGame`，负责会话、暂停、行动播放与对外事件 |
| `GameCore/Configurations` | 关卡与乘客美术目录的配置类型 |
| `UI/Board` | 棋盘布局、乘客图形、渲染数据与指针和键盘输入 |
| `UI/Results` | 可替换的临时结算面板 |
| `UI/Interface` | 首页、页面导航、暂停、设置、教程、HUD 和字形选择 |
| `Animations/Board` | 棋盘待机起伏与边缘弹性运动 |
| `Animations/Environment` | 电视序列播放与暂停 |
| `Animations/UI` | 按钮弹性反馈与窗口入场 |
| `Effects/Board` | 适配波、反馈粒子与行动音效 |
| `Effects/Audio` | 总音量、音乐淡入淡出和页面音频选择 |
| `Editor/Board` | 棋盘资产构建和更新菜单，属于仅 Editor 的 `BioAdaptStation.Editor` |
| `Tests/EditMode` | 规则和九关配置测试，属于 `BioAdaptStation.EditMode.Tests` |
| `Tests/PlayMode` | 真实组件、交互、结算、感染反馈及边缘动效测试，属于 `BioAdaptStation.PlayMode.Tests` |

`Assets/Scripts/BioAdaptStation.Gameplay.asmdef` 负责配置、会话与表现代码；规则、Editor 和测试目录各自使用独立 asmdef。目录分类不改变程序集依赖或对外接口。规则不依赖 Unity，临时结算与其他外部 UI 都通过会话接口接入。

## 资源

| 路径 | 内容 |
| --- | --- |
| `Assets/GameResources/Configurations/Levels` | `Levels.json`、`Level Catalog.asset` 与 `Level 01.asset` 至 `Level 09.asset` |
| `Assets/GameResources/Prefabs/UI/Board` | 组合入口 `Board Module.prefab`、棋盘 `Board Surface.prefab` 与棋子 `Organism.prefab` |
| `Assets/GameResources/Prefabs/Environment` | 全屏背景与屏幕边缘装饰，两个独立 prefab |
| `Assets/GameResources/Prefabs/UI/HUD` | 独立工具栏、状态仪表和涌入预告 |
| `Assets/GameResources/Prefabs/UI/Home、Settings、Pause、Tutorial、Results` | 各自独立的界面 prefab |
| `Assets/GameResources/Materials/Board` | 外框与反馈图形材质、乘客图片材质及对应 shader |
| `Assets/GameResources/Configurations/Art` | 物种、适配、家庭表情与感染特效映射 |
| `Assets/GameResources/Configurations/Audio` | 页面与关卡分组的音乐、教学音效映射 |
| `Assets/GameResources/Audios/Music、UI` | 四首背景音乐和教学弹出音效 |
| `Assets/GameResources/Fonts` | 随项目加载的蒙黑体字体文件 |
| `Assets/GameResources/Prefabs/Audio` | 独立音频模块，运行时接入会话和页面 |
| `Assets/GameResources/Images` | 按 Passengers、Environment、Animations、UI 分类的实际运行图片 |
| `Assets/GameResources/Atlases` | 统一画布的乘客图集 |
| `Assets/Scenes` | `Main.unity` 与场景的 `.meta` |
| `Assets/GameResources/Configurations/URP` | `Universal RP.asset`、`Renderer 2D.asset` 与 `Universal RP Global Settings.asset` |
| `Assets/Resources` | 需要按 Resources 路径加载的插件设置 |
| `Assets/Plugins` | 第三方插件原有目录、源码与元数据 |

未使用的旧 2D 场景模板及示例场景已删除，`Assets/Settings` 和 `Assets/Shaders` 根目录已移除。Unity 工程自身的设置位于根目录 `ProjectSettings`。

资源文件使用英文词组、单词间单个空格，例如 `Board Module.prefab`。C# 文件保持类名；程序集、插件、Unity 固定文件名和 shader 查找名称保持现有约定。新类别在需要时建立，避免空目录。

九关布局来源是 `Levels.json`；运行时读取 `Level Catalog.asset` 引用的九个 `LevelAsset` 和规则参数。`Tools/import_bioadapt_levels.py` 默认将新版试玩包解析到上述 JSON 路径。首次生成或明确重建时使用 `Bio Adapt Station/Build Board Module`；已有 prefab 的手工调参应使用编辑器正常保存，避免重新生成覆盖。

移动或重命名 Unity 资源使用 Project 窗口或 `AssetDatabase`，同时保留 `.meta`。不要复制出第二套相同关卡、材质或 prefab。接入入口和可替换组件见 [Integration.md](Integration.md)。

界面与音频以 14 个独立 prefab 嵌套组合；各界面和音频模块可直接打开编辑，主组合只保存会话、控制器、Canvas 和连接。边角锚点、依赖注入及具体路径见 [UIComposition.md](UIComposition.md)。

## 文档与临时产物

正式文档及精简验收结论放在 `Documentation/BioAdaptStation`。CLI 工具放在 `Tools`；临时截图、录像、逐帧导出、测试输出、运行回执、构建日志和一次性脚本写入已忽略的 `Logs`，不进入 `Assets` 或提交。本轮产物在发布前清理，正式字体、音频和其他来源素材保留。

`Library`、Unity 正在使用的 `Temp`、工程生成文件和 `Builds` 已由 `.gitignore` 管理。保留当前可玩构建与 Editor 缓存；已消费的输入解包副本、旧验收工作目录、逐帧截图和 Python 缓存可以清理。`TemporaryResultPanel` 是现有玩法接入组件，保留到正式结算 UI 替换。

本次迁移的验证结果与临时文件清理限制见 [OrganizationAcceptance.md](OrganizationAcceptance.md)。

新菜单、八页完整教程、三页开场、最终 CG、步数限制与存档接口见 [OctoberArtworkUpdate.md](OctoberArtworkUpdate.md)；该轮未运行游戏验收或更新试玩包。

10 月 19 日后续已获用户授权完成编辑器内验收并修复翻页箭头、字幕遮挡问题；当前 67 张运行图片、13 个独立嵌套 prefab。具体运行证据、用例复测和边界见 [OctoberEditorAcceptance.md](OctoberEditorAcceptance.md)。本次未打包。
