# 棋盘模块交付验收

日期：2026-10-10。打开 `Assets/Scenes/Main.unity` 进入 Play Mode，或启动 `Builds/BioAdaptStation/BioAdaptStation.exe`。操作与组员接入方法见 [Integration.md](Integration.md)，规则来源、分层与原型修正见 [Implementation.md](Implementation.md)。

## 已实现

九关布局和说明以新版试玩包的 HTML 为准，逐格核对了关卡 JSON 与九个独立资产。中心棋盘实现交换、混合适配三连、整行整列传播和连锁、适配锁定、异形空洞、鱿鱼换位、家庭哭闹与走失、孢子横纵适配与同时感染、五行涌入预告和出口阻塞，以及胜利和失败结果。

棋盘使用灰白手绘材质、柔光生物、自定义 UI shader、弹簧形变、呼吸、倾斜、适配波和进入/离场反馈。左右 UI、BOBO、剧情、菜单与正式结算弹窗由其他组员接入。`IBioAdaptGame` 提供不可变快照、乘客详情、关卡标题与说明、预告、选择、行动完成、结算、暂停和重开接口。

按后续要求删除全部棋盘文字和操作说明，特殊状态改用圆点、配对图案和方向标记。加入独立的临时结算组件，胜利后点击箭头进入下一关，失败或最后一关点击回转图标重玩。棋盘持续起伏、格板明暗流动，生物的呼吸游动幅度已加强；暂停冻结全部待机动效。这次改动和实际第一关通关、按钮点击证据见 [ResultFlowAcceptance.md](ResultFlowAcceptance.md)，追加子 agent 只读复查通过。

按“感染反馈不明显”的反馈加强了常驻辨识：普通乘客为灰色，已适配乘客保持亮白、双层光边和星形标记；孢子保持深色菌体、白色菌斑及断续光环。新感染的每名乘客均有局部扩散圈、闪白转暗和弹性形变。计时推进不会重新触发感染闪光，暂停冻结全部反馈，完成适配的孢子改用适配标记。这些变化均在表现层实现。

本轮子 agent 附加复查通过，证据与验证范围见 [VisualFeedbackAcceptance.md](VisualFeedbackAcceptance.md)。

## 三轮独立迭代

| 轮次 | 发现与关闭的问题 | 报告 |
| --- | --- | --- |
| 1 | 预告中的家长导致孩子提前走失；家长适配未同步预告孩子；禁用恢复遗漏通知；退场对象未随暂停和重开清理 | [AcceptanceRound1.md](AcceptanceRound1.md) |
| 2 | 选择回调切关后旧行动覆盖新会话；重开前的鼠标手势误作用于新会话 | [AcceptanceRound2.md](AcceptanceRound2.md) |
| 3 | 完成回调内隐藏棋盘遗漏结算；回调自动续步覆盖通知标志 | [AcceptanceRound3.md](AcceptanceRound3.md) |

每轮问题均先修复，再以真实 Play Mode 回归检查。第三轮复查最终实现和证据后通过。

## 最终验证

| 项目 | 结果 |
| --- | --- |
| Unity 2022.3.62f3 编译 | 无编译错误 |
| Edit Mode 规则测试 | 32/32 通过 |
| Play Mode 运行测试 | 30/30 通过，51.55 秒；包含无文字状态、临时结算按钮、焦点交接、待机运动、感染渲染与暂停回归 |
| 独立 Domain 检查 | 九关各三个种子，595 次有效行动、1887 个表现帧，状态约束通过 |
| 原生 CLI 输入 | Space 免费旋转；Enter 后 1 步、3 名适配；W 免费移动；实际 UI 模块处理的相邻格鼠标拖动后 2 步 |
| Windows x64 Release Player | 构建成功，0 错误，84214279 字节；独立启动并采样运行 30.04 秒，窗口正常、日志无异常，画面无开发水印 |

构建有一条既有 Pipeline 提示：未配置 `RuntimePipelineConfig`，独立 Player 中停用 CLI 服务。Editor CLI 正常，游戏本身不依赖 Player CLI。

为使实际鼠标拖动烟测成立，修复了嵌入 Pipeline 在 Editor 更新阶段读取/写入输入缓冲的问题：Play Mode 输入改为在 Player 输入更新前采样并排队，返回 `Queued` 状态。继续使用官方 CLI 和原有 transport。测试脚本使用独立 Input System 鼠标，并在 finally 中移除它、恢复原设备、退出 Play Mode。

Windows 程序由测试流程采样后主动终止，退出码 -1 表示本次终止方式。当前证据覆盖九关加载与规则、交互和结果闭环，没有逐关完整通关证明；Windows Player 进行了启动与渲染采样，全部交互回归在真实 Editor Play Mode 中完成。

此前感染反馈轮次的首次构建成功，但启动在原有的 8 秒采样与 5 秒窗口等待内仍处于程序集初始化，窗口采集失败。延长为 30 秒运行采样、15 秒窗口等待后验证成功。首次结果保存在 `Logs/BioAdaptAcceptance/feedback-build-first-attempt.json`；构建状态脚本会先保存失败结果，再返回失败状态，避免丢失诊断。本次 UI 更新沿用延长后的采样参数。

## 实机证据

汇总数据保存于 [Evidence/verification.json](Evidence/verification.json)。完整本地结果、各关截图和运行日志在 `Logs/BioAdaptAcceptance`。构建自动写入的 URP 缓存和 Odin 导入标记已恢复，保留了本次输入工具修复。

当前无文字棋盘、待机动图、实际通关后的结算按钮和点击后进入第二关的画面见 [ResultFlowAcceptance.md](ResultFlowAcceptance.md)。下面的感染和九关旧图保留原验收记录，Windows 窗口图已更新为当前 Release Player。

感染反馈更新的测试结果保存在 `Logs/BioAdaptAcceptance/feedback-playmode-results.json`。像素回归使用真实 Camera 渲染：反应结束一秒后，已适配单位的实体和标记仍与普通单位有明显亮度差；新感染者暂停时保持形变和闪光，恢复后转为深色菌体并保留光环。

第五关实际执行三次有效交换后，孢子由 2 名增加至 11 名；等动效结束后拍摄棋盘，被感染的单位仍可由深色菌体、菌斑和光环定位。状态记录见 `Logs/BioAdaptAcceptance/feedback-spread-results.json`。

![适配单位的常驻高亮与标记](Evidence/feedback-adapted.png)

![第五关感染扩散后的常驻反馈](Evidence/feedback-spread.png)

![第九关实际 Game View](Evidence/board-level09.png)

![适配连锁后的实际 Game View](Evidence/board-adapted.png)

![Windows Player 实际窗口](Evidence/player-window.png)

## 重复验证

使用官方 Unity CLI，始终绑定 `D:\UnityProjects\BioAdaptStation`。规则测试程序集是 `BioAdaptStation.EditMode.Tests`，运行测试程序集是 `BioAdaptStation.PlayMode.Tests`。

`Tools/bioadapt_smoke.py` 执行实际键鼠输入烟测，并等待 Play Mode 的稳定进入和退出，容纳域重载中的短暂重连；`--build` 提交 Windows 构建和独立启动任务；`--build-status` 查询已提交任务并保存结果。运行脚本前保持 Editor 为 Edit Mode，构建期间等状态完成后再执行其他 Editor 操作。
