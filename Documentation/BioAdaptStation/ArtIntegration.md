# Figma 美术与外围界面接入

2026-10-18。来源为 [Figma 交付文件](https://www.figma.com/design/NKjFS7TDmci0vFabV5HN8A/Untitled)。交接说明节点 `1:284`，运行布局参考 `1:285`，首页参考 `1:137`，教程参考 `1:32`，胜败结算参考 `1:122` / `1:130`。本次范围包含外围功能 UI；棋盘区域保持无操作说明和文字。

## 素材规范

运行资源共 49 张 PNG，清单见 [art-assets.json](Evidence/art-assets.json)。清单保留 Figma 节点、原始画布、裁切位置、实际尺寸、透明范围和文件与可见像素的 SHA-256，不包含临时下载地址。`python -B Tools/verify_art_assets.py` 校验完整性、可见内容去重及画布规范，需要 Pillow。

15 张棋子图直接使用原始 512×512 透明画布，中心 Pivot，100 PPU，Full Rect，不生成 Mip Map；没有分别居中头和身体的可见轮廓。不同角色的实际体型差异保留，贴边裁切造成的画布差异消除。图集关闭旋转与紧密裁边，间距 4 像素。

| 规则角色 | 美术 | 状态变化 |
| --- | --- | --- |
| `RoundPassenger` / S | 企鹅头、身体 | 适配后换绿色被适配乘客 |
| `AngularPassenger` / T | 牛头、身体 | 适配后换绿色被适配乘客 |
| `Factor` / F | 适配因子 | 独立绿色因子轮廓 |
| `Adapted` / A | 被适配乘客 | 与因子保持不同轮廓 |
| `Parent` / P | 家长合、分 | 同家庭孩子哭泣时换分离表情 |
| `Child` / C | 小孩合、分 | 哭泣时换分离表情 |
| `Squid` / Q | 鱿鱼头、身体 | 保留行动倒计时图形 |
| `Spore` / R | 孢子头、身体与特效 | 感染闪白、红色特效、横纵适配图形 |

场景图层以 3840×2160 同源画布的位置重组，参考分辨率为 1920×1080。动态格子使用单独格板，支持原有 6、7、8 格和异形棋盘；没有使用完整棋盘截图覆盖玩法。电视 0000–0011 共 12 个时序槽，0004/0005、0010/0011 分别共用图片，因此只保存 10 张唯一帧。全部帧为 1226×726，共同裁切原点 `(80,1164)`，24 FPS，暂停时冻结。

视觉重复的角色整图替代版本、重复电视静帧、低分辨率玩法图、概念图和扁平参考预览不进入 `Assets`。通过原始画布重用解决裁边，不补画或重制提供的素材。

## 职责与流程

`PassengerArtCatalog` 管理映射，`PassengerArtView` 组合头身与状态，`PieceView` 管理弹簧运动。`SpriteGraphic` 和共享 `Sprite Art` 材质传递每个棋子的发光与感染闪白数据。`BoardFrameMotion` 保留四边独立形变；换美术不改变九关规则。

`StationScreenFlow` 管理首页、暂停、设置、教程和重开，菜单期间临时获取暂停权，关闭时恢复原状态。单独禁用该组件时隐藏其界面并归还暂停权，再启用时恢复。`StationSettings` 调整真实音效音量并保存到 PlayerPrefs，提供全屏切换。`StationHud` 显示行动次数、未适配条形及其右侧百分比；百分比由当前快照计算并四舍五入到整数，重开立即恢复。`StationInfluxPreview` 在第 7–9 关呈现未来五行与距离涌入的步数，支持已消费的空位。

`StationTutorial` 显示七页引导，原设计六页之外补齐后期涌入规则，周期与家庭宽限直接读取 `GameController.Rules`。结算由独立 `TemporaryResultPanel` 与 `ResultArtwork` 承担，等待行动结束；胜利按钮进入下一关，失败及最后一关重开。按钮使用弹簧按压，弹窗使用阻尼入场，电视与棋盘在暂停时冻结。

`StationOnboarding` 根据 `Configurations/UI/Tutorial Guides.asset` 在新机制首次出现的关卡弹出对应说明。第 1 关为移动、交换、适配目标；第 2、3、5、7 关分别介绍鱿鱼、家庭、孢子、涌入。首次展示会暂停玩法，同一轮重开不重复展示；返回首页开始新一轮后重新引导。问号入口保留全部七页。映射生成时读取九关初始棋盘与涌入标记，规则核心不依赖弹窗。

首页提示由 `HomePromptPulse` 使用不受游戏暂停影响的时间在 22%–100% 透明度间循环，周期 1.35 秒。按钮按下时立即压缩到横向 94%、纵向 76%，下沉 7 个参考像素，松手后阻尼回弹；禁用的按钮不响应按压。

首页标题、场景、教程纸张、结算人物使用交付图片。暂停星形没有独立源图，使用 UI 网格生成。Figma 使用的 `LeeFont蒙黑体` 未安装时，界面按顺序选择系统中文字体；当前 Windows 运行时为 `Microsoft YaHei`，标题 Logo 本身仍是原图。

`Bio Adapt Station/Apply Figma Artwork` 在 Edit Mode 更新现有 prefab、图片导入设置、图集和目录映射。它不生成关卡副本，不修改规则参数。完整接口见 [Integration.md](Integration.md)。

## 验证入口

规则与资源规范：`BioAdaptStation.EditMode.Tests`。交互、菜单、边缘运动、感染、结算及生命周期：`BioAdaptStation.PlayMode.Tests`。真实 Input System 烟测：`python -B Tools/bioadapt_smoke.py`。逐页 Game View：`python -B Tools/bioadapt_art_acceptance.py`，产物写入忽略的 `Logs/ArtIntegration`。

本次迭代缺陷及验收记录见 [ArtDefects.md](ArtDefects.md)。编译、Editor 运行验证与独立 Windows Player 验证分别记录，不以静态导入代替实际画面验收。

初次美术接入结果：34 项 Edit Mode 和 42 项 Play Mode 全通过；第七页补丁后的 8 项界面专项再次通过。原生键鼠烟测、49 张图片校验、三轮子 agent 迭代验收完成。该阶段 Windows Release 构建并启动成功。后续提示、播放速度、自动引导及按压反馈的验证另见 [UIFeedbackAcceptance.md](UIFeedbackAcceptance.md)。

10 月 19 日后续已获用户授权完成编辑器内验收并修复翻页箭头、字幕遮挡问题；当前 67 张运行图片、13 个独立嵌套 prefab。具体运行证据、用例复测和边界见 [OctoberEditorAcceptance.md](OctoberEditorAcceptance.md)。本次未打包。
