# DeskRoost v1.1

[简体中文](README.md)

DeskRoost shows Codex, dsh, and Antigravity in a floating pixel room on Windows. The characters show what each agent is doing. Together, the files they write grow 20 desk companions and fill the bookshelf.

## Getting started

1. On **Windows 10 or 11 x64** with **.NET Framework 4.8**, extract the entire `DeskRoost-Windows-1.1.zip` archive. Keep the `DeskRoost` folder where you want to run the app and open `DeskRoost.exe`.
2. Right-click the room or the lighthouse icon in the system tray. Connect the agents you use by following the steps below.
3. Choose **Import history…** to bring in past work, or **Import last 7 days…** to include only today and the previous six days.
4. Turn on **Track file writes** to count new edits toward growth. It is off by default. Manual imports work independently.

### Language

Right-click and choose **Language / 语言 → English** or **简体中文**. In Chinese, the menu reads **语言 / Language**. The change takes effect immediately and persists across restarts.

**Use system language** is the default. DeskRoost uses Simplified Chinese when the Windows display language is Chinese and English otherwise.

## Upgrading

1. If **More → Start with Windows** is on, turn it off, then choose **Exit DeskRoost**.
2. Extract the new ZIP to a temporary folder. Copy `DeskRoost.exe`, `README.md`, `README.en.md`, `LICENSE`, `vendor`, and `Community` into the existing installation folder. **Leave the original `CodexPlugin` folder in place** so Codex keeps its existing plugin registration.
3. Launch `DeskRoost.exe`, update any shortcuts, and re-enable startup if needed. DeskRoost reuses your settings and progress. To fill in missing dates, enable the relevant agents and choose **Import history…**.

## Connecting agents

### Codex

1. Install a local Codex CLI with plugin and hook support. Open **Connect Codex… → View hooks** to review the commands.
2. Choose **Install plugin…** and confirm. If the button is unavailable, choose **Copy commands** and run both commands in PowerShell where the Codex CLI is available.
3. Restart Codex. In `/hooks`, review the `lighthouse` commands and decide whether to trust them. Start a new task and check **Last local signal** in the connection window.
4. Enable **Follow local Codex tasks** to keep the working animation active during long pauses in output. The plugin supplies live submission counts. The task watcher follows the local session log.

Codex logs live under `%USERPROFILE%\.codex\sessions` or `%CODEX_HOME%\sessions`. With only hook signals, DeskRoost usually returns to idle after three quiet seconds. Use the same Windows account for both apps. Hooks running in WSL, containers, or remote sessions may be unable to reach the local receiver.

### DeepSeek Harness (dsh)

Start a local dsh session, then enable **Connect dsh**. DeskRoost reads v4 main sessions in `%USERPROFILE%\.dsh\sessions` or `%DSH_HOME%\sessions`. Keep `vendor\zstd` alongside the executable to read compressed sessions. Only recognized, successful file operations count toward growth. Shell commands that write files indirectly may go uncounted.

### Antigravity

Enable **Connect Antigravity** after starting a local conversation. DeskRoost reads compatible transcripts under `%USERPROFILE%\.gemini\` and checks the local conversation index. Without the index, long-running tasks and their end times can be harder to detect. Switching models keeps the same seat.

For other tools, open **Community adapters → View examples**. The [adapter guide](Community/README.md) and [Python example](Community/emit.py) show how to provide local event summaries.

## Using the room

| Action | Result |
| --- | --- |
| Drag the room or double-click it | Move it or toggle **Mini desk**. |
| **Size, lighting and opacity** | Choose a scale from 1× to 4×, set the lighting, and adjust transparency. |
| **Always on top** or **Click-through** | Keep the room visible or send clicks to the window underneath. Click the tray icon to restore dragging. |
| **Sessions** | Pick an agent and start time. **Hide this turn** silences its animation while the task continues. |
| **More → Export transparent PNG…** | Save the current room with a transparent background. |
| **Hide to tray** | Stop drawing the room while continuing to track activity. Click the tray icon to show it again. |

### Seats and companions

Open **Characters and Seats** to choose up to three agents. **Pin** reserves a seat. **Auto** favors active tasks, then recent submissions. **Hide** keeps the agent off the desk while its work still counts. At a full table, the seated agent with the most submitted turns in the last seven days sits in the middle. If your room is empty, start a task, import history, or pin a character.

Open **Growth Journal → Companions** to see which file type leads the last seven days. Choose **Pin to desk** to keep a favorite in front or **Resume auto** to follow the rankings again.

Each turn counts once per file type. If three agents edit TypeScript on the same day, the bluebird gains one active day. New forms unlock on days **1, 3, and 7**. Keepsakes unlock on days **14, 30, 60, 100, and 365**.

After **14** active days spent writing only other companions’ file types, a stage 3 companion drops to stage 2. At **21** days it returns to stage 1, and at **28** it falls asleep. Days off and chat-only days pause this count. Each day back restores one stage. Unlocked forms and keepsakes stay in the journal.

The **Diary** shows days together and books. Chats help the desk lamp grow. Each turn with document edits adds one book, and every 15 books form a volume. **Activity** lists all recorded file types.

## Local data and privacy

DeskRoost processes agent events and local logs in memory. They can contain prompts, code, and paths. The app runs locally, without telemetry, and does not open the files your agents edit.

`%LOCALAPPDATA%\SceneTable\Codex\` holds `settings.json` for preferences and `activity.json` for shared progress. The save keeps active dates, totals, and seven days of turn counts and deduplication markers. Conversation text and filenames stay out of the save.

**Import history…** includes archived Codex sessions and enabled dsh and Antigravity sources. Only the latest seven days affect rankings, seats, and new books. Earlier dates restore growth. Community imports cover the latest seven days. Repeating an import with the same turn IDs does not add duplicate credit.

## Clearing activity and uninstalling

**More → Clear activity…** permanently deletes progress, companion preferences, books, and automatic upgrade backups after confirmation. Your agents’ own files and conversations remain intact. You can keep your progress when uninstalling.

1. Turn off **More → Start with Windows** if enabled.
2. If you installed the Codex plugin, run these commands in PowerShell, then restart Codex.

   ```powershell
   codex plugin remove lighthouse@scenetable-desktop
   codex plugin marketplace remove scenetable-desktop
   ```

3. Choose **Exit DeskRoost**. Remove the extracted folder and any shortcuts. Keep the local data folder if you plan to reinstall.
