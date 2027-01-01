# DeskRoost 项目导览

DeskRoost 1.1 的书桌有两套独立的排名。近七天向哪个 AI 提交的任务多，决定三位角色中谁坐中间。哪类文件的写入轮次多，决定哪个伙伴站在桌前。所有工具共用一份成长记录。累计活跃日解锁形态和收藏，最近一段时间的工作方向影响伙伴当前的样子。

![三位角色在同一张桌上做不同的事](images/Agents.png)

## 一轮任务怎样改变桌景

假设刚开始使用小屋，已接入 Antigravity 并开启「按写入类型布置」。第一轮任务是修改 TypeScript 组件，再写一份 Markdown 说明。

| 发生的事 | 桌面上看到的变化 | 进度变化 |
| --- | --- | --- |
| 发送消息，客户端记录窗口提交标记 | 双星猫娘抬手，头顶出现思考气泡 | 暂时不计数 |
| 日志确认了一次用户提交 | 如果任务还没结束，角色继续工作 | Antigravity 近七天轮次加一，今天记为一个陪伴日 |
| 工具成功写入 `main.tsx` | 桌前出现一张折纸，架上出现 React 图标 | TypeScript 与 React 各记 1 个活跃日和 1 轮写入，只有 TypeScript 有专属伙伴 |
| 工具成功修改 `README.md` 三次 | 书架添一本书，TypeScript 并列保留主位 | Markdown 和文档各记 1 轮，Markdown 也解锁第一个形态 |
| 同一对话、同一轮任务持续显示空闲 | 收工，随后回到待机 | 收工动画本身不增加进度 |
| 稍后再点一次「补录近 7 天布景…」 | 已有陈设留下，不重播这轮动作 | 同一轮的相同类别不再累计 |

同一天再用 Codex 写 TypeScript，Codex 增加一次提交，TypeScript 的写入变成 2 轮，活跃日仍是 1 天。第二天用 dsh 继续改，增加到 3 轮和 2 个活跃日。第三个活跃日，信使蓝鸟才会展翅。在 Antigravity 里从 Gemini 换成 Claude，仍然使用 Antigravity 的座位。

## 记录怎样变成画面

```text
Codex 插件和任务记录      dsh 日志      Antigravity 日志与状态库      社区摘要
         └───────────────────┴───────────────────┴─────────────────┘
                                     ↓
                              Activity 汇总
                      ┌──────────────┴──────────────┐
                 当前对话状态                 近七天记录与累计成长
                 思考、工具、等待             提交、写入、活跃日、书架
                      └──────────────┬──────────────┘
                                     ↓
             Roster 选座  +  Activity.Front 选伙伴  +  PartnerProgress 算形态
                                     ↓
                            Moments 安排动作
                                     ↓
                      Scene 合成像素 → Desktop 显示
```

[Desktop.cs](../desktop/Desktop.cs) 的 `Pulse()` 大约每 125 毫秒运行一次。它从各个接入器取出新消息，更新状态和进度，决定当前的座位与动作，最后绘制一帧。后台读日志的节奏与绘制帧率相互独立。

### 为什么要把动作和进度分开

[Activity.cs](../desktop/Activity.cs) 有两条主要处理路径。

- **动作**由 `Observe` 接收。它区分工具、会话和轮次，所以关闭一条对话不会让其他对话一起收工。思考可以持续很久，单次工具气泡消失后，已确认运行中的任务仍能保持工作姿态。
- **进度**由 `Credit`、`Import` 和 `ImportArchive` 处理。它们按轮次和类别去重。选座依据真实提交，桌前伙伴的排名依据各类写入。对同一类型连续调用十次写入工具，也只贡献一轮。

Codex 插件还有一个入口 `Receive`，同时提供短时动作、提交和写入类别。在只有后续钩子、没有提交钩子的情况下，今日轮次可能已经变化，近七天选座次数仍没增加。这是两个数字可能不同的原因。

### 为什么三种工具要分别适配

