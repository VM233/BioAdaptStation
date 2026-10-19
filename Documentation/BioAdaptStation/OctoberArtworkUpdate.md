# 10 月 19 日美术与步数限制接入

来源：[Figma 更新素材区 23:404](https://www.figma.com/design/NKjFS7TDmci0vFabV5HN8A/Untitled?node-id=23-404)。本轮开始前，完整工作区已提交并推送到 `main`：`ab87b9d9090047f2f31708985adeacb661566e2b`。之后的本轮修改保留在工作区。

## 界面流程

- 首页提示保留明暗闪烁；按键或点击后展开新工作、继续工作、退出三个美术按钮。
- 新工作依次播放欢迎、适配因子、BOBO 与 GOGO 三张完整开场图，每张分别计时：前 1.5 秒不能跳过，1.5～3 秒按任意键进入下一张，满 3 秒自动进入下一张；第三张结束进入第一关教学。使用未缩放时间，提前按住按键不会在解锁后自动跳页。
- 教学改为八张完整 PNG，按移动、旋转交换、适配波、任务回顾、鱿鱼、家庭、孢子、涌入的顺序阅读。第一关自动展示前四页；首次出现特殊机制的关卡仍由 `Tutorial Guides.asset` 控制。
- 教学保留点击翻页、上一页、关闭，以及 Enter、Space、左右方向键。开场隐藏手动翻页按钮且不回退；通关 CG 保留箭头按钮、Enter、Space、左右方向键及短暂防连按时间。
- 普通胜利继续到下一关；第九关胜利的箭头进入通关 CG，CG 最后一步返回首页。失败提示区分步数耗尽和小孩走失，重试按钮重置本关。
- 菜单、翻页和结算继续使用固定命中区域与弹性视觉反馈。关闭模态窗口时屏蔽本帧棋盘输入，避免翻页的按键穿透为交换。

## 步数

| 关卡 | 上限 |
| --- | --- |
| 1 | 8 |
| 2 | 10 |
| 3 | 12 |
| 4 | 12 |
| 5 | 24 |
| 6 | 45 |
| 7 | 30 |
| 8 | 30 |
| 9 | 10 |

`Levels.json`、九个 `LevelAsset` 与原型导入工具同步记录上限；运行时由 `LevelDefinition.MoveLimit` 传入领域规则。自定义关卡可设为 0，表示无上限。

一次有效交换消耗一步，选框移动、旋转、被拒绝的交换与忙碌时的确认均不消耗。每步先完成适配、特殊乘客、涌入及家庭结算；未触发家庭失败时，适配完成优先判胜，否则在用完上限后失败。重开与切关重置计数。

`SessionSnapshot` 提供 `MoveLimit`、`HasMoveLimit`、`MovesRemaining`、`Failure`；HUD 显示行动步数的已用值和上限，剩余两步时变色。`SessionFailure` 区分 `ChildLost` 与 `MoveLimit`，表现层不解析失败文字。

## 资源与模块

`UI/Story` 保存三张开场图和通关 CG；`UI/Tutorial` 保存八张完整教程；`UI/Home` 保存新菜单、带中文副标题的新版 Logo 和应用图标；`UI/Results` 更新拆出的失败角色并加入两张失败气泡。应用图标已配置给项目默认图标。

教程统一为 3840×2160，保持可见纸张共同原点，第二页额外的透明上边距被消除；菜单按钮统一为 940×400，按共同中心对齐，不拉伸画面。旧棋子及动画的共同画布保持原有规范。重复的首页背景、结算纸张、边框、动作底板和失败底图复用既有资源；旧教程拼装底图由完整页替换。布局预览、宣传图与概念图未导入运行资源。

新增 `UI/Story/Opening Story.prefab` 与 `UI/Story/Ending Screen.prefab`，整体为 13 个独立嵌套 prefab。`StationIllustrationSequence` 只管理图片序列并发出完成事件；`StationTutorial` 只管理图页并发出完成事件；`StationHomeMenu` 只管理首页的提示与菜单状态。`StationScreenFlow` 负责页面切换、暂停和流程衔接。

`StationPresentationBinding` 只注入棋盘、电视和动效上下文。教学与剧情的独立 prefab 不引用游戏宿主，不需要 `StationTutorial.Bind`。`StationArtworkScreensAuthoring` 单独负责美术页面生成，常规仪表和设置仍由 `StationInterfaceAuthoring` 负责。

## 继续工作

`CampaignProgress` 使用独立 PlayerPrefs 键保存当前关卡、种子和有效交换记录。完成交换、重开/切关、回首页、程序暂停或退出时保存；选择新工作或进入最终 CG 时清除。

同次运行直接恢复当前棋盘；重新运行后通过 `GameController.RestoreLevel` 重放领域命令恢复棋盘、技能计时、涌入队列和步数，不播放旧动画。恢复时若记录非法则取消该存档。没有存档时禁用继续按钮。

`GameController.AcceptedSwaps`、`SessionSeed` 和 `CommittedSnapshot` 是存档读取接口，棋盘与 UI 不负责存储。存档以当前关卡配置为基础，不承诺跨关卡内容修改兼容。

## 交接边界

初次接入时按用户安排只修改代码、配置和资源，未运行验收或构建。随后用户授权编辑器内启动验收并修复，现已完成原生键鼠、规则、运行回归与三种视口实拍；结果及边界见 [OctoberEditorAcceptance.md](OctoberEditorAcceptance.md)。本轮始终没有打包或更新试玩包。

需要按生成规则重新接入时，在 Edit Mode 使用 `Bio Adapt Station/Apply Updated Screen Artwork`。该入口导入 UI 图片并保存独立 prefab；日常手工调整应直接编辑对应 prefab，避免重新生成覆盖布局。
