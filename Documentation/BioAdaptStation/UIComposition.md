# 界面组合与屏幕适配

主入口仍为 `Assets/GameResources/Prefabs/UI/Board/Board Module.prefab`，保留原 GUID 和场景连接。所有图形来自下列嵌套 prefab，主入口负责会话、流程控制、Canvas 与依赖连接。美术修改直接打开对应资源；无需在主入口里修改所有页面。

下列路径相对于 `Assets/GameResources/Prefabs`。

| 资源 | 职责 |
| --- | --- |
| `Environment/Station Backdrop.prefab` | 铺满屏幕的星空 |
| `Environment/Station Scenery.prefab` | 星球与霓虹线缆 |
| `UI/Board/Board Surface.prefab` | 棋盘格、外框、输入与棋盘动效 |
| `UI/HUD/Station HUD.prefab` | 左侧仪表、百分比、行动次数、电视序列 |
| `UI/HUD/Station Toolbar.prefab` | 设置、暂停、问号和重开按钮 |
| `UI/HUD/Influx Preview.prefab` | 五行预告与剩余步数；嵌套在工具栏中 |
| `UI/Home/Home Screen.prefab` | 首页背景、新标题、闪烁提示和新工作/继续/退出菜单 |
| `UI/Settings/Settings Screen.prefab` | 设置窗口 |
| `UI/Pause/Pause Screen.prefab` | 暂停窗口 |
| `UI/Tutorial/Tutorial Screen.prefab` | 八张完整教程图及翻页、关闭 |
| `UI/Results/Result Screen.prefab` | 结算图形及下一关、CG 或重开按钮 |
| `UI/Story/Opening Story.prefab` | 三张开场剧情与翻页 |
| `UI/Story/Ending Screen.prefab` | 通关 CG 与回首页 |
| `Audio/Station Audio.prefab` | 总音量、双通道背景音乐与教学提示音 |

`Organism.prefab` 继续独立复用。以上为实际连接的嵌套 prefab；主入口没有另存一份内联 UI 图形。

## 连接

`StationPresentationBinding` 在会话组件启用前注入 `GameController`，负责棋盘输入、外框动效、待机动效、电视及音频的上下文连接。独立教学和剧情页面只发出完成事件，由 `StationScreenFlow` 订阅；音频模块通过运行时 `Bind` 读取会话和页面，独立资源均不保存指向主入口的控制器引用。

窗口的 `StationWindowActions` 只保存内部按钮和操作类型，并发出 `Requested` 事件；`StationScreenFlow` 负责订阅、响应与取消订阅。页面没有指向外部流程控制器的持久化 Button 回调。教程下一页、上一页、结算与首页按钮沿用各自负责组件的运行时监听。

`StationHud`、`StationSettings`、`StationInfluxPreview`、`TemporaryResultPanel` 作为组合层的 presenter，读取会话并连接对应嵌套视图；规则不依赖页面。更换页面时，在组合入口替换实例并重新连接 presenter 的字段即可。

## 布局

Canvas 使用 `Scale With Screen Size / Expand`，参考 1920×1080。背景与装饰容器拉伸到真实 Canvas。

- 大星球以右下角锚点、右下角 pivot 和零偏移贴合视口。
- 右上星球锚定右上；工具栏锚定左上。
- 棋盘锚定右侧中部，仪表锚定左侧中部。
- 首页开始提示直接锚定完整首页的右下角，右距 48、下距 24 个参考单位。
- 模态遮罩拉伸到全屏，纸张与内容居中。

界面层内部按 HUD、工具栏、胜败结算、首页、设置/暂停/教学窗口、开场与通关剧情排列。结算作为 `Station Interface/Temporary Results` 的独立嵌套实例覆盖玩法与仪表；首页和主动打开的模态窗口保留更高层级。此层级修改同时写入组合 prefab 和 authoring，后续生成保持同样顺序。

`Bio Adapt Station/Update UI Composition` 在 Edit Mode 更新布局与嵌套资产。此菜单会按照 authoring 配置重新布置界面；日常手工微调直接保存对应 prefab。重复执行时重用同一路径与 GUID，并保留嵌套连接。`Build Board Module` 是完整重建入口，已有手工布局时不要随意执行。

## 验证记录

资源隔离、嵌套引用、独立视口锚点与原有玩法、菜单回归的记录位于 `Logs/UIRefinement/prefab-*-results.json`。真实 Game View 尺寸检查和截图由 `Tools/bioadapt_layout_acceptance.py` 生成到 `Logs/UIComposition`，结束后恢复原 Game View 尺寸与临时测试分辨率列表。

截图库的文件路径相对于 authoring 资源根目录解析；验收脚本直接读取原生 Game View PNG 数据并保存到 `Logs`，避免把验收图片导入为游戏资源。

本轮 42/42 Edit Mode、47/47 Play Mode 和原生 Input System 键鼠烟测通过。真实视口 1280×720、1440×1080、2560×1080 下，大星球的右下角坐标均为 `(屏幕宽度, 0)`；首页提示边距按 Canvas 缩放保持一致，已人工核对首页、棋盘和教学实拍。独立锚点测试还覆盖 1080×1920。

Windows Release 构建任务 `2ffc98790a32` 成功，0 错误、C# 编译 0 警告，1 条既有 Pipeline 发行版自动化未启用提示。更新后的试玩包已启动检查 15 秒并由验收任务关闭；独立 Player 验证范围是打包与启动，完整交互来自 Editor Play Mode 和键鼠烟测。主模块 GUID 保留，11 个独立资源无缺失脚本或 Graphic 渲染组件。汇总和当前源码哈希见 [ui-composition-validation.json](Evidence/ui-composition-validation.json)。

上述结果为此前拆分验收记录。之后的胜败结算层级与动画期间选框输入修改，依用户要求不运行验证、不重新打包；当前源文件交由用户验收与构建。

10 月 19 日增加两个独立剧情页面，总数为 13 个。本轮仅执行素材导入和 prefab 写入，未运行验收、测试或构建；最新流程、资源规范和步数接口见 [OctoberArtworkUpdate.md](OctoberArtworkUpdate.md)。

10 月 19 日后续已获用户授权完成编辑器内验收并修复翻页箭头、字幕遮挡问题；当前 67 张运行图片、13 个独立嵌套 prefab。具体运行证据、用例复测和边界见 [OctoberEditorAcceptance.md](OctoberEditorAcceptance.md)。本次未打包。