| 工具 | 观察任务的方式 | 需要注意的情况 |
| --- | --- | --- |
| Codex | [插件](../desktop/hook/Hook.cs)把摘要发到当前用户的[本机管道](../desktop/Local.cs)，[任务跟踪](../desktop/TaskFeed.cs)另外读取开始与结束 | 开启「跟随 Codex 本机任务记录」可以看到动作。实时提交计数仍需插件，旧记录可用补录恢复 |
| dsh | [解析主会话](../desktop/DshReader.cs)，[跟踪日志和写锁](../desktop/DshFeed.cs) | 会话可能是压缩文件，分支还会继承旧内容，要避免重复计入 |
| Antigravity | [窗口提交和任务跟踪](../desktop/AntigravityFeed.cs)、[只读状态索引](../desktop/AntigravityIndex.cs)、[会话记录](../desktop/AntigravityReader.cs) | 窗口提交、数据库提交和日志落盘的时间不同。漏看 SQLite 预写日志，就可能只补到了历史，错过当时的动作 |
| 社区工具 | [读取事件摘要](../desktop/CommunityFeed.cs) | 接入器自行报告事件，小屋不能替它核验真实性。程序不会加载第三方脚本 |

小屋观察到的是客户端给出的线索。进程还在运行，不代表每条对话都还在忙。状态无法确认时，可以右键查看「对话状态」并单独隐藏一轮，不会取消原工具的任务。

## 谁坐中间

打开「角色与座位」。图中的 Antigravity 尚未接入，但已为双星猫娘固定座位。固定座位不会自动开启接入。

![座位和形象设置，Codex 24 轮居中](images/Cast.png)

[选座规则](../desktop/Roster.cs)分两步。

1. 先选人。隐藏的来源不入座。固定角色先入座，再优先选择工作中或等待确认的工具，剩余名额按今天和前六天的真实提交轮次分配。没用过的工具不会自动出现。
2. 再排位置。三人同桌时，入座者中轮次最多的坐中间。并列看最近一次提交到哪一分钟，仍相同看列表顺序。两侧按列表顺序排列。固定保证有座，不能指定中间位置。

切换角色形象不会改变工作记录的归属。例如，给 Codex 换成鲸鱼娘后，它的工作仍计在 Codex 名下。没有入座的已接入来源也能贡献成长。

## 谁来到桌前

![成长图鉴展示近七天写入轮次和选中伙伴的三个阶段](images/Album.png)

