<div align="center">

<img src="docs/images/wordmark.png" width="320" alt="DeskRoost">

<p>
  <strong>面向 Windows 的编程 Agent 像素桌面小屋。</strong><br>
  同屏展示 Codex、dsh 和 Antigravity 的任务状态，并根据写入的文件类型养成 20 种像素伙伴。
</p>

<p><img src="https://img.shields.io/badge/Windows-10%2F11_x64-4493F8?style=flat-square" alt="Windows 10/11 x64">&nbsp;<img src="https://img.shields.io/badge/.NET-4.8_WinForms-512BD4?style=flat-square" alt=".NET 4.8 WinForms">&nbsp;<img src="https://img.shields.io/badge/Local_Only-No_Server-2ea043?style=flat-square" alt="Local Only">&nbsp;<img src="https://img.shields.io/badge/release-v1.1-2ea043?style=flat-square" alt="v1.1">&nbsp;<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-f4c430?style=flat-square" alt="MIT License"></a></p>

<sub><a href="README.md">English</a> · <b>简体中文</b> · <a href="#快速开始">快速开始</a> · <a href="#功能预览">功能预览</a> · <a href="#本地数据">本地数据</a> · <a href="desktop/README.md">使用说明</a></sub>

<br>

<p>
  <a href="#快速开始"><img src="https://img.shields.io/badge/GET%20STARTED-4493F8?style=for-the-badge" height="38" alt="快速开始"></a>
  &nbsp;
  <a href="#功能预览"><img src="https://img.shields.io/badge/SHOWCASES-2ea043?style=for-the-badge" height="38" alt="功能预览"></a>
</p>

<br>

<img src="docs/images/social.png" width="840" alt="DeskRoost 像素小屋夜景宣传图，展示 dsh、Codex 与 Antigravity 三位角色同桌。">

<br>
<sub>Windows 原生 WinForms 透明悬浮窗。双击切换迷你书桌，右键支持鼠标穿透。</sub>

</div>

---

## 简介

DeskRoost 是一个本地运行的 Windows 桌面悬浮窗，将 **Codex**、**dsh**（DeepSeek Harness）和 **Antigravity** 放在同一间像素小屋中。三位角色分别反映各自工具的实时工作状态，所有已接入工具的成功写入共用同一份成长存档，用于养成桌前伙伴和书架。

## 快速开始

适用于 **Windows 10 / 11 x64**，需要 **.NET Framework 4.8**。

桌景默认跟随 Windows 显示语言。右键打开 **语言 / Language**，可在简体中文和 English 之间切换。

