# 生物适配站第 2 轮独立验收

日期：2026-10-10。审查对象为第 1 轮修复后的当前实现。本轮没有修改实现、资产或项目测试，没有调用 Unity CLI，没有改变运行中的 Editor 状态；只保存本报告。下面的行号对应发现问题时的源码。

## 结论

第 1 轮的家庭、禁用恢复、退场对象暂停与重开问题已有修复及复测证据。九关内容再次逐格核对一致，当前真实截图符合中间棋盘的制作范围与黑白概念方向。发现 2 项 P2，均涉及 UI 组员调用接口时的会话边界，修复后应补真实 Play Mode 回归再进入下一轮。

两项新问题通过读取原 Domain、Content、Runtime 源码，在独立 PowerShell 进程中使用 Add-Type 编译并调用公开方法复现。只为 Unity 的对象、协程启动和指针坐标转换提供最小替身，没有替换任何玩法或控制器逻辑。此证据确认调用顺序问题；不将替身执行表述为真实 Editor / Player 验收。

## 发现

### [P2] 选择事件中切关后，旧行动继续覆盖新关快照

位置：`Assets/Game/BioAdaptStation/Runtime/GameController.cs:120-122`；关联 `GameController.cs:177-179`、`GameController.cs:128-133`。

`TrySwap` 已计算旧会话的完整行动，然后调用 `UpdateSelection`，同步向外发出 `SelectionChanged`。如果教程或其他外部 UI 在这个回调中调用 `StartLevel` / `RestartLevel`，会话和 generation 都已经改变，但返回 `TrySwap` 后才读取新的 generation 启动旧 `TurnResolution`。旧行动因此通过版本判断，把新关的公开 Snapshot 和棋盘表现改回旧关；实际 session 仍属于新关，模型与表现出现分歧。

独立复现（行列为 0 起始）：

1. 使用当前第 1、2 关资产数据，启动第 1 关。
2. 订阅 `SelectionChanged`，首次观察到 `game.IsBusy` 为 true 时调用 `game.StartLevel(2)`。
3. 调用 `TrySwap((0,0), (0,1))`。
4. 回调内切关完成时 `Snapshot.LevelNumber == 2`，但 `TrySwap` 返回后又变为 `LevelNumber == 1`、`Moves == 1`；session 已是第 2 关。独立输出为 `accepted=True; levelInsideCallback=2; levelAfterTrySwap=1; movesAfterTrySwap=1; IsBusy=False`。

应在对外回调前捕获行动版本，并在回调返回后核对版本；只有仍属于当前会话时才开始播放。还需要在 `PlayResolution` 的结束 `UpdateSelection` 和 `RestoreCompletion` 的 `UpdateSelection` 之后验证版本，再发布旧行动的 `TurnResolved`，避免切关后收到旧完成事件。

建议真实回归：SelectionChanged 在行动开始和行动完成时分别切关/重开；断言新关 Snapshot、渲染棋子与 session 一致，而且旧关的行动完成或关卡结束回调不会泄漏。

### [P2] 重开前捕获的鼠标手势可以在新会话误计一步

位置：`Assets/Game/BioAdaptStation/Runtime/BoardInput.cs:60`、`BoardInput.cs:67-73`；关联 `GameController.cs:61-72`。

`BoardInput` 保存按下格、pointerId 与 hasPress，只在禁用组件或释放指针时清理。`RestartLevel` / `StartLevel` 不清理这些字段，指针释放时也不验证捕获属于哪次会话。因此鼠标按住棋子后，通过 R 开发快捷键或外部 UI 重开，随后拖动并释放，会把重开前的手势当作新关的交换，意外增加行动次数。切到其他关卡时也有相同风险。

独立复现：

1. 第 1 关对 `(0,0)` 调用左键 `OnPointerDown`。
2. 调用 `RestartLevel`，此时新会话 `Moves == 0`。
3. 将同一个 pointerId 的指针移到 `(0,1)`，调用 `OnDrag`、`OnPointerUp`。
4. 新会话发生交换，`Moves == 1`。独立输出为 `movesAfterRestart=0; movesAfterOldPointerRelease=1`。

应让指针捕获记录会话编号，并在移动/释放时验证；或在新关与重开通知时清理输入捕获。会话编号需要区分同一关的两次重开，单独比较关卡号不足以处理这个边界。还应覆盖 `PieceInspected` / `SelectionChanged` 同步回调内重开发生在指针按下过程中时的情况。

