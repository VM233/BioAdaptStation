# 生物适配站第 1 轮独立验收

日期：2026-10-10。审查对象为本轮开始时的实现；下述问题保留修复前的路径和行号，后续修复与复测由主实现 agent 执行。本轮没有修改实现、资产或测试，没有调用 Unity CLI，没有改变运行中的 Editor 状态。只额外保存本报告。

## 结论

九关布局、传播顺序和主体模块已实现，原型的异形地图与入场特殊乘客问题也有明确修正。当前尚有 1 项 P1 与 3 项 P2，需要修复并复测后进入下一轮。两个家庭问题均通过直接编译当前 Domain 源码、调用公开会话 API 独立复现；两项表现/生命周期问题由明确代码路径确认，尚未在 Editor 内执行复现。

## 发现

### [P1] 家长尚在预告区时，先入场的孩子会在下一次涌入前判负

位置：`Assets/Game/BioAdaptStation/Domain/FamilyRules.cs:13-22`，关联 `BoardState.cs:86-94`、`InfluxRules.cs:19-23`。

家庭跨越相邻两列，一列被出口孢子阻塞时，另一列仍会取走该行乘客。孩子先入场而家长仍留在队列时，`TryFindFamily` 只搜索当前棋盘，直接把孩子认定为离家并计数。默认涌入间隔是 4 步、走失阈值是超过 3 步，因此尚不可操作的家长没有入场机会，孩子便在下一次涌入前判负。这与“家庭成对进入”的模型约定不一致，也不能用普通家庭离场后的风险处理来覆盖。

独立复现（行列为 0 起始）：

- 3×3 全有效棋盘：`S T S` / `S T S` / `R S T`。
- `RuleSettings(squidInterval:99, sporeInterval:99, influxInterval:4, previewRows:5, childGraceSteps:3, factorChance:0, squidChance:0, familyChance:1)`，种子 `1`。
- 持续交换 `(2,1) ↔ (2,2)`。
- 第 4 步：家庭 1 的孩子进入 `(0,1)`，`IsCrying=true`、`AwaySteps=1`；其家长仍在 `WaitingRows` 的第 0 列。
- 第 5、6、7 步分别计为 2、3、4；第 7 步 `Status=Lost`，家长仍在预告区，从未进入棋盘。

应区分家长尚未入场与家长已经离场，或保证家庭作为一组进入。需要保留原本“家长真正离场后，在场孩子仍会判负”的修正。

### [P2] 先入场的家长完成适配，留在预告中的孩子没有同步适配

位置：`Assets/Game/BioAdaptStation/Domain/AdaptationRules.cs:58-60`，关联 `BoardState.cs:58-61`、`FamilyRules.cs:13`。

与上一项相反，孩子所在列被阻塞、家长先进入棋盘时，家长适配只查找棋盘中的孩子。队列中的同家庭孩子仍保持未适配状态，而家长已被改成 `Kind=Adapted`。孩子后续入场时，家庭检查又只查找 `Kind=Parent`，不能识别仍然携带 `Appearance=Parent`、`FamilyId` 的已适配家长。仅增加“家长仍在队列时不计数”的修正无法解决此问题。

独立复现：

- 5×5 全有效棋盘，前四行均为 `S T S T S`，末行为 `R T S T S`。
- 与上一项相同的间隔参数，改为 `factorChance:1, squidChance:0, familyChance:1`，种子 `56`。
- 首行预告为家庭 1 的孩子在第 0 列、家长在第 1 列，第 2–4 列均为因子。
- 连续 4 次交换 `(4,3) ↔ (4,4)`。涌入后首行三因子触发适配波。
- 实际结果：棋盘中家长 `Kind=Adapted`、`Appearance=Parent`、`FamilyId=1`、`IsAdapted=true`；预告中的孩子仍为 `Kind=Child`、`IsAdapted=false`。

家长适配应在家庭状态中持久记录并同步自己的待入场孩子，或直接更新队列中的该孩子。复测还应覆盖家长在孩子入场前离场的情形。

### [P2] 禁用中断表现后丢失行动完成和关卡结束事件

位置：`Assets/Game/BioAdaptStation/Runtime/GameController.cs:40-47`，关联 `GameController.cs:126-127`。

`session.Swap` 在表现开始前已计算完整个行动。禁用时控制器停止播放并把 `Snapshot` 改为会话的最终快照，重新启用只重建棋盘，没有补发 `SnapshotChanged`、`TurnResolved` 或 `LevelEnded`。如果中断的是最后一步，恢复后棋盘已经处于 `Won/Lost` 且拒绝新行动，但其他组员通过事件接入的 HUD 和结算窗口无法知道这一步完成或关卡结束。