- **[Windows 压缩包](https://github.com/OneWide/DeskRoost/releases/download/v1.1/DeskRoost-Windows-1.1.zip)**：完整解压后运行 `DeskRoost.exe`。从旧版升级时请保留原有 Codex 插件，详见[升级说明](desktop/README.md#从旧版本升级)。
- **源码运行**（像素素材已包含在仓库内）：

```powershell
.\desktop\build.ps1 -OutputRoot .\artifacts\local -OfflineTests
.\artifacts\local\DeskRoost.exe
```

启动后右键小屋完成设置：

1. **接入工具**：选择「**接入 dsh**」或「**接入 Antigravity**」。Codex 通过「**连接 Codex…**」安装本地插件，重启 Codex 并在 `/hooks` 核对命令后自行决定是否信任；可同时开启「**跟随 Codex 本机任务记录**」以覆盖长时间无输出的思考阶段。
2. **导入历史**：选择「**继承历史成长…**」扫描 Codex（含已归档会话）及已接入的 dsh、Antigravity 可用历史记录，重复导入不会重复计数。仅需读取最近七天时选择「**补录近 7 天布景…**」。
3. **持续记录**：开启「**按写入类型布置**」，后续识别到的成功写入将计入成长。该开关默认关闭，手动导入独立生效。

---

## 功能预览

<div align="center">
  <img src="docs/images/deskroost.gif" width="600" alt="DeskRoost 1.1 桌景动画，展示三位角色与桌前伙伴的动态效果。">
  <br>
  <sub>入座者中近 7 天提交轮次最多的居中就座。</sub>
</div>

### 桌前伙伴

20 种代码与文档类型各自对应一只像素伙伴。自动模式下，近 7 天跨工具合并统计写入轮次最高的类型出现在桌前。纯对话会点亮一盏[小桌灯](docs/images/Conversation.png)。

<p align="center">
  <img src="docs/images/companions.png" width="760" alt="20 种代码与文档对应的像素伙伴图鉴。">
</p>

### 形态与收藏

每种伙伴在第 **1、3、7** 个活跃日解锁三种形态。同一天内多个工具写入同一类型，只计为 1 个活跃日。

<p align="center">
  <img src="docs/images/growth.png" width="620" alt="TypeScript 信使蓝鸟第 1、3、7 个活跃日的三种形态。">
  <br>
  <sub>TypeScript 伙伴第 1、3、7 个活跃日：折纸、展翅、捎来信笺。</sub>
</p>

累计活跃达 **14、30、60、100、365** 天时，依次解锁专属动作、随身配饰、房间陈设、稀有异色和周年金杯，不要求连续打卡。

<p align="center">
  <img src="docs/images/lifetime.png" width="720" alt="TypeScript 信使蓝鸟的五档长期收藏示意图。">
</p>

### 休眠与复苏

离开天数仅统计“只写入其他专属伙伴对应文件”的活跃日，休假、纯聊天和无对应伙伴的文件修改均不计入。离开第 **14、21、28** 个活跃日时依次降至二阶、一阶、休眠；重新写入该类型文件后，每个活跃日恢复一阶。已解锁的形态和长期收藏均会保留。

<p align="center">
  <img src="docs/images/showcase-recovery.png" width="840" alt="Go 工匠地鼠离开 29 个活跃日后休眠，以及重新写入 Go 第一天复苏的对比截图。">
  <br>
  <sub>离开 29 个活跃日后休眠（左），重新写入 Go 第一天复苏（右）。</sub>
</p>

### 显示模式

窗口支持左键拖动，双击在完整小屋与迷你书桌之间切换。右键菜单可调整 1–4 倍缩放、昼夜光线、透明度、总在最前和鼠标穿透。

<p align="center">
  <img src="docs/images/showcase-modes.png" width="840" alt="左侧为白天光照下的完整像素小屋，右侧为悬浮在深色编辑器右下角的迷你书桌。">
  <br>
  <sub>白天模式下的完整小屋（左），以及悬浮于编辑器角落的迷你书桌（右）。</sub>
</p>

### 座位与图鉴

在「**角色与座位**」中可调整同桌上限（1–3 位）、展示方式（自动、固定、隐藏）和角色形象。在「**成长图鉴 → 桌前伙伴**」中可查看排名、收藏进度，设置常驻伙伴或恢复自动轮换；小屋空闲时点击已解锁卡片可在桌前预览 3 秒。

<p align="center">
  <img src="docs/images/showcase-windows.png" width="840" alt="左侧为角色与座位设置界面，右侧为 C++ 齿轮机器人满五项长期收藏的成长图鉴。">
  <br>
  <sub>角色与座位设置（左），以及集齐五项长期收藏的 C++ 齿轮机器人（右）。</sub>
</p>

---

## 内置角色

三人同桌时，入座者中近 7 天提交轮次最多的坐中间。仅使用单个工具时，自动模式下只显示对应角色。

| <img src="docs/images/codex.png" width="64" alt="Codex 龙娘"> | <img src="docs/images/dsh.png" width="64" alt="dsh 鲸鱼娘"> | <img src="docs/images/antigravity.png" width="64" alt="Antigravity 双星猫娘"> |
| :---: | :---: | :---: |
| **Codex** | **DeepSeek Harness（dsh）** | **Antigravity** |
| 调用工具时敲键盘；开启本机任务记录后，长时间无输出期间也会保持进行状态。 | 空闲时慢速吃饭，任务运行时加快节奏。 | 任务开始时托起两颗星球，切换模型沿用同一座位。 |

其他本地工具可通过事件摘要接入，详见[社区接入示例](desktop/Community/README.md)。DeskRoost 只读取清单与摘要文件，不执行第三方脚本。

---

## 本地数据

- 全程本地运行，无服务器、无账号、无遥测上报。
- 接入器在内存中解析可能包含提示词、路径和代码的本机事件与日志，用于识别任务状态和文件类别。
- 不会打开 AI 修改的工作文件，不会在进度文件中写入对话正文，也不会干预或取消原有任务。
- 存档统一位于 `%LOCALAPPDATA%\SceneTable\Codex\`，沿用旧目录名以兼容历史版本升级。

<details>
<summary><b>详细规则与文档索引</b></summary>

- **桌前伙伴轮换**：按近 7 天跨工具合并的成功写入轮次排序，同一轮修改多个 TypeScript 文件只计 1 轮；并列时保留当前伙伴。
- **书架**：每轮成功写入文档最多添加 1 本书，每 15 本合订为 1 册烫金合订本。
- **文档**：[使用说明](desktop/README.md) · [项目架构](docs/PROJECT.md) · [构建测试](desktop/BUILD.md) · [素材与依赖](docs/SOURCES.md)

</details>

---

## 许可证

DeskRoost **1.1** 采用 [MIT 许可证](LICENSE) 发布。随附的 Zstandard（`desktop/vendor/zstd/`）保留其原有 [BSD-3-Clause 许可证](desktop/vendor/zstd/LICENSE)，其余参考来源见[素材与依赖](docs/SOURCES.md)。
