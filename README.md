<div align="center">

<img src="docs/images/wordmark.png" width="320" alt="DeskRoost">

<p>
  <strong>A pixel desktop home for coding agents on Windows.</strong><br>
  Shows live activity for Codex, dsh, and Antigravity, and grows 20 pixel companions from recognized file writes.
</p>

<p><img src="https://img.shields.io/badge/Windows-10%2F11_x64-4493F8?style=flat-square" alt="Windows 10/11 x64">&nbsp;<img src="https://img.shields.io/badge/.NET-4.8_WinForms-512BD4?style=flat-square" alt=".NET 4.8 WinForms">&nbsp;<img src="https://img.shields.io/badge/Local_Only-No_Server-2ea043?style=flat-square" alt="Local Only">&nbsp;<img src="https://img.shields.io/badge/release-v1.1-2ea043?style=flat-square" alt="v1.1">&nbsp;<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-f4c430?style=flat-square" alt="MIT License"></a></p>

<sub><b>English</b> · <a href="README.zh-CN.md">简体中文</a> · <a href="#quick-start">Quick start</a> · <a href="#showcases">Showcases</a> · <a href="#local-data">Local data</a> · <a href="desktop/README.en.md">Docs</a></sub>

<br>

<p>
  <a href="#quick-start"><img src="https://img.shields.io/badge/GET%20STARTED-4493F8?style=for-the-badge" height="38" alt="Get Started"></a>
  &nbsp;
  <a href="#showcases"><img src="https://img.shields.io/badge/SHOWCASES-2ea043?style=for-the-badge" height="38" alt="Showcases"></a>
</p>

<br>

<img src="docs/images/social.png" width="840" alt="DeskRoost pixel room at twilight with dsh, Codex, and Antigravity seated together.">

<br>
<sub>Native WinForms transparent window. Double-click for mini desk mode, or enable click-through from the context menu.</sub>

</div>

---

## Overview

DeskRoost is a lightweight Windows desktop widget that places **Codex**, **dsh** (DeepSeek Harness), and **Antigravity** in the same pixel room. Each seated character reflects its agent's current task state, while recognized file writes across all connected agents share a single growth save for 20 desk companions and a bookshelf.

## Quick start

Requires **Windows 10 or 11 x64** with **.NET Framework 4.8**.

DeskRoost follows the Windows display language by default. Right-click the room and open **Language / 语言** to switch between **English** and **简体中文**.

