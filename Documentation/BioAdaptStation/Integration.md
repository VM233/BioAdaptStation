# 棋盘接入

## 直接试玩

打开 `Assets/Scenes/Main.unity`，进入 Play Mode，首页点击或按任意键开始。WASD 或方向键移动选择框，Space 旋转，Enter 交换。鼠标单击检查并选择乘客；相邻格拖动交换；双击选择格确认交换；右键旋转。左上工具栏提供设置、暂停、教程与重开，Escape 关闭当前设置或教程，再次按下切换暂停。

开始后先展示基础引导；第 2、3、5、7 关首次进入时自动展示对应新机制，关闭后继续。同一轮重开不重复弹出，问号可随时查看全部七页。`StationOnboarding` 管理自动触发，`Configurations/UI/Tutorial Guides.asset` 管理关卡与主题映射，`StationScreenFlow.RunStarted` 表示从首页开始新一轮。

Editor 与 Development Player 中，`[` / `]` 切换关卡，`R` 重开。这些是开发快捷键，正式发行 UI 通过接口操作。

## 给 UI 组员

`Assets/GameResources/Prefabs/UI/Board/Board Module.prefab` 是组合入口。根节点的 `GameController` 实现 `IBioAdaptGame`，包含关卡目录、规则会话与棋盘引用；棋盘、HUD、各窗口和背景是 11 个嵌套的独立 prefab，主组合保存控制器与连接。编辑入口、锚点和依赖绑定见 [UIComposition.md](UIComposition.md)。

模块 Canvas 使用 Screen Space Camera。放入其他场景后给它指定该场景的 UI Camera，并保证场景中有 EventSystem 与 InputSystemUIInputModule。在已有 Canvas 下接入时，可将 Board Panel 作为表现面板移入目标 Canvas，保持 controller、input 与 view 的序列化引用；给 Canvas 启用 TexCoord1 与 TexCoord2 附加通道，以传递生物形态和状态。

模块不创建全局单例，不接管 Time.timeScale。`StationScreenFlow` 负责首页、设置、暂停、教程与重开；`StationHud` 显示行动次数和剩余适配比例；`StationSettings` 将音量绑定真实音效通道并保存偏好；`StationTutorial` 读取当前规则生成七页教程。外围 UI 与棋盘职责分开。`TemporaryResultPanel` 使用新的结算美术：胜利后点击箭头调用 `NextLevel()`，失败或最后一关点击回转图标调用 `RestartLevel()`。它等本次行动播放完成才显示。

正式 UI 替换时禁用或删除根节点上的 `TemporaryResultPanel`，再删除 Canvas 下的 `Temporary Results`；玩法和事件不依赖这个面板。该组件与 `GameController` 分开，隐藏或重新启用模块后会从当前快照恢复，重开和手动切关会清除旧结算。

| 需要的数据或动作 | 接口 |
| --- | --- |
| 当前关卡、次数、适配率、结果 | `Snapshot.LevelNumber / Moves / AdaptationRate / Status` |
| 关卡标题和新版玩法说明 | `Snapshot.LevelTitle / LevelIntro` |
| 特殊乘客倒计时、家庭、哭闹与横纵适配 | `Snapshot.GetPiece(position)` 的 `Timer / FamilyId / AwaySteps / IsCrying / Horizontal / Vertical` |
| 家庭宽限与等待家长状态 | `Snapshot.ChildGraceSteps`、乘客的 `IsAwaitingParent` |
| 第 7–9 关预告 | `Snapshot.WaitingRows`，第 0 行为下一批，空位 `Id == 0` |
| 距下一次涌入 | `Snapshot.StepsToInflux` |
| 开始、重开、下一关 | `StartLevel(number) / RestartLevel() / NextLevel()` |
| 暂停及恢复 | `SetPaused(true / false)`，暂停含棋盘动画和输入 |
| 外围页面 | `StationScreenFlow.StartGame / ShowHome / OpenSettings / OpenTutorial / CloseModal / TogglePause / Restart` |
| 当前规则 | `GameController.Rules`，只读规则对象，供教程读取周期与宽限 |
| 外部教程控制选择 | `SetSelection / MoveSelection / RotateSelection / ConfirmSwap` |
| 点击乘客的说明面板 | `PieceInspected` |
| 数据刷新 | `SnapshotChanged`，每个表现阶段携带独立只读快照 |
| 一次行动播放完毕 | `TurnResolved` |
| 结算面板 | `LevelEnded`，只在行动结束后触发 |
| 禁止外部按钮重复操作 | `IsBusy` |
| 区分重开和切关前后的输入 | `SessionRevision`，新会话和禁用时递增 |
| 外部输入框、菜单占用键盘 | `BoardInput.KeyboardInputEnabled = false` |
| 锁定反馈或错误提示 | `SwapRejected` |

