using System;
using System.Drawing;
using System.Windows.Forms;

namespace ThreeFingerDrag {
  sealed class SettingsForm : Form {
    readonly AppController controller;
    readonly Logger logger;
    readonly Label status = new Label();
    readonly TextBox logBox = new TextBox();
    readonly CheckBox enabledBox = new CheckBox();
    readonly CheckBox diagnosticBox = new CheckBox();
    readonly TrackBar speed = new TrackBar();
    readonly Label speedValue = new Label();
    bool allowDispose;
    bool syncing;

    public SettingsForm(AppController controller, Logger logger) {
      this.controller = controller;
      this.logger = logger;
      Text = "ThreeFingerDrag - Optimized";
      Width = 840;
      Height = 585;
      StartPosition = FormStartPosition.CenterScreen;
      MinimumSize = new Size(760, 480);
      try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

      status.Dock = DockStyle.Top;
      status.Height = 58;
      status.Padding = new Padding(12, 10, 12, 6);
      status.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
      status.Text = controller.CurrentStatus;
      Controls.Add(status);

      Panel tools = new Panel();
      tools.Dock = DockStyle.Top;
      tools.Height = 66;
      tools.Padding = new Padding(10);
      Controls.Add(tools);

      enabledBox.Text = "Enable three-finger drag";
      enabledBox.Checked = controller.EnabledValue;
      enabledBox.Left = 10; enabledBox.Top = 20; enabledBox.Width = 155;
      enabledBox.CheckedChanged += delegate {
        if (!syncing) controller.SetEnabled(enabledBox.Checked);
      };
      tools.Controls.Add(enabledBox);

      Label speedLabel = new Label();
      speedLabel.Text = "Sensitivity";
      speedLabel.Left = 170; speedLabel.Top = 24; speedLabel.Width = 65;
      tools.Controls.Add(speedLabel);

      speed.Left = 235; speed.Top = 12; speed.Width = 160;
      speed.Minimum = 30; speed.Maximum = 200;
      speed.Value = controller.SensitivityValue;
      speed.TickFrequency = 10;
      speed.ValueChanged += delegate {
        controller.SetSensitivity(speed.Value);
        speedValue.Text = speed.Value + "%";
      };
      tools.Controls.Add(speed);

      speedValue.Left = 400; speedValue.Top = 24; speedValue.Width = 55;
      speedValue.Text = speed.Value + "%";
      tools.Controls.Add(speedValue);

      diagnosticBox.Text = "Diagnostics";
      diagnosticBox.Left = 455; diagnosticBox.Top = 20; diagnosticBox.Width = 90;
      diagnosticBox.Checked = controller.DiagnosticValue;
      diagnosticBox.CheckedChanged += delegate {
        controller.SetDiagnostic(diagnosticBox.Checked);
      };
      tools.Controls.Add(diagnosticBox);

      Button openLogs = new Button();
      openLogs.Text = "Open logs";
      openLogs.Left = 550; openLogs.Top = 16; openLogs.Width = 80;
      openLogs.Click += delegate { controller.OpenLogs(); };
      tools.Controls.Add(openLogs);

      Button hide = new Button();
      hide.Text = "Hide to tray";
      hide.Left = 635; hide.Top = 16; hide.Width = 95;
      hide.Click += delegate { controller.HideSettings(); };
      tools.Controls.Add(hide);

      logBox.Dock = DockStyle.Fill;
      logBox.Multiline = true;
      logBox.ScrollBars = ScrollBars.Vertical;
      logBox.ReadOnly = true;
      logBox.Font = new Font("Consolas", 9f);
      logBox.Text = logger.Snapshot();
      Controls.Add(logBox);

      FlowLayoutPanel bottom = new FlowLayoutPanel();
      bottom.Dock = DockStyle.Bottom;
      bottom.Height = 48;
      bottom.Padding = new Padding(8);
      bottom.FlowDirection = FlowDirection.RightToLeft;
      Controls.Add(bottom);

      Button exit = new Button();
      exit.Text = "Exit";
      exit.Width = 88;
      exit.Click += delegate { controller.ExitApplication(); };
      bottom.Controls.Add(exit);

      Button copy = new Button();
      copy.Text = "Copy diagnostics";
      copy.Width = 120;
      copy.Click += delegate {
        Clipboard.SetText(controller.CopyableLog());
        MessageBox.Show("Diagnostic log copied.");
      };
      bottom.Controls.Add(copy);

      logger.LineAdded += AppendLog;
      FormClosing += OnFormClosing;
      FormClosed += delegate { logger.LineAdded -= AppendLog; };
    }

    public void SyncEnabled(bool value) {
      if (enabledBox.Checked == value) return;
      syncing = true;
      enabledBox.Checked = value;
      syncing = false;
    }

    public void UpdateStatus(string text) {
      if (IsDisposed) return;
      if (InvokeRequired) {
        BeginInvoke(new Action<string>(UpdateStatus), text);
        return;
      }
      status.Text = text;
    }

    void AppendLog(string line) {
      if (IsDisposed || !Visible) return;
      if (InvokeRequired) {
        BeginInvoke(new Action<string>(AppendLog), line);
        return;
      }
      logBox.AppendText(line + Environment.NewLine);
      if (logBox.TextLength > 65536) {
        int cut = logBox.TextLength - 49152;
        int nextLine = logBox.Text.IndexOf('\n', cut);
        logBox.Select(0, nextLine >= 0 ? nextLine + 1 : cut);
        logBox.SelectedText = string.Empty;
      }
    }

    void OnFormClosing(object sender, FormClosingEventArgs e) {
      if (!allowDispose && e.CloseReason == CloseReason.UserClosing) {
        e.Cancel = true;
        BeginInvoke(new Action(controller.HideSettings));
      }
    }

    public void RequestDispose() {
      if (IsDisposed) return;
      allowDispose = true;
      Close();
    }
  }
}
