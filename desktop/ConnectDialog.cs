using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

public sealed class ConnectDialog : Form {
    const string Plugin = "lighthouse@scenetable-desktop";
    static readonly Color Navy = Color.FromArgb(33,30,50), Slate = Color.FromArgb(53,48,76);
    static readonly Color Cream = Color.FromArgb(255,244,215), Gold = Color.FromArgb(255,205,126);
    static readonly Color Mint = Color.FromArgb(145,232,214), Muted = Color.FromArgb(200,193,218);
    readonly Timer timer = new Timer { Interval = 1000 };
    readonly string root, hooks, cli, prefix, commands;
    readonly Label feedback;
    readonly Button install;
    readonly Font normal = new Font(Ui.En ? "Segoe UI" : "Microsoft YaHei UI", 10f);
    readonly Font heading = new Font(Ui.En ? "Segoe UI" : "Microsoft YaHei UI", 17f, FontStyle.Bold);
    readonly Font code = new Font("Consolas", 10f);
    internal bool Installing { get { return !install.Enabled; } }

    public ConnectDialog(string pluginRoot, Func<DateTime> lastSeen, Icon icon) {
        root = Path.GetFullPath(pluginRoot).TrimEnd('\\','/');
        hooks = Path.Combine(root, @"plugins\lighthouse\hooks\hooks.json");
        commands = "codex plugin marketplace add '" + root.Replace("'", "''") +
                   "'\r\ncodex plugin add " + Plugin;
        cli = FindCodex(out prefix);
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = normal; Icon = icon; BackColor = Navy; ForeColor = Cream;
        Text = Desktop.Brand + Ui.T(" 连接 Codex", " Connect Codex");
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        MinimizeBox = false; MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        AutoScroll = true;
        ClientSize = new Size(612,540);
        var grid = new TableLayoutPanel {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 0, Padding = new Padding(22,16,22,15)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(grid);
        Label title = Line(Ui.T("连接 Codex", "Connect Codex"), Cream, 0);
        title.Font = heading;
        grid.Controls.Add(title);
        Label signal = Line("", Mint, 3);
        grid.Controls.Add(signal);
        EventHandler refresh = delegate {
            DateTime seen = lastSeen();
            signal.Text = seen == DateTime.MinValue
                ? Ui.T("正在等待本机 Codex 的首个信号", "Waiting for the first local Codex signal")
                : Ui.T("已收到本机信号  ", "Last local signal  ") + seen.ToString("MM/dd  HH:mm:ss");
        };
        timer.Tick += refresh;
        refresh(this, EventArgs.Empty);
        timer.Start();
        grid.Controls.Add(Line(Ui.T("01   安装本地插件", "01   Install the local plugin"), Gold, 19));
        grid.Controls.Add(Line(cli == null
            ? Ui.T("请在可使用 Codex CLI 的 PowerShell 中依次运行以下命令。",
                "Run these commands in order in a PowerShell session with the Codex CLI.")
            : Ui.T("可在此安装，也可以复制下列命令，在 PowerShell 中依次运行。",
                "Install here or copy the commands below and run them in order in PowerShell."), Muted, 4));
        grid.Controls.Add(Preview(commands, 80));
        var actions = Bar();
        install = ActionButton(Ui.T("安装插件…", "Install plugin…"), true, Install);
        if (cli != null) actions.Controls.Add(install);
        actions.Controls.Add(ActionButton(Ui.T("复制安装命令", "Copy commands"), cli == null, delegate { Copy(commands, feedback); }));
        var review = ActionButton(Ui.T("查看钩子", "View hooks"), false, ShowHooks);
        actions.Controls.Add(review);
        grid.Controls.Add(actions);
        feedback = Line(Ui.T("安装前可查看 hooks.json 中的命令。", "You can review the commands in hooks.json before installing."), Muted, 4);
        grid.Controls.Add(feedback);
        grid.Controls.Add(Line(Ui.T("02   在 Codex 中确认", "02   Review hooks in Codex"), Gold, 17));
        grid.Controls.Add(Line(Ui.T("重启 Codex，输入 /hooks，核对 lighthouse 的命令后再决定是否信任。发起一轮新任务，观察上方的信号时间和角色动作。",
            "Restart Codex and enter /hooks. Review the lighthouse commands before deciding whether to trust them. Start a task to see the signal time update and your character get to work."), Cream, 5));
        grid.Controls.Add(Line(Ui.T("插件只发送工作状态、模型类别、临时轮次标识和文件类别。退出桌景后停止接收，可手动补录近 7 天的记录。",
            "The plugin sends only task status, model family, a temporary turn ID and file categories. After reopening DeskRoost, choose “Import last 7 days…” to catch up."), Muted, 12));
        var bottom = Bar();
        bottom.Margin = new Padding(0,15,0,0);
        Button close = ActionButton(Ui.T("关闭", "Close"), false, delegate { Close(); });
        bottom.Controls.Add(close);
        bottom.Controls.Add(ActionButton(Ui.T("卸载说明", "How to uninstall"), false, delegate {
            Details(Ui.T("卸载本地插件", "Uninstall the local plugin"),
                Ui.T("在 PowerShell 中先移除插件，再移除本地插件源。完成后重启 Codex。桌景进度将保留。",
                    "In PowerShell, remove the plugin first, then its local marketplace. Restart Codex when done. DeskRoost keeps your progress."),
                "codex plugin remove " + Plugin + "\r\ncodex plugin marketplace remove scenetable-desktop", true);
        }));
        grid.Controls.Add(bottom);
        CancelButton = close;
        ResumeLayout(true);
        Load += delegate {
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            int width = Math.Min(ClientSize.Width, work.Width - 30);
            int needed = grid.GetPreferredSize(new Size(width,0)).Height;
            ClientSize = new Size(width, Math.Min(needed + 4, Math.Max(180, work.Height - 70)));
            ActiveControl = review;
            CenterToScreen();
        };
    }

    static Label Line(string text, Color color, int top) {
        return new Label { Text = text, AutoSize = true, Dock = DockStyle.Fill, UseMnemonic = false,
            ForeColor = color, Margin = new Padding(0,top,0,0) };
    }
    static FlowLayoutPanel Bar() {
        return new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0,7,0,0) };
    }
    TextBox Preview(string content, int height) {
        return new TextBox { Text = content, Multiline = true, WordWrap = true, ReadOnly = true,
            Height = height, Dock = DockStyle.Fill, ScrollBars = content.Length > 170 ? ScrollBars.Vertical : ScrollBars.None,
            Margin = new Padding(0,8,0,0),
            BorderStyle = BorderStyle.FixedSingle, Font = code, ForeColor = Mint, BackColor = Color.FromArgb(23,21,37) };
    }
    static Button ActionButton(string name, bool primary, EventHandler action) {
        var button = new Button { Text = name, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat, ForeColor = primary ? Navy : Cream, BackColor = primary ? Gold : Slate,
            Padding = new Padding(11,5,11,5), Margin = new Padding(0,0,9,3), UseVisualStyleBackColor = false };
        button.FlatAppearance.BorderSize = 0;
        button.Click += action;
        return button;
    }
    static void Copy(string value, Label status) {
        try { Clipboard.SetText(value); status.Text = Ui.T("已复制，可粘贴到 PowerShell。", "Commands copied. Paste them into PowerShell."); }
        catch (Exception) { status.Text = Ui.T("剪贴板暂不可用，请选中文本手动复制。", "Clipboard unavailable. Select the text and copy it manually."); }
    }
    void ShowHooks(object sender, EventArgs e) {
        try {
            if (new FileInfo(hooks).Length > 65536) throw new IOException();
            Details(Ui.T("查看钩子", "View hooks"), hooks, File.ReadAllText(hooks), false);
        } catch (Exception) { feedback.Text = Ui.T("未能读取 hooks.json，请确认解压了完整的插件目录。",
            "Could not read hooks.json. Check that you extracted the full plugin folder."); }
    }
    void Details(string title, string note, string content, bool copy) {
        using (var window = new Form { Text = title, Font = normal, Icon = Icon, BackColor = Navy, ForeColor = Cream,
            StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, AutoScroll = true,
            AutoScaleDimensions = new SizeF(96,96), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(570, copy ? 280 : 460) }) {
            var grid = new TableLayoutPanel { Padding = new Padding(20), Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var info = Line(note, Cream, 0);
            grid.Controls.Add(info);
            grid.Controls.Add(Preview(content,100));
            var bar = Bar();
            if (copy) bar.Controls.Add(ActionButton(Ui.T("复制卸载命令", "Copy uninstall commands"), true, delegate { Copy(content,info); }));
            var close = ActionButton(Ui.T("关闭", "Close"), false, delegate { window.Close(); });
            bar.Controls.Add(close);
            grid.Controls.Add(bar);
            window.Controls.Add(grid);
            window.CancelButton = close;
            window.ShowDialog(this);
        }
    }

    // Invoke the actual executable without cmd.exe, shell expansion or elevation.
    // npm's Windows shim is only used to locate the adjacent official JS entry.
    static string FindCodex(out string argumentPrefix) {
        argumentPrefix = "";
        string[] directories = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';');
        foreach (string part in directories) {
            try {
                string dir = part.Trim().Trim('"');
                if (!IsLocal(dir)) continue;
                string binary = Path.Combine(dir,"codex.exe");
                if (File.Exists(binary)) return binary;
                string entry = Path.Combine(dir,@"node_modules\@openai\codex\bin\codex.js");
                if (!File.Exists(Path.Combine(dir,"codex.cmd")) || !File.Exists(entry)) continue;
                foreach (string candidate in directories) {
                    string nodeDir = candidate.Trim().Trim('"');
                    if (!IsLocal(nodeDir)) continue;
                    string node = Path.Combine(nodeDir,"node.exe");
                    if (!File.Exists(node)) continue;
                    argumentPrefix = "\"" + entry + "\" ";
                    return node;
                }
            } catch (ArgumentException) { }
        }
        return null;
    }
    static bool IsLocal(string dir) {
        return dir.Length >= 3 && Char.IsLetter(dir[0]) && dir[1] == ':' && (dir[2] == '\\' || dir[2] == '/');
    }
    bool RunCli(string args) {
        using (var proc = Process.Start(new ProcessStartInfo(cli, prefix + "plugin " + args) {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = root,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        })) {
            proc.StandardInput.Close();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            return proc.WaitForExit(20000) && proc.ExitCode == 0;
        }
    }
    async void Install(object sender, EventArgs e) {
        if (cli == null || !File.Exists(hooks) || !File.Exists(Path.Combine(root,@"plugins\lighthouse\SceneTableHook.exe"))) {
            feedback.Text = Ui.T("缺少插件文件，请解压完整桌景包。", "Missing plugin files. Extract the entire DeskRoost ZIP."); return;
        }
        string prompt = Ui.T("将为当前用户注册本地插件源并安装 {0}。\r\n\r\n插件目录\r\n{1}\r\n\r\n执行程序\r\n{2}\r\n{3}\r\n\r\n不会自动信任钩子。确认安装吗？",
            "Register the local marketplace and install {0} for this user?\r\n\r\nPlugin folder\r\n{1}\r\n\r\nExecutable\r\n{2}\r\n{3}\r\n\r\nYou decide which hooks to trust in Codex.",
            Plugin, root, cli, prefix);
        if (MessageBox.Show(this,prompt,Ui.T("安装 Codex 插件", "Install the Codex plugin"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        install.Enabled = false;
        feedback.Text = Ui.T("正在向 Codex 注册插件源…", "Registering the local marketplace with Codex…");
        try {
            bool added = await Task.Run(() => RunCli("marketplace add \"" + root + "\""));
            if (IsDisposed) return;
            if (!added) { feedback.Text = Ui.T("未确认插件源注册成功，请在 PowerShell 检查命令输出。",
                "Could not confirm registration. Run the first command in PowerShell for details."); return; }
            feedback.Text = Ui.T("已注册插件源，正在安装插件…", "Marketplace registered. Installing the plugin…");
            bool ok = await Task.Run(() => RunCli("add " + Plugin));
            if (!IsDisposed) feedback.Text = ok
                ? Ui.T("已安装，请重启 Codex 后在 /hooks 审查命令。", "Plugin installed. Restart Codex and review the commands in /hooks.")
                : Ui.T("已注册插件源，请在 PowerShell 中检查第二条命令。",
                    "Marketplace registered. Run the second command in PowerShell for details.");
        } catch (Exception) {
            if (!IsDisposed) feedback.Text = Ui.T("未能完成安装，请复制命令在 PowerShell 中检查。",
                "Installation failed. Copy and run the commands in PowerShell for details.");
        } finally { if (!IsDisposed) install.Enabled = true; }
    }
    protected override void Dispose(bool disposing) {
        if (disposing) { timer.Dispose(); }
        base.Dispose(disposing);
        if (disposing) { normal.Dispose(); heading.Dispose(); code.Dispose(); }
    }
}
