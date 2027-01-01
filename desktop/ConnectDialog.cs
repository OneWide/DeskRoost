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
    readonly Font normal = new Font("Microsoft YaHei UI", 10f);
    readonly Font heading = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
    readonly Font code = new Font("Consolas", 10f);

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
        Text = Desktop.Brand + " 连接 Codex";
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
        Label title = Line("连接 Codex", Cream, 0);
        title.Font = heading;
        grid.Controls.Add(title);
        Label signal = Line("", Mint, 3);
        grid.Controls.Add(signal);
        EventHandler refresh = delegate {
            DateTime seen = lastSeen();
            signal.Text = seen == DateTime.MinValue
                ? "正在等待本机 Codex 的首个信号"
                : "已收到本机信号  " + seen.ToString("MM/dd  HH:mm:ss");
        };
        timer.Tick += refresh;
        refresh(this, EventArgs.Empty);
        timer.Start();
        grid.Controls.Add(Line("01   安装本地插件", Gold, 19));
        grid.Controls.Add(Line(cli == null
            ? "请在可使用 Codex CLI 的 PowerShell 中依次运行以下命令。"
            : "可在此安装，也可以复制下列命令，在 PowerShell 中依次运行。", Muted, 4));
        grid.Controls.Add(Preview(commands, 80));
        var actions = Bar();
        install = ActionButton("安装插件…", true, Install);
        if (cli != null) actions.Controls.Add(install);
        actions.Controls.Add(ActionButton("复制安装命令", cli == null, delegate { Copy(commands, feedback); }));
        var review = ActionButton("查看钩子", false, ShowHooks);
        actions.Controls.Add(review);
        grid.Controls.Add(actions);
        feedback = Line("安装前可查看 hooks.json 中的命令。", Muted, 4);
        grid.Controls.Add(feedback);
        grid.Controls.Add(Line("02   在 Codex 中确认", Gold, 17));
        grid.Controls.Add(Line("重启 Codex，输入 /hooks，核对 lighthouse 的命令后再决定是否信任。发起一轮新任务，观察上方的信号时间和角色动作。", Cream, 5));
        grid.Controls.Add(Line("插件只发送工作状态、模型类别、临时轮次标识和文件类别。退出桌景后停止接收，可手动补录近 7 天的记录。", Muted, 12));
        var bottom = Bar();
        bottom.Margin = new Padding(0,15,0,0);
        Button close = ActionButton("关闭", false, delegate { Close(); });
        bottom.Controls.Add(close);
        bottom.Controls.Add(ActionButton("卸载说明", false, delegate {
            Details("卸载本地插件", "在 PowerShell 中先移除插件，再移除本地插件源。完成后重启 Codex。桌景进度将保留。", 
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
        try { Clipboard.SetText(value); status.Text = "已复制，可粘贴到 PowerShell。"; }
        catch (Exception) { status.Text = "剪贴板暂不可用，请选中文本手动复制。"; }
    }
    void ShowHooks(object sender, EventArgs e) {
        try {
            if (new FileInfo(hooks).Length > 65536) throw new IOException();
            Details("查看钩子", hooks, File.ReadAllText(hooks), false);
        } catch (Exception) { feedback.Text = "未能读取 hooks.json，请确认解压了完整的插件目录。"; }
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
            if (copy) bar.Controls.Add(ActionButton("复制卸载命令", true, delegate { Copy(content,info); }));
            var close = ActionButton("关闭", false, delegate { window.Close(); });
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
            feedback.Text = "缺少插件文件，请解压完整桌景包。"; return;
        }
        string prompt = "将为当前用户注册本地插件源并安装 " + Plugin + "。\r\n\r\n插件目录\r\n" + root +
            "\r\n\r\n执行程序\r\n" + cli + "\r\n" + prefix + "\r\n\r\n不会自动信任钩子。确认安装吗？";
        if (MessageBox.Show(this,prompt,"安装 Codex 插件",MessageBoxButtons.YesNo,MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        install.Enabled = false;
        feedback.Text = "正在向 Codex 注册插件源…";
        try {
            bool added = await Task.Run(() => RunCli("marketplace add \"" + root + "\""));
            if (IsDisposed) return;
            if (!added) { feedback.Text = "未确认插件源注册成功，请在 PowerShell 检查命令输出。"; return; }
            feedback.Text = "已注册插件源，正在安装插件…";
            bool ok = await Task.Run(() => RunCli("add " + Plugin));
            if (!IsDisposed) feedback.Text = ok ? "已安装，请重启 Codex 后在 /hooks 审查命令。" :
                "已注册插件源，请在 PowerShell 中检查第二条命令。";
        } catch (Exception) {
            if (!IsDisposed) feedback.Text = "未能完成安装，请复制命令在 PowerShell 中检查。";
        } finally { if (!IsDisposed) install.Enabled = true; }
    }
    protected override void Dispose(bool disposing) {
        if (disposing) { timer.Dispose(); }
        base.Dispose(disposing);
        if (disposing) { normal.Dispose(); heading.Dispose(); code.Dispose(); }
    }
}
