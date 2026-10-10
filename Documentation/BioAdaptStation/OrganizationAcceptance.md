# 目录整理验收

2026-10-10，参考 `D:\UnityProjects\MarbleBattlers` 的实际目录与资源命名，迁移基线为 `236628a07efe1c0d88392049b716f0cd47b82ba2`。

第一方代码按职责迁入 `Assets/Scripts`；关卡、材质和 prefab 按类型迁入 `Assets/GameResources`；shader 放在 `Assets/Shaders`；文档迁入 `Documentation`。程序集、命名空间和外部接口保持一致。生成菜单、关卡导入工具、测试和文档使用新的资源路径。

Unity 资源接口完成移动与重命名。迁移前后逐项核对 50 个资源，GUID、对象 ID、类型、依赖 GUID 集合与 `.meta` 均一致；Main 场景的 41 项依赖一致。实际加载关卡目录与两个 prefab，九关顺序正确，没有 Missing Script，棋盘起伏、四边运动和临时结算组件完整。两个 shader 没有导入诊断。第三方插件未修改。

## 验证

- EditMode：32 / 32 通过，0 失败，0 跳过，耗时 0.67 秒。
- PlayMode：34 / 34 通过，0 失败，0 跳过，耗时 55.16 秒；包含九关布局、感染反馈、结算切关、四边变形、暂停与回调生命周期。
- 真实 Input System 键盘与鼠标烟测通过：旋转不计步，Enter 交换计一步并适配三名乘客，移动选择不计步，相邻格拖拽计第二步。
- 导入工具从工程外的工作目录运行，新版试玩包重新解析后的九关 JSON 与正式数据一致。
- README 和文档中的本地链接有效。编译完成，Unity Console 零错误、零警告，Main 场景已保存且 Editor 空闲。

完整机器可读结果见 [Evidence/organization.json](Evidence/organization.json)，实际棋盘截图见 [Evidence/cli-gameview.png](Evidence/cli-gameview.png)。

## 临时文件清理限制

已确认待清理的旧验收目录、工具验证工程、输入解包副本、Python 缓存和本次迁移工作目录都位于本工程内，没有 Git 跟踪文件、链接目录或使用这些目录的 Unity 进程，共 8,962 个文件、245,320,147 字节。

自动审核拒绝了递归删除目录和按明确路径删除一次性脚本，返回原因均为 `blocked by policy`。这些临时文件未删除，保留在 `.gitignore` 已忽略的 `Logs/BioAdaptAcceptance`、`Logs/ToolingInstall`、`Logs/ProjectOrganization`、`Temp/BioAdaptSource` 与 `Tools/__pycache__`。测试产生的默认场景模板设置已移入 `Logs/ProjectOrganization/SceneTemplateSettings.generated.json`。

正式文档、影像证据、可复用工具与当前可玩构建保留。
