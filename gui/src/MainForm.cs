using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace M4SConverter
{
    internal sealed class MainForm : Form
    {
        private readonly TextBox _pathBox;
        private readonly GhostButton _chooseButton;
        private readonly AccentButton _startButton;
        private readonly RichTextBox _logBox;
        private readonly ProgressStrip _progress;
        private readonly Label _statusLabel;
        private readonly Label _percentLabel;
        private readonly ToolTip _toolTip;

        private volatile bool _running;
        private volatile bool _closing;
        private string _lastOutputDir;

        public MainForm()
        {
            Text = "M4S 视频转换器";
            ClientSize = new Size(900, 690);
            MinimumSize = new Size(760, 590);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            Font = new Font("Microsoft YaHei UI", 9F);
            AutoScaleMode = AutoScaleMode.Dpi;
            AllowDrop = true;
            DoubleBuffered = true;
            _toolTip = new ToolTip
            {
                AutoPopDelay = 15000,
                InitialDelay = 400,
                ReshowDelay = 100,
                ShowAlways = true
            };

            TableLayoutPanel rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Theme.Background
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(rootLayout);

            HeaderPanel header = new HeaderPanel
            {
                Dock = DockStyle.Fill,
                VersionText = "GUI v1.0.2"
            };
            rootLayout.Controls.Add(header, 0, 0);

            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                Padding = new Padding(28, 24, 28, 24),
                ColumnCount = 1,
                RowCount = 10
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 14F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 6F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 6F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.Controls.Add(content, 0, 1);

            CardPanel pathCard = new CardPanel { Dock = DockStyle.Fill, Radius = 14 };
            content.Controls.Add(pathCard, 0, 0);

            Label pathLabel = new Label
            {
                Text = "Bilibili 缓存目录",
                AutoSize = true,
                Location = new Point(18, 15),
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
                ForeColor = Theme.Text,
                BackColor = Theme.Card
            };
            pathCard.Controls.Add(pathLabel);

            Label pathHint = new Label
            {
                Text = "选择一次后会记住路径",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(220, 20),
                Location = new Point(pathCard.Width - 238, 15),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Microsoft YaHei UI", 8.25F),
                ForeColor = Theme.Faint,
                BackColor = Theme.Card
            };
            pathCard.Controls.Add(pathHint);

            CardPanel pathField = new CardPanel
            {
                Radius = 9,
                FillColor = Theme.Field,
                DrawBorder = false,
                BackColor = Theme.Card,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            _pathBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                BackColor = Theme.Field,
                ForeColor = Theme.Text,
                Font = new Font("Microsoft YaHei UI", 9.25F),
                Location = new Point(13, 10),
                Width = 300,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pathField.Controls.Add(_pathBox);
            pathField.Resize += delegate
            {
                _pathBox.Width = Math.Max(80, pathField.Width - 26);
            };

            _chooseButton = new GhostButton
            {
                Text = "选择文件夹",
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            _chooseButton.Click += delegate { ChooseFolder(); };
            _toolTip.SetToolTip(_chooseButton, "选择 Bilibili 缓存目录");

            TableLayoutPanel pathRow = new TableLayoutPanel
            {
                Location = new Point(18, 42),
                Size = new Size(Math.Max(100, pathCard.Width - 36), 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Theme.Card,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 12F));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116F));
            pathRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            pathRow.Controls.Add(pathField, 0, 0);
            pathRow.Controls.Add(_chooseButton, 2, 0);
            pathCard.Controls.Add(pathRow);

            pathCard.Resize += delegate
            {
                pathHint.Left = pathCard.Width - pathHint.Width - 18;
            };

            _startButton = new AccentButton
            {
                Dock = DockStyle.Fill,
                Text = "开始转换"
            };
            _startButton.Click += delegate { StartConversion(); };
            content.Controls.Add(_startButton, 0, 2);

            Panel statusRow = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
            _statusLabel = new Label
            {
                Text = "●  就绪",
                AutoSize = true,
                Location = new Point(0, 0),
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Theme.Muted,
                BackColor = Theme.Background
            };
            _percentLabel = new Label
            {
                Text = "0%",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(60, 20),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Theme.Faint,
                BackColor = Theme.Background,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            statusRow.Controls.Add(_statusLabel);
            statusRow.Controls.Add(_percentLabel);
            statusRow.Resize += delegate
            {
                _percentLabel.Left = statusRow.Width - _percentLabel.Width;
            };
            content.Controls.Add(statusRow, 0, 4);

            _progress = new ProgressStrip { Dock = DockStyle.Fill };
            content.Controls.Add(_progress, 0, 6);

            Panel logHeader = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
            Label logTitle = new Label
            {
                Text = "运行日志",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
                ForeColor = Theme.Text,
                BackColor = Theme.Background
            };
            Label logHint = new Label
            {
                Text = "转换进度与结果会显示在这里",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(260, 20),
                Location = new Point(logHeader.Width - 260, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Microsoft YaHei UI", 8.25F),
                ForeColor = Theme.Faint,
                BackColor = Theme.Background
            };
            logHeader.Controls.Add(logTitle);
            logHeader.Controls.Add(logHint);
            logHeader.Resize += delegate { logHint.Left = logHeader.Width - logHint.Width; };
            content.Controls.Add(logHeader, 0, 8);

            CardPanel logCard = new CardPanel
            {
                Dock = DockStyle.Fill,
                Radius = 12,
                FillColor = Theme.LogBackground,
                BorderColor = Theme.LogBorder,
                BackColor = Theme.Background,
                Padding = new Padding(16, 14, 10, 12)
            };
            content.Controls.Add(logCard, 0, 9);

            _logBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                BackColor = Theme.LogBackground,
                ForeColor = Theme.LogText,
                Font = new Font("Consolas", 9.5F),
                ScrollBars = RichTextBoxScrollBars.Vertical,
                WordWrap = true,
                DetectUrls = true,
                ShortcutsEnabled = true
            };
            logCard.Controls.Add(_logBox);

            AcceptButton = _startButton;
            Shown += delegate { LoadInitialPath(); };
            FormClosing += OnFormClosing;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;

            AppendLog(LogLevel.Detail, "M4S 视频转换器已就绪。");
            AppendLog(LogLevel.Detail, "选择 Bilibili 缓存目录，然后点击“开始转换”。");
        }

        private void LoadInitialPath()
        {
            string saved = AppSettings.LoadCachePath();
            if (!string.IsNullOrEmpty(saved))
            {
                if (Directory.Exists(saved))
                {
                    SetPath(saved);
                    AppendLog(LogLevel.Detail, "已载入上次选择的缓存目录。");
                    return;
                }
                AppendLog(LogLevel.Warn, "上次选择的目录已不存在，请重新选择：" + saved);
            }

            string defaultPath = AppSettings.DefaultCachePath();
            if (Directory.Exists(defaultPath))
            {
                SetPath(defaultPath);
                AppendLog(LogLevel.Detail, "已填入 Bilibili 默认缓存目录，可直接开始。");
            }

            if (MuxerLocator.Resolve() == null)
            {
                AppendLog(LogLevel.Detail,
                    "合并工具 MP4Box 已内置于程序中，首次转换时自动释放，无需联网。");
            }
        }

        private void ChooseFolder()
        {
            if (_running)
            {
                return;
            }
            string initial = Directory.Exists(_pathBox.Text) ? _pathBox.Text : null;
            string picked = FolderPicker.Pick(this, "选择 Bilibili 缓存目录", initial);
            if (string.IsNullOrEmpty(picked))
            {
                return;
            }
            if (!Directory.Exists(picked))
            {
                AppendLog(LogLevel.Warn, "选择的文件夹不存在，请重新选择：" + picked);
                return;
            }

            SetPath(picked);
            bool saved = AppSettings.SaveCachePath(picked);
            AppendLog(LogLevel.Success, "已选择缓存目录：" + picked);
            if (!ContainsM4s(picked))
            {
                AppendLog(LogLevel.Warn,
                    "该目录（含子目录）中没有找到 .m4s 文件，请确认选择的是 Bilibili 缓存目录；" +
                    "路径已记住，可随时更换。");
                SetStatus("目录中未找到 m4s 缓存", Theme.LogWarn);
            }
            else
            {
                SetStatus("就绪", Theme.Muted);
            }
            if (!saved)
            {
                AppendLog(LogLevel.Warn, "路径已生效，但写入配置文件失败，下次启动可能不会自动记住。");
            }
        }

        private static bool ContainsM4s(string directory)
        {
            try
            {
                foreach (string unused in Directory.EnumerateFiles(directory, "*.m4s",
                             SearchOption.AllDirectories))
                {
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private void SetPath(string path)
        {
            _pathBox.Text = path ?? "";
            _pathBox.SelectionStart = 0;
            _pathBox.SelectionLength = 0;
            _toolTip.SetToolTip(_pathBox, _pathBox.Text);
        }

        private void StartConversion()
        {
            if (_running)
            {
                return;
            }

            string path = (_pathBox.Text ?? "").Trim();
            if (path.Length == 0)
            {
                AppendLog(LogLevel.Warn, "尚未选择缓存目录。");
                SetStatus("请先选择缓存目录", Theme.LogWarn);
                return;
            }
            if (!Directory.Exists(path))
            {
                AppendLog(LogLevel.Error, "缓存目录不存在：" + path);
                SetStatus("缓存目录不存在", Theme.LogError);
                return;
            }
            _running = true;
            _startButton.Enabled = false;
            _startButton.Text = "正在转换…";
            _chooseButton.Enabled = false;
            _progress.Value = 0;
            _percentLabel.Text = "0%";
            SetStatus("准备中…", Theme.Muted);
            AppendLog(LogLevel.Detail, "────────────────────────────────────────");
            AppendLog(LogLevel.Info, "开始新的转换任务。");

            ConversionOptions options = new ConversionOptions
            {
                CachePath = path,
                TimeoutSeconds = 1800
            };

            Thread worker = new Thread(delegate()
            {
                ConversionSummary summary = null;
                Exception failure = null;
                try
                {
                    summary = Converter.Run(options,
                        delegate(LogLevel level, string message)
                        {
                            RunOnUi(delegate { AppendLog(level, message); });
                        },
                        delegate(int current, int total, string stage)
                        {
                            RunOnUi(delegate { UpdateProgress(current, total, stage); });
                        });
                }
                catch (Exception ex)
                {
                    failure = ex;
                }

                RunOnUi(delegate
                {
                    if (failure != null)
                    {
                        AppendLog(LogLevel.Error, "转换任务异常结束：" + failure.Message);
                    }
                    FinishConversion(summary);
                });
            });
            worker.IsBackground = true;
            worker.Name = "M4SConverterWorker";
            worker.Start();
        }

        private void UpdateProgress(int current, int total, string stage)
        {
            int percent = total <= 0 ? 0 : (int)Math.Round(current * 100.0 / total);
            _progress.Value = percent;
            _percentLabel.Text = percent + "%";
            SetStatus(stage + "  " + current + "/" + total, Theme.Muted);
        }

        private void SetStatus(string text, Color color)
        {
            _statusLabel.Text = "●  " + text;
            _statusLabel.ForeColor = color;
        }

        private void FinishConversion(ConversionSummary summary)
        {
            _running = false;
            _startButton.Enabled = true;
            _startButton.Text = "开始转换";
            _chooseButton.Enabled = true;

            if (summary == null)
            {
                _progress.Value = 0;
                _percentLabel.Text = "0%";
                SetStatus("任务异常结束", Theme.LogError);
                MessageBox.Show(this, "转换任务异常结束，请查看日志。", "出错了",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (summary.Cancelled)
            {
                SetStatus("已取消", Theme.LogWarn);
                AppendLog(LogLevel.Warn, "任务已取消。");
                return;
            }

            if (!string.IsNullOrEmpty(summary.Error))
            {
                SetStatus("无法开始转换", summary.MissingMuxer ? Theme.LogError : Theme.LogWarn);
                AppendLog(LogLevel.Error, summary.Error);
                if (summary.MissingMuxer)
                {
                    MessageBox.Show(this,
                        summary.Error + "\n\n请检查网络后重试，或将 MP4Box.exe 放到程序同目录。",
                        "缺少合并工具", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            _progress.Value = 100;
            _percentLabel.Text = "100%";

            string elapsed = FormatElapsed(summary.Elapsed);
            AppendLog(LogLevel.Info, "────────────────────────────────────────");
            if (summary.Merged > 0)
            {
                AppendLog(LogLevel.Success, string.Format(
                    "本次完成：成功合并 {0} 个视频，跳过 {1} 个，失败 {2} 个，未完成 {3} 个，耗时 {4}。",
                    summary.Merged, summary.Skipped, summary.Failed, summary.Incomplete, elapsed));
                AppendLog(LogLevel.Info, "输出目录：" + summary.OutputDir);
                int shown = Math.Min(summary.Outputs.Count, 12);
                for (int i = 0; i < shown; i++)
                {
                    AppendLog(LogLevel.Detail, "  · " + summary.Outputs[i]);
                }
                if (summary.Outputs.Count > shown)
                {
                    AppendLog(LogLevel.Detail,
                        "  … 另有 " + (summary.Outputs.Count - shown) + " 个文件，请在输出目录查看。");
                }
                SetStatus("转换完成", Theme.LogSuccess);
                _lastOutputDir = summary.OutputDir;

                MessageBox.Show(this,
                    "转换完成。\n\n成功合并：" + summary.Merged + " 个\n" +
                    "跳过：" + summary.Skipped + " 个\n" +
                    "失败：" + summary.Failed + " 个\n\n" +
                    "输出目录：\n" + summary.OutputDir,
                    "转换完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenFolder(summary.OutputDir);
                return;
            }

            if (summary.Failed > 0)
            {
                SetStatus("转换失败", Theme.LogError);
                AppendLog(LogLevel.Error, string.Format(
                    "没有生成新的视频，失败 {0} 个。请查看日志了解原因。", summary.Failed));
                MessageBox.Show(this,
                    "没有生成新的视频，失败 " + summary.Failed + " 个。\n请查看日志了解原因。",
                    "转换失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            SetStatus("没有新的视频", Theme.Muted);
            AppendLog(LogLevel.Warn, string.Format(
                "没有生成新的视频（跳过 {0} 个）。可能已全部合并过，或缓存尚未下载完成。",
                summary.Skipped));
            MessageBox.Show(this,
                "没有生成新的视频。\n\n可能是输出目录中已存在同名视频，" +
                "或缓存尚未下载完成。\n详细情况请查看日志。",
                "没有新的视频", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string FormatElapsed(TimeSpan elapsed)
        {
            if (elapsed.TotalMinutes >= 1)
            {
                return string.Format("{0} 分 {1} 秒",
                    (int)elapsed.TotalMinutes, elapsed.Seconds);
            }
            return Math.Max(1, (int)Math.Round(elapsed.TotalSeconds)) + " 秒";
        }

        private void OpenFolder(string directory)
        {
            try
            {
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = "\"" + directory + "\"",
                        UseShellExecute = true
                    });
                }
            }
            catch
            {
            }
        }

        private void AppendLog(LogLevel level, string message)
        {
            if (_closing || _logBox.IsDisposed)
            {
                return;
            }
            Color color;
            switch (level)
            {
                case LogLevel.Success:
                    color = Theme.LogSuccess;
                    break;
                case LogLevel.Warn:
                    color = Theme.LogWarn;
                    break;
                case LogLevel.Error:
                    color = Theme.LogError;
                    break;
                case LogLevel.Detail:
                    color = Theme.LogDim;
                    break;
                default:
                    color = Theme.LogText;
                    break;
            }

            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.SelectionLength = 0;
            _logBox.SelectionColor = Theme.LogTime;
            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] ");
            _logBox.SelectionColor = color;
            _logBox.AppendText(message + Environment.NewLine);
            if (_logBox.TextLength > 300000)
            {
                _logBox.Select(0, 100000);
                _logBox.SelectedText = "";
            }
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        private void RunOnUi(Action action)
        {
            if (_closing || IsDisposed || !IsHandleCreated)
            {
                return;
            }
            try
            {
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (_running || !e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            e.Effect = paths != null && paths.Length > 0 && Directory.Exists(paths[0])
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (_running)
            {
                return;
            }
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths == null || paths.Length == 0 || !Directory.Exists(paths[0]))
            {
                return;
            }
            if (!ContainsM4s(paths[0]))
            {
                AppendLog(LogLevel.Warn,
                    "拖入的目录中没有 .m4s 文件，路径已记住：" + paths[0]);
            }
            SetPath(paths[0]);
            AppSettings.SaveCachePath(paths[0]);
            AppendLog(LogLevel.Success, "已选择缓存目录：" + paths[0]);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_running)
            {
                _closing = true;
                return;
            }
            DialogResult result = MessageBox.Show(this,
                "正在转换视频，退出会中断当前任务。\n\n确定要退出吗？",
                "确认退出", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            _closing = true;
            Converter.Cancel();
        }
    }
}
