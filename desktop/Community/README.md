# DeskRoost 社区接入指南

想把其他 AI 工具接入 DeskRoost 1.0，只需让适配器在本机写入两个文件。`agent.json` 描述工具名称和角色，`events.jsonl` 逐行记录任务摘要。新工具与 Codex、dsh、Antigravity 共享桌前伙伴、书架和陪伴日。每个工具的座位按自己的提交轮次分配。桌景不会执行适配器脚本或命令，随附的 [emit.py](emit.py) 仅供开发者参考。

## 接入一个工具

1. 右键桌景，选择 **社区接入 → 打开接入目录**。为兼容已有适配器，数据目录沿用 `%LOCALAPPDATA%\SceneTable\Codex\Community`。请把数据写在这里，安装包里的 `Community` 文件夹只存放说明和示例。
2. 为工具新建一个子目录，例如 `my_agent`，在其中保存 UTF-8 编码的 `agent.json`。文件名和字段名固定。

   ```json
   {"id":"my_agent","name":"我的助手","skin":"gemini"}
   ```

3. 在工具自己的扩展或钩子中，将真实事件的摘要逐条追加至同目录的 `events.jsonl`。仅创建身份文件不会增加进度。下方给出了 Python 示例。
4. 右键桌景，选择 **社区接入 → 启用社区记录**。添加或修改适配器后可点 **重新加载**。在 **角色与座位** 调整显示，开启 **按写入类型布置** 后，后续的 `write` 才会实时计入伙伴排名和成长。
5. 要补回离线时的工作，选择 **补录近 7 天布景…**。选择 **继承历史成长…** 也能读取社区记录。两种方式对社区来源都只读取今天和前六个本地日期，均不受「按写入类型布置」开关影响。历史动作不会重播。

适配器 ID 必须与目录名完全相同，以小写英文字母开头，后续可含小写英文字母、数字、下划线或连字符，最长 32 个字符。`codex`、`dsh`、`antigravity` 和 Windows 保留设备名不可用。名称以文字或数字开头，最多 32 个字符，可用汉字、字母、数字、空格和 `._+()-`。皮肤可选 `codex`、`dsh` 或 `gemini`。只接受这三个字段，身份文件上限 4096 字节。按 ID 排序，最多识别 24 个适配器。

## 事件格式

使用 UTF-8，每行一个 JSON 对象，末尾写入换行符。每行最多 4096 字节。字段顺序任意，禁止额外字段和重复字段。事件形状示意如下，尖括号表示由真实事件提供的不透明 ID，时间也需换成事件发生的实际时间。

```text
{"time":<Unix 毫秒>,"session":"<会话 ID>","turn":"<轮次 ID>","kind":"start"}
{"time":<Unix 毫秒>,"session":"<会话 ID>","turn":"<轮次 ID>","kind":"write","items":["typescript","react"]}
```

| 字段 | 约定 |
| --- | --- |
| `time` | 13 位整数，Unix 毫秒。补历史时使用原始时间。未来时间会被忽略 |
| `session` | 同一个会话使用同一个 ID。并行对话必须分开 |
| `turn` | 每轮用户任务分配一个新 ID。这一轮的提交、工具和结束沿用它，补录也必须一致 |
| `kind` | 见下表。每个事件只表达一种状态 |
| `items` | 仅限 `write`，填写 1 至 16 个分类 ID，禁止传文件名或路径 |

会话和轮次标识限 1 至 128 个 ASCII 字符，可含英文字母、数字和 `_.:@-`。推荐使用工具自带的随机 ID 或在来源端生成稳定的摘要。相同 ID 在不同适配器间彼此隔离。请勿用标题、项目名、代码、命令、凭据或提示词作为 ID。给同一工具安装多个适配器会产生不同的身份，应只保留一个来源。

| 事件 | 何时发送 |
| --- | --- |
| `start` | 一轮真实的用户提交已被接受，每轮一次。仅打开工具、切换标签页、自动重试或子代理启动均不发 |
| `busy` | 从等待中恢复执行。长时间思考期间不需要心跳 |
| `model` | 模型返回有效响应 |
| `tool` | 使用工具，没有确认文件写入 |
| `wait` | 等待用户授权或回答 |
| `write` | 已确认新增或修改文件，附上实际成功写入的分类。失败、拒绝、只读和删除操作不发 |
| `end` | 本轮正常结束 |
| `abort` | 取消、中断或确认执行进程已经退出 |
| `error` | 本轮因错误终止，准备自动重试时不要发送 |