- **[Windows ZIP](https://github.com/OneWide/DeskRoost/releases/download/v1.1/DeskRoost-Windows-1.1.zip)**: extract the entire folder and run `DeskRoost.exe`. When upgrading, [keep your existing Codex plugin in place](desktop/README.en.md#upgrading).
- **From source** (pixel sprites are included in the repository):

```powershell
.\desktop\build.ps1 -OutputRoot .\artifacts\local -OfflineTests
.\artifacts\local\DeskRoost.exe
```

Right-click the room to complete initial setup:

1. **Connect agents**: select **Connect dsh** or **Connect Antigravity**. For Codex, open **Connect Codex…**, install the local plugin, restart Codex, and review its commands in `/hooks` before granting trust. Enable **Follow local Codex tasks** for long-running tasks.
2. **Import history**: select **Import history…** to scan available Codex sessions (including archived sessions) and enabled dsh and Antigravity logs. Running the import again does not double-count. Select **Import last 7 days…** to limit the scan to the last seven days.
3. **Track new writes**: enable **Track file writes** to count recognized file writes going forward. This option is off by default; manual import works independently.

---

## Showcases

<div align="center">
  <img src="docs/images/deskroost.gif" width="600" alt="DeskRoost 1.1 animation: three agents working with a blue bird and sleeping crab.">
  <br>
  <sub>The seated agent with the most turns in the last seven days takes the center seat.</sub>
</div>

### Companions

Twenty languages and document types each have a dedicated pixel companion. Active write turns over the last seven days across all connected agents determine which companion sits in front. General chat turns light up a [small desk lamp](docs/images/Conversation.png).

<p align="center">
  <img src="docs/images/companions.png" width="760" alt="Twenty companions from TypeScript bird and Rust crab to LaTeX owl and winged Markdown book.">
</p>

### Growth and keepsakes

Each companion unlocks three visual stages on active days **1, 3, and 7**. Multiple agents editing the same language on the same calendar day count as one active day.

<p align="center">
  <img src="docs/images/growth.png" width="620" alt="TypeScript companion on active days 1, 3, and 7.">
  <br>
  <sub>TypeScript on active days 1, 3, and 7: folded paper, bird, and messenger carrying a letter.</sub>
</p>

Five lifetime keepsakes unlock at **14, 30, 60, 100, and 365** cumulative active days (no consecutive streak required): a signature trick, an accessory, room furniture, a rare color palette, and a trophy.

<p align="center">
  <img src="docs/images/lifetime.png" width="720" alt="Five keepsakes for the TypeScript bird at 14, 30, 60, 100, and 365 active days.">
</p>

### Recovery

Only active days spent writing *other* companions' file types count as time away. Days off, chats, and edits to categories without companions are ignored. After **14, 21, and 28** active days away, a companion steps back to stage 2, stage 1, and asleep. Writing that file type again restores one stage per active day, while unlocked forms and keepsakes remain intact.

<p align="center">
  <img src="docs/images/showcase-recovery-en.png" width="840" alt="Go gopher asleep after 29 active days away and reviving on its first active day back.">
  <br>
  <sub>Asleep after 29 active days on other categories (left), reviving on day one back in Go (right).</sub>
</p>

### Display modes

The window can be dragged anywhere on screen. Double-click toggles between the full room and miniature desk. The context menu controls scale (1x–4x), day/night lighting, opacity, always-on-top, and click-through mode.

<p align="center">
  <img src="docs/images/showcase-modes.png" width="840" alt="Full daylight room on the left and miniature desk floating at the bottom-right corner of a dark editor on the right.">
  <br>
  <sub>Daylight room (left) and miniature desk positioned over an editor corner (right).</sub>
</p>

### Seats and collection

Use **Characters and Seats** to configure seat limits (1–3), display mode (auto, pinned, or hidden), and character skins. Use **Growth Journal → Companions** to inspect rankings, browse keepsakes, pin a companion, or preview any unlocked card for three seconds while idle.

<p align="center">
  <img src="docs/images/showcase-windows-en.png" width="840" alt="Character seats dialog on the left and the C++ gear robot with all five keepsakes on the right.">
  <br>
  <sub>Seat configuration dialog (left) and the C++ gear robot collection at 5/5 keepsakes (right).</sub>
</p>

---

## Agents

At a full three-seat table, the seated agent with the most submitted turns over the last seven days takes the middle seat. Single-agent users only see that agent's character in auto mode.

| <img src="docs/images/codex.png" width="64" alt="Codex"> | <img src="docs/images/dsh.png" width="64" alt="dsh"> | <img src="docs/images/antigravity.png" width="64" alt="Antigravity"> |
| :---: | :---: | :---: |
| **Codex** | **DeepSeek Harness (dsh)** | **Antigravity** |
| Types while tools run. Local task tracking keeps working state visible during long silences. | Eats rice while idle and speeds up when tasks are active. | Lifts two stars when a task starts. Switching models keeps the same seat. |

Additional local tools can report event summaries through the [community adapter format](desktop/Community/README.md). DeskRoost reads manifest and summary files only and does not execute third-party scripts.

---

## Local data

- DeskRoost runs locally with no server, account, or telemetry.
- Adapters parse local event streams and logs in memory (which may contain prompts, paths, and code) to determine task state and file categories.
- DeskRoost does not open the files edited by your agents, does not write conversation text to your save file, and never cancels or modifies agent tasks.
- Shared progress is stored in `%LOCALAPPDATA%\SceneTable\Codex\`. The folder retains the original project name so upgrades reuse existing saves.

<details>
<summary><b>Rules and documentation index</b></summary>

- **Front companion ranking**: sums recognized successful writes over the last seven days across connected agents. One turn touching multiple TypeScript files counts once; ties keep the current companion.
- **Bookshelf**: each turn with document edits adds 1 book; every 15 books bind into a gold-bound volume.
- **Documentation**: [User guide](desktop/README.en.md) · [Chinese guide](desktop/README.md) · [Architecture (Chinese)](docs/PROJECT.md) · [Build and tests (Chinese)](desktop/BUILD.md) · [Art and dependencies (Chinese)](docs/SOURCES.md)

</details>

---

## License

DeskRoost **1.1** is released under the [MIT License](LICENSE). Bundled Zstandard (`desktop/vendor/zstd/`) remains under its [BSD-3-Clause license](desktop/vendor/zstd/LICENSE). See [art and dependencies](docs/SOURCES.md) for reference notes.
