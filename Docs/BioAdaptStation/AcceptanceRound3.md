# 生物适配站第 3 轮独立验收

日期：2026-10-10。本轮仅审查当前实现、原始附件和实际验证产物，没有修改实现、资产或测试，没有调用 Unity CLI，没有改变 Editor 状态；只新增本报告。独立规则检查直接编译当前 Domain C# 源码，没有使用规则替身。

## 最终结论

当前中央棋盘模块可以交付其他 UI 组员接入。新版九关内容、核心规则、公开接口、职责分离和黑白表现符合本次制作范围。三轮发现的问题已修复并复查；本轮的完成回调禁用恢复、选择回调自动续步均有真实回归通过。最终规则测试 32/32、Play Mode 18/18、原生 CLI 键鼠烟测和 Windows 构建/短时独立运行均通过，未发现未关闭的游戏实现缺陷。

验证范围包括规则、内容、运行接口、实际渲染与一次独立 Player 启动；没有逐关完整通关，没有以静态截图代替连续动画手感或音效试听。

## 第三轮发现

### [P2] 完成回调内禁用棋盘，恢复后终局事件遗漏

发现时位置：`Assets/Game/BioAdaptStation/Runtime/GameController.cs:145-148`，关联 `OnDisable:55-57`、`OnEnable:45-49`。

行动播放完毕时先将 `IsBusy=false` 并清空 `activeTurn`，然后发出选择和 `TurnResolved` 回调。外部 UI 如果在这个完成回调内禁用模块，`OnDisable` 不会再记录 `interruptedTurn`，却会递增 generation。回调返回后版本判断因此跳过 `LevelEnded`。重新启用时仅重建最终棋盘并显示结果效果，未补发关卡结束事件，其他组员订阅的结算窗口可能永远收不到终局通知。完成时的 `SelectionChanged` 回调禁用同样受这个清理顺序影响。

可复现序列（行列为 0 起始）：第 3 关先交换 `(3,1) ↔ (3,0)`，再执行两次 `(5,1) ↔ (5,2)`；订阅下一次 `TurnResolved`，在回调中调用 `game.gameObject.SetActive(false)`；执行第三次 `(5,1) ↔ (5,2)` 产生第 4 步判负，随后启用模块。发现时的代码会恢复 `Snapshot.Status=Lost`，但 `LevelEnded` 的计数仍为 0。本轮最初依据确定代码路径提出，随后真实 Unity 回归覆盖了这一序列及选择回调禁用。

恢复应保留尚未发出的完成/结算通知，且已发出的通知不能因反复启用而重复。切关或重开明确取消旧会话，仍应抑制其旧结算。

修复复查还发现：如果完成时的 `SelectionChanged` 自动启动下一步，旧行动不能在身份验证前改写新行动的“完成已通知”标志，否则新行动的 `TurnResolved` 会被跳过。

两项均已关闭：当前控制器保持 activeTurn 到通知完成，禁用时保留尚未通知的结果，并分别记录已发通知；恢复时保持 busy 到快照回调结束。完成通知按 TurnResolved、最终 SelectionChanged、LevelEnded 顺序发出，每个回调前后核验 generation 与行动身份。旧行动不能修改新行动标志。最新真实回归 `HidingTheBoardInsideCompletionCallbacksDoesNotLoseOrRepeatTheResult` 与 `ACompletionCallbackCanStartAnotherTurnWithoutLosingItsRecovery` 通过，覆盖两个回调中禁用/恢复，两个回调中自动续步后在第二步禁用/恢复，并验证事件只发一次、Moves=2 与 TurnResolved=2。

## 来源与资产

- 直接读取用户提供 zip 的 `index.html`，其 SHA-256 与 `Content/Levels.json.sourceSha256` 一致。
- 从 HTML 独立提取九关 title、intro、mask、board、influx，与 JSON 逐项比较一致；九个 `LevelAsset` 的棋盘、空洞与涌入标记也逐项一致。有效格数依次为 36、22、31、44、60、44、56、64、64。
- 检查 prefab、关卡资产和共用材质中的 194 处内部/外部引用，均能解析。Main 场景保存了 Board Canvas 的相机覆盖与 Input System UI 模块；构建入口为 Main。
- 棋盘 Canvas 使用附加通道 3，即 TexCoord1 与 TexCoord2，单只生物状态通过顶点参数传入共用材质。独立 prefab 的相机由宿主指定，`Integration.md` 明确给出接入条件。
- 没有混入旧版大块头、固定小孩或等待区溢出失败，也没有制作左右 UI、BOBO、主菜单或结算弹窗。原型的异形地图推进与入场特殊乘客缺陷修正已在实现说明中单独记录。

## 规则与模块