填写 `items` 时，Python 用 `python`，Rust 用 `rust`，C++ 用 `cpp`，TSX 用 `typescript` 和 `react`，Markdown 用 `markdown`。小屋会为 `markdown`、`latex`、`typst` 和 `pdf` 自动添加 `docs`。完整分类见 `emit.py` 的 `ITEMS`，未知分类会使整条记录失效。

## 事件怎样影响养成

- `start` 会增加这个来源的提交轮次，影响最近七天的座位分配。只聊天也能积累陪伴日，桌灯跟随陪伴日成长。适配器无需发送 `idle`，它也不是有效的文件类别。
- `write` 按轮次和类别去重。同一轮里连续发送三次成功的 `["typescript","react"]`，TypeScript 和 React 各记一轮，只有 TypeScript 参加桌前伙伴排名。再次补录时沿用同一个 `session`、`turn` 和原始事件时间。
- 一天内，社区来源与 Codex 分别用一轮任务写入 TypeScript，合计贡献两轮写入、一个 TypeScript 活跃日。每种伙伴在第 1、3、7 个活跃日解锁新造型。同样按累计活跃日在第 14、30、60、100、365 天解锁长期收藏。让其他伙伴常驻也会继续累计。只有当天确实写了其他伙伴对应的文件，才可能计为这类伙伴的离开日。参见[退化与复苏](../README.md#退化与复苏)。
- 同一轮写入 Markdown 和 LaTeX，各给对应的伙伴贡献一轮，共同为书架增加一本书。只有已确认的真实写入才能发送 `write`。

打开 **成长图鉴 → 桌前伙伴** 查看近七天排名。**全部足迹** 也列出不参与排名的类别。可用的 20 种伙伴与形态见[使用指南](../README.md#伙伴与形态)。

## 用 Python 发送真实回调

示例只依赖 Python 3.9 或更新版本的标准库。将 `emit.py` 放在你自己的适配器旁，在工具已经确认接受用户请求时调用这个函数。这里的 `event` 由你的工具提供，按工具的字段名调整。示例不创建目录或身份文件，也不会扫描历史、监听工具或为你注册钩子。

```python
import os
from pathlib import Path
from emit import emit

root = Path(os.environ["LOCALAPPDATA"]) / "SceneTable" / "Codex" / "Community"

def on_prompt_accepted(event):
    emit(root, "my_agent", event.session_id, event.turn_id, "start",
         timestamp_ms=event.timestamp_ms)

def on_file_written(event):
    if event.success and event.categories:
        emit(root, "my_agent", event.session_id, event.turn_id, "write",
             items=event.categories, timestamp_ms=event.timestamp_ms)

def on_finished(event):
    kind = "abort" if event.cancelled else "error" if event.failed else "end"
    emit(root, "my_agent", event.session_id, event.turn_id, kind,
         timestamp_ms=event.timestamp_ms)
```

工具若只提供命令钩子，运行 `python emit.py --help` 查看参数。需要显式传入 `--root`、`--agent`、`--session`、`--turn` 和 `--kind`，写入时另传 `--items`。实时事件可省略 `--time`，补历史时必须传入原始 Unix 毫秒。请由单个写入器按顺序追加，避免并发交错。不要把外部输入拼成 shell 命令。

## 运行边界与停用

- 小屋只读取本机固定盘上约定的两个普通文件，跳过重解析目录、软链接和多重硬链接。历史补录每个适配器最多读取文件末尾 8 MiB，合计最多 50,000 条可计入进度的摘要。适配器作者可在没有正在写入的事件时轮换旧日志。
- 启用时从已有文件的末尾开始跟踪。若工具崩溃后无法发出结束事件，小屋无法根据这份摘要确认进程状态。适配器应在恢复时确认真实状态，并在确认中断后发送 `abort`。不要根据长时间没有输出推断任务结束。
- 同一 Windows 账户下能修改这些文件的程序可以伪造记录。仅使用可信来源，在写入前过滤敏感信息。日志由适配器保管，关闭社区记录或清除小屋进度不会删除这份日志。
- 停用时先关闭工具侧的回调，再关闭小屋的社区记录。单独移除一个适配器时，将其子目录移出接入目录，再点 **重新加载**。原有成长记录仍然保留。

[返回 DeskRoost 使用指南](../README.md)