实际九关数据可用的复现序列：第 3 关交换 `(3,1) ↔ (3,0)`，再执行三次 `(5,1) ↔ (5,2)`。纯 Domain 验证显示这四步分别让同一孩子的 `AwaySteps` 变为 1、2、3、4，第 4 步变为 `Lost`。在第 4 次 `TrySwap` 被接受后、表现结束前禁用控制器所属对象，再启用；观察最终 `Snapshot.Status` 与上述三个事件。代码路径表明最终状态会恢复，完成/结算回调会遗漏。本轮未操作 Editor 执行此生命周期复现。

恢复应发布最终快照，且对被中断的已接受行动与终局补发一次完成/结束事件；反复启用不能重复结算。

### [P2] 离场棋子不随暂停冻结，重开也不能及时清理

位置：`Assets/Game/BioAdaptStation/Presentation/BoardView.cs:63-70`，关联 `BoardView.cs:44-45`、`BoardView.cs:77-78`、`PieceView.cs:60-75`。

涌入时旧棋子调用 `Retire` 后立即从 `pieces` 字典移除，但对象仍在 `piecesRoot` 下播放退场。暂停只遍历该字典，所以旧棋子继续移动、缩小并销毁；重开时 `Rebuild` 同样只清理字典内实例，会让未结束的旧棋子短暂留在重开的棋盘里。现有暂停用例只检查一只在场棋子，未覆盖退场对象。

复现方式：第 7–9 关触发第 4 步涌入，在退场动画刚开始后调用 `SetPaused(true)`，观察底部旧棋子是否继续运动；另在相同阶段调用 `RestartLevel()`，检查是否残留属于上一次会话的 `PieceView`。本轮由代码路径确认，未操作 Editor 执行此复现。可以独立追踪退场实例，或由表现层统一管理所有棋子对象的暂停和销毁。

## 已覆盖

- 逐格比较原型九关的 mask 和 board 与 `Content/Levels.json`，并与全部 `Level01–09.asset` 比较，九关均一致。有效格数为 36、22、31、44、60、44、56、64、64；第 7 关确有 8 个初始因子。
- 核对原型 `confirmSwap`、`resolveCascade`、`tickSquids`、`evaluateFamilyState`、`tickSpores`、`shiftMainBoard`，确认交换 → 家庭刷新 → 连锁 → 家庭刷新 → 鱿鱼 → 孢子 → 涌入 → 家庭一次计步 → 胜负的顺序。
- 核对混合适配性三连、空洞中断三连而不阻断已触发整线波、每轮每条线只触发一次、孢子横纵适配、同时感染且新生孢子不重复计时、鱿鱼 3×3 可移动乘客选择、种子来源、预告不可变快照与按列消费。
- 阅读 Domain 与 Play Mode 测试源码；核对编译状态 `Temp/pipeline_recompile_status.json` 为成功、无错误。
- 阅读本轮可见的 Play Mode 结果：`Temp/pipeline_test_status.json` 为 8 项、7 通过、1 失败。失败的是 L1 首次适配的断言 `AdaptedCount > 10`。通过纯 Domain 调用同一关卡与同一交换，确认原型布局此时只适配 3 人、只触发 1 条波，因此这是测试预期错误，不能据此认定传播实现错误。主实现 agent 已收到此结果，应修正断言并补充真实后续传播覆盖。
- 查看 `board-level01.png`、`board-level09.png`、`board-wave.png`：制作范围是中间棋盘，黑白、柔光、不规则生物与厚边框可见；第 9 关特殊生物与家庭标识可区分。
- 实现代码未发现 `//` 或块注释。Domain 无 Unity 依赖，内容、会话、输入、棋盘表现与特效具有明确文件职责；外部 UI 可通过 `IBioAdaptGame` 读取状态与接入事件。

## 本轮未覆盖

- 没有操作运行中的 Editor，因此键盘实机输入、双击/拖动手感、动画连续帧、音效和暂停/重开退场对象需要由主实现 agent 进行运行复测。
- 未读取 Windows Player 构建成功证据，也未启动 Player；构建与独立运行仍属于后续交付检查。
- 未逐关完整通关或进行关卡解的搜索；关卡初始内容一致不代表已证明九关所有玩法组合都可完成。
- 本轮读取到的测试结果属于当时的 8 项 Play Mode 运行；后续新增测试、修复与新的测试结果不在这份修复前报告中作通过宣称。