- 核对交换、家庭刷新、整线连锁、家庭刷新、鱿鱼换位、孢子批量感染、涌入、家庭统一计步与胜负的实际调用顺序。
- 核对混合适配性三连、空洞中断三连、整线波越过空洞、行列各触发一次、已适配者锁定、孩子提前适配仍保留家庭身份、家长连同在预告中的孩子一起适配。
- 核对家长尚未入场的等待保护、真实离场后的四步判负、重逢清零，鱿鱼仅交换 3×3 内可移动乘客，孢子横纵双向、同时感染及出生行动不重复计时。
- 核对按有效列推进、出口孢子阻塞、保留部分消费预告、五行显示、无新孢子、涌入后继续连锁，队列不计入当前棋盘胜利目标。
- Domain 无 Unity 依赖，内容、会话、输入、棋盘、生物、特效和音效分工明确。快照与表现帧对外只读；原生输入、表现播放和规则推进没有混入左右 UI。
- `IBioAdaptGame` 提供关卡、重开、下一关、选择、检查、交换、暂停、拒绝、行动完成和结算接口。新补的标题、说明、家庭宽限与等待状态足以供其他组员绘制对应 UI。
- 第二轮的旧选择回调切关污染与跨会话指针释放已由版本检查处理，开始/完成回调和新手势恢复都有真实回归。`StartLevel` 在同步暂停/选择回调后也检查会话版本。
- C# 与 shader 搜索未发现行注释或块注释；没有全局单例、`DontDestroyOnLoad` 或接管 `Time.timeScale`。

## 独立规则执行

在独立 PowerShell 进程中以 Add-Type 编译原 Domain 文件，使用九关各 3 个种子共 27 个会话，执行 595 次有效行动，检查 1887 个表现帧。以下状态约束全部通过：有效行动只加一步，空洞始终为空，棋盘与预告 ID 唯一，乘客与适配计数一致，特殊乘客计时范围正确，等待家长状态不同时哭闹，预告显示五行，旧快照不会随后续行动改变。

这属于原规则源码的独立执行，不表述为真实 Unity runtime，不构成九关逐关通关证明。

## 已读取的运行与表现证据

- `Logs/BioAdaptAcceptance/editmode-results.json`：completed，32 项通过，0 失败、0 跳过。
- `Logs/BioAdaptAcceptance/playmode-results.json`：completed，18 项通过，0 失败、0 跳过，运行 29.63 秒。包括九关渲染、实际连锁、原生 Input System 键盘事件、实际 UI 射线/拖动、暂停、重开、禁用恢复、事件切关、旧指针取消、配置宽限显示、胜利结算、末关下一关关闭，以及本轮完成通知/续步的真实回归。
- `Temp/pipeline_recompile_status.json`：completed，failed=false，compilationFailed=false，errors=[]。
- 查看实际 `board-level09.png` 与 `board-adapted.png`：制作范围为中央棋盘；厚边框、灰色手绘格、白色柔光生物、倒计时、家庭标识、鱿鱼与孢子轮廓均可见。适配者保留轮廓并变亮，波纹与选择框可见，左右留空。
- `native-input-results.json` 的 success=true：Space 后方向改变、Moves=0；Enter 后 Moves=1、AdaptedCount=3；W 后选择移动且 Moves 仍为 1；原生鼠标相邻格拖动后 Moves=2、IsBusy=false。鼠标是独立 Input System 测试设备，输入经实际 UI 模块处理，没有直接调用游戏交换作为拖动证据。查看 `cli-gameview.png`，棋盘确实渲染在该运行状态中。
- 主实现 agent 修复了嵌入 Pipeline 在 Editor 输入阶段采样鼠标状态、使 Player 下一帧丢失按住状态的问题，改为在 Player 输入更新前采样并排队。烟测使用官方 CLI 和原有 transport；本轮仅阅读相关代码与产物，没有调用 CLI。
- 源码具有欠阻尼形变、进入/离场缩放、呼吸、速度倾斜和适配 punch；真实暂停回归覆盖棋子与退场对象。静态截图不能单独证明连续动画或听觉手感，本轮没有观看现场连续帧或试听音效。

## Windows Player 证据

- 独立读取 `Logs/BioAdaptAcceptance/build-results.json`：任务 status=succeeded，build.result=Succeeded，totalErrors=0，totalWarnings=1，构建耗时 171.57 秒，总大小 124793360 字节。
- `Builds/BioAdaptStation/BioAdaptStation.exe` 实际存在，运行结果 success=true，sampleElapsedSeconds=8.06，terminatedAfter=true，exitCode=-1。程序由测试流程在采样后主动终止；该结果证明短时独立启动和运行，不能作为自然退出证明。
- 独立查看 `player-window.png`：1302×776 实际 Windows 窗口截图，中央棋盘、选框、生物、因子与手绘灰白材质正常渲染，左右保持空白，没有停在启动画面。
- 独立读取 `Player.log` 共 57 行，未发现 Exception、Assertion failed、Shader error、NullReference、MissingReference 或 ERROR。Odin 的两段堆栈是初始化信息日志，没有据此当作异常。
- 唯一构建警告来自既有 Pipeline 没有 RuntimePipelineConfig：`PipelineRuntimeBuildProcessor.cs:73` 明确说明 Player 中停用 Pipeline。Editor CLI 烟测已正常执行；游戏本身不依赖 Player 远程 CLI，实际窗口和日志无游戏错误。本次没有为消除这个提示而开启 Player 远程服务。

## 保留的验证限制

- 没有逐关完整通关或穷尽关卡解；当前验证不能宣称九关均已人工通关。
- 原生 CLI 键鼠操作属于 Editor Play Mode；Windows Player 证据是独立启动、8 秒运行、日志和窗口渲染，未在独立 Player 中重做全部交互测试。
- 静态截图与源码/暂停回归支持表现实现，不能代替人工连续观看动画、试听音效或长期性能采样。
- 左右 UI、BOBO、剧情、菜单与结算弹窗按用户分工留给其他组员，其完整成品体验不在本轮棋盘模块验收中。
