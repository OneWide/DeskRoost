# DeskRoost 构建和测试

在 Windows 10 / 11 x64 使用 .NET Framework 4.8 和 PowerShell。以下命令从项目根目录运行。

## 第一次编译

把程序输出到独立目录并运行离线测试。

```powershell
.\desktop\build.ps1 -OutputRoot .\artifacts\local -OfflineTests
```

构建使用 .NET Framework 的 C# 编译器和仓库中的像素图集，无需 Node.js、Python 或浏览器。主程序在 `artifacts/local/DeskRoost.exe`，同目录还有插件、示例和压缩库。测试程序和示例截图位于 `desktop/.checks/`，不随下载包分发。

## 调试和安装目录的区别

省略 `-OutputRoot` 时会写入 `desktop/release/`。如果你正在运行该目录的程序，调试时请使用上面的独立目录。编译不会安装插件或更改信任。DeskRoost 一次只能启动一个实例，预览新构建前请从托盘退出原版。新构建仍会使用当前 Windows 用户的存档。

为了兼容已有安装，DeskRoost 保留了原存档路径和 Codex 插件标识 `lighthouse@scenetable-desktop`。更换已注册的 Codex 插件目录后，需要重新注册本地插件源。日常升级请保留原位置的 `CodexPlugin`，详见[升级说明](README.md#从旧版本升级)。

- `-OfflineTests` 运行 Codex 钩子检查和 19 项离线测试，覆盖合成历史、分类、隐私过滤、按轮合并、旧档升级、退化与复苏、长期收藏、动作优先级、预览、书架、像素资源和语言偏好。
- `-KeepPlugin` 只重建桌面端，保留插件文件。目标目录中必须已有完整的 `CodexPlugin`。调试时可将插件复制到另一个构建目录，再用 `-OutputRoot` 指向该目录并带上 `-KeepPlugin`，避免覆盖已审查的钩子。

## 完整测试

```powershell
.\desktop\build.ps1 -OutputRoot .\artifacts\local -Tests
```

先退出正在运行的 DeskRoost，再在 Windows 桌面会话中执行 `-Tests`。测试会短暂显示一座小屋，向它发送虚构的工作事件并补录合成的文件变更。限制跨进程管道的隔离环境会导致连接失败。测试进度写入临时文件夹，不会修改真实记录或注册插件。

完整测试包含 19 项离线测试和 5 项额外的进程、窗口及设置验证，另有独立的 Codex 钩子检查。完整测试会在 `desktop/.checks/` 生成中英文窗口截图。安装 Pillow 后，在仓库根目录运行 `python -B scripts/showcase_cards.py` 即可更新两种语言的展示图。

## 代码与测试索引

### 窗口、进度与显示

| 文件 | 职责 | 验证重点 |
| --- | --- | --- |
| [Desktop.cs](Desktop.cs)、[Scene.cs](Scene.cs) | 悬浮窗、托盘、拖动、穿透恢复与交互。用 32 位预乘像素合成并复用 DIB，整数倍缩放后提交给 `UpdateLayeredWindow` | [WindowTests](tests/WindowTests.cs) 操作菜单、图鉴和预览。[DuoSceneTests](tests/DuoSceneTests.cs) 检查三种形象的 16 种有序组合（含空桌） |
| [Activity.cs](Activity.cs) | 统计轮次、活跃日和书架。区分 Codex、dsh、社区、Antigravity 的会话与轮次，所有工具共享成长进度 | [ActivityTests](tests/ActivityTests.cs) 检查汇总。[SharedActivityTests](tests/SharedActivityTests.cs) 检查并行、断开恢复、合并和重启 |
| [PartnerProgress.cs](PartnerProgress.cs) | 逐日重放所有来源的写入，分别计算历史最高阶、当前形态、离开天数和长期收藏 | [PartnerProgressTests](tests/PartnerProgressTests.cs) 检查三种工具同日合并、退化、逐日复苏、五档收藏、旧档、补录和重启 |
| [GrowthDialog.cs](GrowthDialog.cs)、[Moments.cs](Moments.cs) | 从内存进度绘制图鉴和足迹。用单调时钟调度一次性动作 | [GrowthTests](tests/GrowthTests.cs) 验证养成行为，输出 `Growth.png`。窗口测试输出 `Album.png`、`Journal.png`、[Recovery.png](../docs/images/Recovery.png)、[Reviving.png](../docs/images/Reviving.png) 和 [Awards.png](../docs/images/Awards.png) |
| [Partners.cs](Partners.cs)、[Scene.cs](Scene.cs) | 选择伙伴图集和房间陈设，合成休眠、动作、配饰、异色和金杯 | [AwardTests](tests/AwardTests.cs) 检查 20 种伙伴和桌灯的五档收藏、普通和迷你布局、3 秒预览及原有常驻的恢复 |

v1.1 沿用 v0.9 的存档格式 3。按类型保存去重后的本地日期，最近七天另存按轮统计和去重标记。从格式 1 或 2 迁移时保留各类累计下限，首次保存通过 `File.Replace` 同时生成旧档备份。缺少日期的旧总数仍可解锁收藏，未知时段不推算退化。更高版本或无法识别的存档会阻止覆盖。

`Activity.Progress` 按本地日期缓存结果。跨日、新增日期或清空存档会使缓存失效。检查[成长规则](../docs/PROJECT.md#换了工作方向伙伴会怎样)时，注意区分以下两种计数。

- **离开天数** 只累计成功写入其他伙伴对应文件的日期。同一天写过自身类型就清零，并最多恢复一阶。满 14、21、28 天时，当前形态上限依次降为二阶、一阶和休眠。纯聊天和休假不影响计数。
- **累计天数** 在第 1、3、7 天解锁形态，第 14、30、60、100、365 天解锁长期收藏。三阶时能看到专属动作、配饰和异色。伙伴在桌前时，60 天陈设和 365 天金杯在休眠中仍可见。桌灯以陪伴日为准，只成长。

### Codex

- [hook/](hook/) 包含本地插件源和接入器的构建脚本。Windows PowerShell 调用随插件附带的 EXE，无需额外常驻进程。[Local.cs](Local.cs) 通过当前用户的本机管道接收有大小限制的事件。[Identity.cs](Identity.cs) 由桌景与接入器共用。[ConnectDialog.cs](ConnectDialog.cs) 提供可选的安装入口。
- [History.cs](History.cs) 按需流式筛选本机记录，与插件共用 [FileTypes.cs](hook/FileTypes.cs)。历史补录和实时钩子应生成相同的轮次标识。[HistoryTests](tests/HistoryTests.cs) 用固定样本验证兼容性。
- 开启「跟随 Codex 本机任务记录」后，[TaskFeed.cs](TaskFeed.cs) 通过文件通知和长度检查发现更新，[TurnReader.cs](TurnReader.cs) 从 JSONL 末尾恢复状态并增量解析任务边界。`Activity.Observe` 仅更新内存中的任务状态，真实钩子走 `Receive`。[TurnReaderTests](tests/TurnReaderTests.cs) 检查长行、截断、子代理和半行写入。[PresenceTests](tests/PresenceTests.cs) 验证并行、乱序、中断、静默及隐藏。
- [TaskHosts.cs](TaskHosts.cs) 用 Windows Restart Manager 查询占用任务日志的进程。匹配后每秒核对进程号和创建时间，不扫描命令行。进程退出后延迟 3 秒发出 `lost`，正常完成记录优先。
- 约每 2 秒用 `NtQueryInformationFile` 检查原进程是否仍持有这份日志，系统不支持时回退至 Restart Manager。至少 4 秒内连续 3 次确认已释放才发出 `detached`。查询不确定时重置计数，原进程重新打开同一日志时发出 `attached`。这两类事件仅更新对应的未结束轮次。
- [HostExitTests](tests/HostExitTests.cs) 检查进程退出、进程号复用和重启后的遗留任务。[SharedHostTests](tests/SharedHostTests.cs) 让同一进程持有两份合成日志，验证只释放其中一份、另一轮结束和重新打开的情况。两者都需要正常 Windows 会话中的文件占用查询权限。

### DeepSeek Harness

[DshReader.cs](DshReader.cs) 解析 v4 主会话的任务与写入结果，按会话、轮次和开始序号生成稳定标识。[DshFeed.cs](DshFeed.cs) 负责增量读取、历史补录和会话写锁查询。[DshZstd.cs](DshZstd.cs) 通过绝对路径加载 `vendor/zstd` 中的 x64 解码器，构建会复制运行库、许可证和来源说明。更换版本时同步更新校验值和许可证。

[DshZstdTests](tests/DshZstdTests.cs)、[DshReaderTests](tests/DshReaderTests.cs) 和 [CodexSubmissionTests](tests/CodexSubmissionTests.cs) 覆盖分帧、文件操作和对话归属。窗口测试同时验证 dsh 菜单和图鉴。

### Antigravity

[AntigravityIndex.cs](AntigravityIndex.cs) 通过 Windows 系统组件 `winsqlite3` 读取会话状态、子会话标记、输入序号和时间。WAL 和 SHM 同时存在时通过 SQLite 的只读事务读取已提交状态。只有独立文件使用 `immutable`，遇到旁文件不完整或字段不兼容时返回未知。状态索引是应用内部格式，更新 Antigravity 后需要重新核对。

[AntigravityReader.cs](AntigravityReader.cs) 按完整 JSONL 记录增量解析，配对文件操作与结果。[AntigravityFeed.cs](AntigravityFeed.cs) 只在桌面版路径匹配窗口提交标记，用临时轮次显示思考，再根据输入序号关联实际任务，用会话锁持有者和进程启动时间辅助判断退出。[AntigravityHistory.cs](AntigravityHistory.cs) 共用解析器和轮次标识。

[AntigravityIndexTests](tests/AntigravityIndexTests.cs)、[AntigravityReaderTests](tests/AntigravityReaderTests.cs) 和 [AntigravityFeedTests](tests/AntigravityFeedTests.cs) 使用合成数据验证时间、归属、写入成败、模型变化、断开恢复及重复补录。

## 重新绘制素材（可选）

`desktop/art/` 和 `desktop/art/lib/` 包含全部绘图代码。仅在修改像素画或物件目录时需要重新绘制。以下命令会安装开发依赖并重写 `desktop/assets/`。测试环境使用 Node 24.19.0 和 `@napi-rs/canvas` 0.1.100。

```powershell
Push-Location .\desktop
try {
    npm install --no-save --package-lock=false '@napi-rs/canvas@0.1.100'
    node .\art\bake.mjs
} finally {
    Pop-Location
}
.\desktop\build.ps1 -OutputRoot .\artifacts\local -OfflineTests
```

目前生成 63 张 PNG、一份物件表、一份伙伴索引和一个图标。物件 ID 会写进存档，新增物件时保留旧 ID 和图集顺序。要增加文件后缀，修改 `hook/FileTypes.cs`，同时核对 `art/lib/catalog.mjs` 中相应的 ID。如果修改了文件分类代码，记得重建接入器并检查插件输出。

### 重新生成项目介绍图片

在项目根目录运行以下命令。[绘图脚本](../scripts/brand.mjs)复用上一步安装在 `desktop/` 下的 `@napi-rs/canvas`，无需另装依赖。如果只更新介绍图片，可以跳过上面的 `node .\art\bake.mjs` 和桌面端构建。

```powershell
node scripts/brand.mjs
```

生成文件位于 `docs/images/`，包括[英文标识](../docs/images/wordmark.png)、三位角色的头像、[成长示意图](../docs/images/growth.png)、[伙伴图鉴](../docs/images/companions.png)、[长期成长示意图](../docs/images/lifetime.png)和 [1280 × 640 社交预览图](../docs/images/social.png)。封面使用 [Agents.png](../docs/images/Agents.png) 作为房间底图，更新底图后请重新运行命令。首页[桌景动图](../docs/images/deskroost.gif)由桌面测试使用模拟任务生成，执行以下命令可重新渲染。

```powershell
.\desktop\build.ps1 -OutputRoot .\artifacts\local -OfflineTests
node scripts/showcase.mjs
```

[PartnerSceneTests](tests/PartnerSceneTests.cs) 使用应用的绘制代码生成 96 帧 `desktop/.checks/Showcase.png`。[动图脚本](../scripts/showcase.mjs) 按 8 帧每秒编码 12 秒的透明循环。测试还会验证所有伙伴从空桌到三席的全尺寸与迷你布局。[PartnerStatsTests](tests/PartnerStatsTests.cs) 覆盖三种工具共用排名、重放、同分、常驻与存档迁移。

只更新伙伴时，在项目根目录执行 `node desktop/art/bake.mjs --partners`。在 [partners.mjs](art/partners.mjs) 中维护类型、名称和三个阶段，在 [awards.mjs](art/lib/awards.mjs) 中绘制休眠和长期造型，在 [keepsakes.mjs](art/lib/keepsakes.mjs) 中绘制陈设与金杯。脚本同时写出伙伴图集、索引、桌前书堆和 9 张 `Award*.png`。运行时 [Partners.cs](Partners.cs) 从嵌入的 `Partners.txt` 查找造型，并提供各档收藏名称。存档只使用稳定 ID。重新编译后才能在桌面程序里看到变更。

## 座位与第三方接入

[Roster.cs](Roster.cs) 决定谁入座。满三席时比较近七天的提交轮次和最近提交时间，首位居中，左右保留列表顺序。出场使用独立的去重标记，旧版补录时只补缺失项。[CastDialog.cs](CastDialog.cs) 的预览使用相同排序，保存后才写入当前用户的 `settings.json`。[RosterTests](tests/RosterTests.cs) 覆盖四个来源竞争、迁移和到期。[CastDialogTests](tests/CastDialogTests.cs) 验证上限、固定、隐藏、预览和取消。

[CommunityFeed.cs](CommunityFeed.cs) 读取本机清单及摘要，示例随包放在 `Community` 目录，详见[第三方接入约定](Community/README.md)。新工具复用已有形象无需重编。新增形象时可参考 [guests.mjs](art/guests.mjs)，离线生成全套动作图，更新 `Scene`、`Roster` 和 `CastDialog` 支持的形象列表，并在 `DuoSceneTests` 中检查全部位置和动作。桌景支持 0 到 3 个角色，按顺序传入形象和状态数组。

[中文首页](../README.zh-CN.md)　[项目导览](../docs/PROJECT.md)