`NextLevel()` 仅在胜利且动画结束后前进，第九关返回 false。`StartLevel()` 可由关卡选择页直接指定关卡。启动新关或重开会取消旧动画；重开使用同种子恢复初始布局与预告。

数据与选择事件中可以重开或切关。旧行动和旧指针手势会被取消，不会继续修改新会话或发出旧结算。订阅组件应在启用时读取一次 `Snapshot` 并订阅事件，在禁用时取消订阅。

行动中或完成回调内隐藏棋盘后，重新启用会恢复权威终局并补发尚未送达的完成、结算事件；已经发出的事件不重复。

动画完成后先通知 `TurnResolved`，再通知空闲选择状态，最后通知 `LevelEnded`。组员可在完成或空闲选择回调中发起下一次行动；完成快照与恢复通知期间仍处于忙碌状态。

按 Enter 或拖动完成的有效交换才计步。失败、锁定、空洞、非相邻、暂停或忙碌请求均不会增加次数。适配者不消除、不掉落补充。适配后使用交付的绿色被适配乘客形象并锁定；家庭中提前适配的孩子在规则中暂时保留家庭身份，直到家长适配。

## 数据与美术调参

九个关卡是独立 `LevelAsset`，`mask` 为 0/1 方阵，`board` 为 V/F/S/T/A/Q/P/C/R。关卡目录 `Level Catalog.asset` 集中保存鱿鱼、孢子、涌入周期、孩子宽限与预告概率。数据不散落在表现代码中。

`Organism.prefab` 定义生物、行动圆点、家庭配对图案和横纵适配标记；棋盘没有编号、操作说明、字母、数字或结算文字。原有标题、说明、倒计时和家庭数值仍通过只读快照提供给外部 UI。

美术来源、角色映射、统一画布、动画去重与裁切还原见 [ArtIntegration.md](ArtIntegration.md)。`PassengerArtCatalog` 决定物种与状态图片，`PassengerArtView` 负责分层表现，`PieceView` 负责运动，`SpriteSequencePlayer` 负责电视序列。`Bio Adapt Station/Apply Figma Artwork` 在 Edit Mode 下更新已有资源绑定和外围 UI，不改九关配置。

`UI/Board/Board Surface.prefab` 是棋盘样式和布局编辑入口，组合中显示为 Board Panel。`BoardView.animationSpeed` 调整动作播放速度，弹簧、呼吸和游动由 `PieceView` 执行，棋盘缓慢起伏由独立的 `BoardAmbientMotion` 执行。Hand Drawn Frame 上的 `BoardFrameMotion` 单独驱动外框轮廓的流动和交换、适配回弹，`rippleAmplitude / rippleSpeed` 可调整幅度与速度；它不移动棋盘或改变格子布局。暂停同时冻结这些动效，待机运动不会改变选中格、布局数据或计步。共用 shader 材质经顶点数据区分每只生物，不实例化每格材质。`BoardAudioFeedback.volume` 可调或设为 0。

`Bio Adapt Station/Build Board Module` 根据导入的九关 JSON 重建资产和 prefab，适用于首次生成或明确需要重建时；美术在 prefab 上手工调整后不要再运行重建菜单。

`Bio Adapt Station/Update Board Presentation` 只迁移现有 prefab 的文字标记、待机动效与临时结算组件，保留棋盘、相机与生物主体引用；使用前保持 Editor 为 Edit Mode。Windows 烟测默认生成 Release Player，画面没有 Development Build 水印。

`Bio Adapt Station/Update Board Frame Motion` 仅安装或更新现有 prefab 的外框动效绑定，保留其他节点与引用。外框通过 `Configure(GameController, OrganicGraphic)` 接入会话，在启用时订阅快照、禁用时取消订阅；切关会清除旧弹簧，并忽略同步切关回调后残留的旧快照。

## 验证入口

规则测试程序集：`BioAdaptStation.EditMode.Tests`。真实棋盘运行测试程序集：`BioAdaptStation.PlayMode.Tests`。使用 Unity Test Runner 或当前官方 Unity CLI 执行，始终指定本工程绝对路径。实际 Game View 截图保存至 `Logs/BioAdaptAcceptance`。
