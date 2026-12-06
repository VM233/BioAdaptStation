# 音效与字体接入

来源为用户提供的 `音效与字体.zip`，六个文件按原始字节导入，未改变音乐内容或字体数据。资源沿用 `GameResources` 按类别分类的目录规范。

| 交付文件 | 项目路径（相对于 `Assets/GameResources`） | 用途 |
| --- | --- | --- |
| 标题主界面背景音乐.wav | `Audios/Music/Home.wav` | 首页提示、工作菜单及首页设置 |
| 故事导入＋结局音乐.wav | `Audios/Music/Story.wav` | 三张开场漫画与最终 CG |
| LEVEL1_5背景音乐.wav | `Audios/Music/Levels 01-05.wav` | 第 1～5 关 |
| LEVEL6_9背景音乐.wav | `Audios/Music/Levels 06-09.wav` | 第 6～9 关 |
| 新手教程弹出时声音.wav | `Audios/UI/Tutorial Open.wav` | 自动或手动打开教学，翻页不重复播放 |
| leefont蒙黑体.ttf | `Fonts/LeeFont MengHei.ttf` | 提示、HUD、设置和暂停等运行文字 |

四首音乐以 Vorbis 流式加载并循环，教学音效为两秒、预加载并解压，保持交付的立体声。切换页面或关卡组时用两个音乐通道交叉淡入淡出，时长 0.65 秒；组内切关、暂停、设置、教学保持当前音乐的播放位置。开场仍为每张 1.5 秒解锁跳过、3 秒自动切换。

设置中的滑杆改为“总音量”，统一控制音乐、教学提示和已有棋盘反馈，并沿用既有偏好键保存。默认总音量 65%；音乐、教学提示、棋盘反馈的相对增益分别为 0.65、0.85、0.2。静音直接作用于正在播放的通道，恢复音量后音乐继续推进。

字体采用动态字形并内嵌字体数据，界面 prefab 自身保存字体引用；`StationTypography` 在运行时保持统一字体，使用字体自身的字重。当前所有序列化文字的字形覆盖与引用已通过检查。

## 组件与接口

| 类型 / 资源 | 职责与入口 |
| --- | --- |
| `Station Audio.asset` / `StationAudioCatalog` | 仅保存四类音乐及教学音效映射，提供 `MusicFor` |
| `StationAudioSettings` | 总音量与保存，提供 `Volume`、`SaveVolume`、`VolumeChanged` |
| `StationMusicPlayer` | 双通道循环与未缩放时间的淡入淡出，提供 `Play`、`CurrentClip` |
| `StationAudioDirector` | 按页面、关卡分组选曲并在教学打开时播放音效；通过 `Bind` 接入控制器 |
| `Station Audio.prefab` | 独立音频资源，内部引用配置与音源，无序列化宿主依赖 |
| `StationPresentationBinding` | 在组合入口给音频及其他表现模块注入运行上下文 |

领域规则不依赖音频。`BoardAudioFeedback` 保留原有棋盘反馈，并读取同一个总音量。音频资源可直接在目录和配置里替换；从源文件重新应用导入和组合时，使用 Edit Mode 菜单 `Bio Adapt Station/Apply Sound and Typography`。该菜单会依 authoring 重建组合布局，日常微调直接编辑独立 prefab。

## 验收

2026 年 10 月 19 日编辑器验收：资源与模块检查 8/8、Main 场景 Play Mode 检查 7/7 通过，覆盖音轨分组、组内连续播放、教学提示的触发次数、即时静音与保存、未缩放时间的切换、模块关闭及重新启用，以及首页、自动开场和最终结算 CG 的流程。未构建或更新试玩包。

原生键鼠流程已实际读取四首音乐的非零输出，教学提示的实测峰值为 0.3266；首页、设置和第六关文字已按真实 Game View 检查。原生 CG 采样由运行中的结局组件展示，完整胜利/结算/CG 流程由 `ResultFlowTests` 验证。采样工具最初存在读取空缓冲与错过短音效的问题，修正后完整原生流程通过，不把播放游标推进当成实际声音输出的证据。

验收结束时 Console 零日志、零警告、零错误；输入设备、临时 Game View 分辨率、编辑器静音偏好和运行设置已恢复，编辑器退出 Play Mode，Main 场景未改动。

发布前已清理本轮临时截图、运行回执和 Python 缓存，仅保留本结论、正式资源、源码和可复用验收工具。本次推送没有重跑上述游戏内验收。
