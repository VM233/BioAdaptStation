# Unity CLI 工具

项目使用 Unity **2022.3.62f3 (96770f904ca7)**。官方 `unity pipeline install`
要求 Unity 6，已在本版本验证到该限制。因此本项目在 `Packages/com.unity.pipeline`
保存官方 Pipeline 0.8 的本地兼容版本，仍通过官方 Unity CLI 和 Pipeline 服务通信。

## 包版本

| 包 | 来源 |
| --- | --- |
| Unity Pipeline | 官方 `0.8.0-exp.1`，本项目适配 |
| VM Unity Automation | `0.6.137`，Git `529083b53848af595d1e28c51d35eff78d7919c9` |
| VM Unity Pipeline | Git `041cf829ff69b06506ba279765b90b069cb5632a` |
| Input System | Unity registry `1.17.0`，Pipeline 程序集所需 |
| Test Framework | Unity registry `1.4.6`，VM 原生测试取消 API 所需 |

当前 Active Input Handling 为 **Both**，同时保留旧 Input API 与 Input System。
安装脚本只配置包依赖；Unity 在启用输入后端后进行了编辑器重载。

## 适配来源与修改

参考 [unity-cli-2022-mod](https://github.com/rocwood/unity-cli-2022-mod) 的
Unity 2022 适配方法，以及 [u-cli-mod](https://github.com/kevlns/u-cli-mod) 的
导入格式和原始材质队列处理。后者只覆盖国区 `2022.3.62f3c1` / `2022.3.59f1c1`，
使用 Pipeline 0.5；不符合本项目的 Editor revision 和现有 VM Pipeline 0.8 接口。

本项目的适配保留上游命令、程序集名、DLL、GUID 和服务协议：

- 包的最低 Unity 版本设为 `2022.3`。
- Unity 2022 的 `PhysicMaterial` 对应上游的 `PhysicsMaterial` 类型。
- 通过原生 `SerializedObject.m_CustomRenderQueue` 读取材质原始队列，保留 `-1` 的继承语义。
- 五个 Roslyn DLL 的 `PluginImporter` 从版本 3 转为 Unity 2022 可读的版本 2，保留平台设置与编译约束。
- 加入 Input System 的明确依赖。
- 使用 Unity 2022 原生 `EditorAnalytics` 注册和发送统计事件，保留上游事件数据和隐私处理。
- 通过原生 `LogEntries.GetCountsByType` 读取 Console 计数，保留编译失败和历史日志的真实状态。
- 移除只适用于原始文件内容的 registry `.signature`；保留 Unity 原始许可文件。

VM Automation 的 Unity 2022 API 修复已发布到其源仓库，继续使用远程固定 SHA。
修复包含 Build Profiles GUID 类型、旧版 SpriteRect、VFX 回滚路径查询，以及 Test Framework 最低版本。

官方下载：
`https://download.packages.unity.com/com.unity.pipeline/-/com.unity.pipeline-0.8.0-exp.1.tgz`

SHA-1：`62c08c808737255821f3449466689a527a2eea50`

SHA-256：`29fbb6689963fd37b19b7bcafae55ca4d36f87af251c63be39428c668437e74a`

## 使用

始终显式绑定本项目，避免其他打开的 Unity 工程接收命令：

```powershell
unity --json --no-banner status --project-path 'D:\UnityProjects\BioAdaptStation'
unity --json --no-banner command --project-path 'D:\UnityProjects\BioAdaptStation' vm_editor_state
unity --json --no-banner command --project-path 'D:\UnityProjects\BioAdaptStation' vm_catalog_status
```

先使用 `vm_catalog_list` 小范围查找，再用 `vm_catalog_get` 阅读精确命令契约。
编辑器发生 Domain Reload 时等待恢复，并继续轮询已有任务。

## 重建适配包

适配包与安装脚本位于本项目内，普通使用时无需运行安装脚本。
`install_unity_tooling.py` 用于需要重新从官方归档生成时复现修改，要求 Python 3.12+。
脚本校验 Editor 版本和 revision、归档双重哈希，备份 manifest/lock，保存文件哈希收据。
已有包或冲突版本会阻止安装，需要先人工审查；脚本不覆盖现有适配内容。

```powershell
python 'Tools\install_unity_tooling.py'
```

安装备份与验证日志保存于 `Logs/ToolingInstall`。更换 Unity 或 Pipeline 版本后必须重新编译与验证。

## 验证结果（2026-10-06）

- 主项目在 Unity 2022.3.62f3 下连接成功，CLI 状态为 `ready`。
- VM Pipeline 0.5.11 发布 399 条命令契约，`invalidProjectTools=[]`。
- 主项目编译检查与原生 Console 计数均为 0 错误、0 警告；场景未修改，编辑器 idle。
- 同版本独立验证工程完成 31 项 EditMode 测试：29 通过、0 失败、2 因旧版没有 Build Profiles 而跳过。
- 官方 Pipeline 的 Roslyn `eval` 在 Unity 2022 实际执行成功。
- 原始材质队列读取验证了 `-1`（继承）和 `2700`（显式设置）；物理材质类型的原生命令预览成功。
- 上游 251 个 GUID 与 6 个 DLL 均保持原值/原始字节。Unity 自动补充了部分脚本的 MonoImporter 元数据。

旧版没有的 Unity 6 原生功能仍按能力限制处理。没有执行游戏 Play Mode 或 Player 构建。
机器可读验证摘要见 `unity-tooling-validation.json`。