1. **按轮统计。** `Activity.WriteTurns` 合计今天和前六天的写入。Codex、dsh、Antigravity 与启用的社区适配器贡献到同一组类别。只有[伙伴表](../desktop/art/partners.mjs)里的 20 种文件类型参与竞争。React、JSON、PDF 等类别保留足迹和累计进度。
2. **选择伙伴。** `Activity.Front` 优先使用手动设为常驻的伙伴。自动模式下选择近七天写入轮次最多的伙伴。并列时保留原先的第一名，否则优先最近写入的伙伴，再按伙伴表顺序决定。没有符合条件的写入时，桌前留一盏灯。老用户启用小蛇留桌睡眠后，无候选时会保留小蛇。
3. **按天成长。** 累计活跃 1、3、7 天依次解锁三种形态。不同工具同一天写入同一类型，只增加 1 天。`PartnerStage` 返回历史最高阶，`Activity.Progress` 另算当前形态和长期收藏。完整列表见[伙伴与形态](../desktop/README.md#伙伴与形态)。
4. **分别绘制。** [Scene.cs](../desktop/Scene.cs) 在桌前绘制当前伙伴，跳过架子或鱼缸中相同的类型。小蛇沿用专属的台灯、睡眠和送书签动画。其他伙伴从图集中取帧，迷你模式也会显示。

**成长图鉴** 直接读取内存中的进度。「桌前伙伴」能浏览、预览及指定常驻，「全部足迹」还会显示没有专属伙伴的类别。「小屋日记」展示陪伴日和书架。累计 3 个陪伴日后，角色收工会伸懒腰。每轮成功写入文档最多添一本书，15 本合订一册。

## 换了工作方向，伙伴会怎样

假设你累计写了 60 天 Go，工匠地鼠已经戴上护目镜。接着休假一个月，它仍是三阶。回来后只写 TypeScript 和 Markdown，地鼠才开始计算离开的天数。

| 连续只写其他伙伴对应文件的天数 | 工匠地鼠的当前形态 |
| --- | --- |
| 0 到 13 天 | 保持原样 |
| 14 到 20 天 | 最高二阶 |
| 21 到 27 天 | 最高一阶 |
| 28 天起 | 休眠 |

![Go 已累计活跃 60 天，离开 29 个活跃日后休眠，图鉴仍保留三种形态和三件长期收藏](images/Recovery.png)

重新写 Go 的第一天，地鼠[从休眠回到一阶](images/Reviving.png)。当天再用另外两个工具写 Go，仍然只恢复一阶。之后再有两个 Go 活跃日，就能回到三阶。中途又去写其他语言，它会从当前形态继续计算离开天数。设为常驻只影响位置。

[PartnerProgress.cs](../desktop/PartnerProgress.cs) 按本地日期依次处理所有来源的写入。每种伙伴从解锁当天开始计算。同一天只要写过自己的类型，就算活跃并清零离开天数。只写其他伙伴对应的类型才算离开一天。休假、纯聊天、只改 JSON 等没有专属伙伴的文件，都让计数停在原处。

### 长期收藏

![C++ 齿轮机器人解锁全部五项长期收藏](images/Awards.png)

| 累计活跃日 | 解锁内容 | 伙伴在桌前时怎样显示 |
| --- | --- | --- |
| 14 天 | 专属动作 | 三阶时约每 15 秒表演一次 |
| 30 天 | 随身配饰 | 三阶时穿戴 |
| 60 天 | 房间陈设 | 回退或休眠后仍摆在身旁 |
| 100 天 | 稀有异色 | 三阶时换色 |
| 365 天 | 周年金杯 | 与房间陈设一起保留 |

收藏看累计天数，无需连续使用。回退和休眠都不会扣除天数或收回收藏。小屋空闲时，点击已解锁的形态或收藏卡片，可在桌前预览 3 秒，随后恢复原来的伙伴和状态。新任务到来会提前结束预览。预览不会改变常驻设置、排名或复苏进度。

**桌灯** 从第一天就可见。它按陪伴日解锁形态和同样的五档收藏，提交普通对话也能积累陪伴日。所有工具同一天合计一次，桌灯不会回退或休眠。

## 旧工作怎样继承

| 入口 | 读取范围 | 怎样合并 |
| --- | --- | --- |
| 补录近 7 天布景… 或 `--import-week` | Codex 常规会话与其他已启用来源，按本地日历取今天和前六天 | 补齐写入轮次、座位、书本、各类活跃日和陪伴日 |
| 继承历史成长… 或 `--import-history` | Codex 的 `sessions` 和 `archived_sessions`，以及已开启的 dsh 和 Antigravity 可识别历史。社区来源仍只取七天 | 七天内沿用近期规则，更早的记录只补陪伴日和各类型活跃日，不会将旧书或旧轮次加到本周 |

两种导入都由用户主动发起，独立于实时分类开关。[HistoryScan](../desktop/History.cs) 逐个处理主会话文件。三个内置来源都跳过能明确识别的子会话。近期记录保留按轮次核对所需的摘要，更早的记录压缩为逐日类别集合。[Activity.cs](../desktop/Activity.cs) 再把三个来源的日期合并，同一天、同一类别只累计一次。重复导入不会重播旧动作。

所有工具共用 `%LOCALAPPDATA%\SceneTable\Codex\activity.json`。语言、窗口与角色偏好保存在同目录的 `settings.json`。v1.1 沿用 v0.9 的存档格式 3，长期保留可确认的陪伴日、各类型活跃日期、累计值和伙伴偏好。已有日期直接参与退化、复苏和长期收藏计算。逐日的提交次数、写入轮次、最近活跃分钟及去重标记只保留七天。

补入更早的记录后，`Activity.Progress` 会按日期重新计算。例如补到某天的 Go 写入，原来只写 TypeScript 的那天就变成了地鼠的活跃日。计算结果缓存在内存里，新增日期、跨日或清空进度后才需要重算。

格式 1 和 2 的存档没有完整的逐类写入轮次。新版先保留旧总数，近期按每个已知活跃日至少一轮估算。补录时用轮次标识和类别生成的短散列找回明细，避免再添书。更早的日期优先补齐旧总数中缺失的日期，无法确认的时段不推算退化。已删除的源记录无法精确还原。由格式 2 迁移时保留 `activity.before-v0.9.json`，直接从格式 1 升级则保留 `activity.before-v0.5.json`。详见[升级与回退](../desktop/README.md#从旧版本升级)。

接入器在本机内存里解析可能包含对话、代码和路径的记录。进度文件不保存原文、完整文件名或工作路径。排查问题请优先使用虚构样本，不要上传自己的原始日志。

## 第一次改代码，从哪里下手

| 想改什么 | 先打开 | 用什么验证 |
| --- | --- | --- |
| 桌面入口和单实例启动 | [Program.cs](../desktop/Program.cs) | 第二次打开小屋会唤回已有窗口 |
| 界面语言和系统默认值 | [Ui.cs](../desktop/Ui.cs)、[Local.cs](../desktop/Local.cs) | [语言测试](../desktop/tests/LanguageTests.cs) |
| 右键菜单、缩放、托盘 | [Desktop.cs](../desktop/Desktop.cs) 的 `RebuildMenu` | [窗口测试](../desktop/tests/WindowTests.cs) |
| 谁出场、谁坐中间 | [Roster.cs](../desktop/Roster.cs) | [座位测试](../desktop/tests/RosterTests.cs) |
| 哪些文件添书或点亮物件 | [FileTypes.cs](../desktop/hook/FileTypes.cs) 和 [物件表](../desktop/art/lib/catalog.mjs) | [历史测试](../desktop/tests/HistoryTests.cs)及钩子检查 |
| 退化、复苏和长期收藏门槛 | [PartnerProgress.cs](../desktop/PartnerProgress.cs)、[Activity.cs](../desktop/Activity.cs) | [日期重放测试](../desktop/tests/PartnerProgressTests.cs) |
| 形态预览、收工和送书签 | [Moments.cs](../desktop/Moments.cs)、[GrowthDialog.cs](../desktop/GrowthDialog.cs) | [成长测试](../desktop/tests/GrowthTests.cs)、[收藏测试](../desktop/tests/AwardTests.cs) |
| 桌前伙伴、历史继承与排名 | [Partners.cs](../desktop/Partners.cs)、[伙伴图集](../desktop/art/partners.mjs)、[Activity.cs](../desktop/Activity.cs) | [排名和迁移测试](../desktop/tests/PartnerStatsTests.cs)、[图鉴操作测试](../desktop/tests/WindowTests.cs) |
| 角色外观和动作 | [guests.mjs](../desktop/art/guests.mjs) 画图，[Scene.cs](../desktop/Scene.cs) 组合图层 | 重新生成图集，再跑[绘制测试](../desktop/tests/DuoSceneTests.cs) |
| 支持另一款 AI 工具 | 先读[社区事件格式](../desktop/Community/README.md)，已有形象可以复用 | [社区接入测试](../desktop/tests/CommunityFeedTests.cs) |

第一次读源码可以顺着 `Desktop.Pulse`、`Roster.Seats`、`Activity.Front` 和 `Scene.Paint` 看一帧画面怎样生成，再回头追踪某个接入器。

[中文首页](../README.zh-CN.md)　[构建和测试](../desktop/BUILD.md)