建议真实回归：分别覆盖按下后重开、按下后切关、按下回调内重开；旧指针释放后，新会话仍为零行动，下一次新按下可以正常交换。

## 第 1 轮修复复查

| 原问题 | 当前证据 |
| --- | --- |
| 家长仍在预告时孩子提前判负 | `FamilyRules` 区分 IsParentWaiting，独立重放种子 1 的阻塞列序列至第 7 步，得到 Playing、IsAwaitingParent=true、AwaySteps=0；当前 Edit Mode 结果通过对应测试。 |
| 家长适配没有同步预告孩子 | `BoardState.AdaptFamily` 同时更新棋盘与 Queue，独立重放种子 56 的四步序列，预告中同家庭孩子变为 Adapted、IsAdapted=true；当前 Edit Mode 结果通过对应测试。 |
| 禁用中断后完成和结算事件遗漏 | `interruptedTurn` 与 RestoreCompletion 补发最终快照和完成事件；当前真实 Play Mode 的 InterruptedLosingTurnReportsItsResultExactlyOnceAfterReenable 通过，并验证第二次启用不重复结算。 |
| 暂停与重开漏处理退场对象 | `BoardView.retiringPieces` 纳入暂停、重建与清理；当前真实 Play Mode 的 InfluxRetiringPiecesFreezeOnPauseAndDisappearOnRestart 通过。 |

独立补查了“家长确已离场”的相反边界：3×3 棋盘 `S T S / C T S / P S T`、涌入间隔 4、无新家庭/因子/鱿鱼，持续交换底部第 1、2 列。第 4 步家长离场后，孩子继续计步，第 7 步 AwaySteps=4、Status=Lost。等待家长的保护没有误免除真实离场风险。

## 内容、模块与表现复查

- 再次从原型 HTML 的 LEVELS 数据提取九关 mask 与 board，逐格比较 `Content/Levels.json` 和 `Level01–09.asset`，全部相同；有效格数依次为 36、22、31、44、60、44、56、64、64，influx 标记一致。
- 阅读原型输入、适配连锁、家庭、同时感染、队列生成与推进顺序，确认当前实现保留新版核心目标。已记录的异形推进与入场特殊乘客修正没有混入旧策划的等待区溢出失败。
- `Domain` 无 Unity 依赖，数据、规则会话、输入、表现、动效与音效分工明确；`IBioAdaptGame` 提供快照、检查乘客、选择、交换、关卡、暂停、拒绝、完成与结算事件。预告是只读快照，能够由其他组员绘制。
- `BoardModule.prefab` 内部引用完整；Canvas 的相机引用留给宿主场景，`Integration.md` 明确要求指定相机与 EventSystem，并说明嵌入已有 Canvas 时启用 TexCoord1 / TexCoord2。模块不创建左右 UI 或全局单例。
- 查看真实 `board-level01/03/05/07/09.png`、`board-wave.png`、`board-adapted.png`：黑白灰、不规则生物、厚边框、柔光与波纹可见；家庭字母、孢子与鱿鱼倒计时能区分，适配者保留原轮廓。选择框在跨关截图中有过渡形变，相关捕获仅等待一帧，不能据此把过渡帧当作最终格子尺寸错误。
- `PieceView` 具有欠阻尼弹簧、呼吸、速度倾斜、适配 punch 与进入/离场缩放，`BoardView` 具有选择框平滑运动和拒绝抖动。静态截图不能单独证明连续动画手感；本轮没有操作 Editor 观看连续帧。
- C# 与 shader 搜索未发现行注释或块注释；共用材质通过顶点通道携带单棋子状态，没有每格实例化材质。

## 本轮读取到的验证与剩余范围

- `Logs/BioAdaptAcceptance/editmode-results.json`：completed，32 项全部通过。
- `Logs/BioAdaptAcceptance/playmode-results.json`：completed，11 项全部通过。该结果覆盖鼠标真实表面射线、九关渲染、实际连锁、暂停、重开、禁用恢复，以及 SnapshotChanged 回调内切关；上述两个新发现未包含在这 11 项中。
- `Temp/pipeline_recompile_status.json`：completed，failed=false，errors=[]，compilationFailed=false。
- 新的原生 Input System 键盘测试源码已经存在，但本轮读取的结果文件仍为 11 项，不能在此报告中宣称新增键盘运行测试已通过。
- 尚未读取到 Windows Player 构建及独立运行证据；没有逐关完整通关。下一轮与主实现 agent 的最终验证需要补齐这些交付证据，并对两项新问题进行真实 Play Mode 复测。
