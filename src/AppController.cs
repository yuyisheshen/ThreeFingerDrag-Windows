using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ThreeFingerDrag {
  sealed class AppController : ApplicationContext, IDisposable {
    readonly Logger logger;
    readonly DragController drag;
    readonly InputWindow input;
    readonly NotifyIcon tray;
    SettingsForm form;
    Rectangle lastBounds;
    bool hasBounds;
    bool exiting;
    bool enabled = true;
    bool diagnostic;
    int sensitivity = 100;
    string currentStatus = "Starting...";
    bool adminPromptOpen;
    DateTime lastAdminPrompt = DateTime.MinValue;

    public AppController() {
      logger = new Logger();
      drag = new DragController(logger, RequestAdminRestartPrompt);
      input = new InputWindow(logger, drag, OnCoreStatus);

      tray = new NotifyIcon();
      tray.Icon = LoadAppIcon();
      tray.Text = "ThreeFingerDrag";
      ContextMenuStrip menu = new ContextMenuStrip();
      menu.Items.Add("Show", null, delegate { ShowSettings(); });
      menu.Items.Add("Enable / Pause", null, delegate { SetEnabled(!enabled); });
      menu.Items.Add("Exit", null, delegate { ExitApplication(); });
      tray.ContextMenuStrip = menu;
      tray.DoubleClick += delegate { ShowSettings(); };
      tray.Visible = true;

      input.Register();
      logger.Info("ThreeFingerDrag optimized core started");
      Application.Idle += ShowOnFirstIdle;
    }

    public bool EnabledValue { get { return enabled; } }
    public bool DiagnosticValue { get { return diagnostic; } }
    public int SensitivityValue { get { return sensitivity; } }
    public string CurrentStatus { get { return currentStatus; } }

    void ShowOnFirstIdle(object sender, EventArgs e) {
      Application.Idle -= ShowOnFirstIdle;
      ShowSettings();
    }

    public void ShowSettings() {
      if (form == null || form.IsDisposed) {
        form = new SettingsForm(this, logger);
        form.FormClosed += delegate { form = null; };
        if (hasBounds && Screen.FromRectangle(lastBounds).WorkingArea.IntersectsWith(lastBounds)) {
          form.StartPosition = FormStartPosition.Manual;
          form.Bounds = lastBounds;
        }
      }
      form.Show();
      form.ShowInTaskbar = true;
      if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
      form.Activate();
      form.UpdateStatus(currentStatus);
    }

    public void HideSettings() {
      if (form == null || form.IsDisposed) return;
      if (form.WindowState == FormWindowState.Normal) {
        lastBounds = form.Bounds;
        hasBounds = true;
      }
      form.RequestDispose();
    }

    public void SetEnabled(bool value) {
      enabled = value;
      input.Enabled = value;
      if (!value) drag.ForceRelease("paused");
      string text = value
        ? "Three-finger drag is enabled."
        : "Paused. Windows native three-finger gestures are available.";
      OnCoreStatus(text);
      logger.Info(text);
      if (form != null && !form.IsDisposed) form.SyncEnabled(value);
    }

    public void SetSensitivity(int value) {
      sensitivity = Math.Max(30, Math.Min(200, value));
      drag.Scale = sensitivity / 100.0;
    }

    public void SetDiagnostic(bool value) {
      diagnostic = value;
      logger.Verbose = value;
      logger.Info(value ? "Diagnostic logging enabled" : "Diagnostic logging disabled");
    }

    public void OpenLogs() { logger.OpenDirectory(); }
    public string CopyableLog() { return logger.Snapshot(); }

    void OnCoreStatus(string text) {
      currentStatus = text;
      if (tray != null) tray.Text = text.Length > 60 ? text.Substring(0, 60) : text;
      if (form != null && !form.IsDisposed && form.Visible) form.UpdateStatus(text);
    }

    public void ExitApplication() {
      if (exiting) return;
      exiting = true;
      drag.ForceRelease("app closing");
      if (form != null && !form.IsDisposed) form.RequestDispose();
      tray.Visible = false;
      ExitThread();
    }

    bool RequestAdminRestartPrompt() {
      if (exiting || Native.IsCurrentProcessElevated()) return false;

      DateTime now = DateTime.UtcNow;
      if (adminPromptOpen || (now - lastAdminPrompt).TotalSeconds < 30) return true;

      adminPromptOpen = true;
      lastAdminPrompt = now;
      try {
        using (AdminPromptForm prompt = new AdminPromptForm()) {
          DialogResult result = form != null && !form.IsDisposed && form.Visible
            ? prompt.ShowDialog(form)
            : prompt.ShowDialog();
          if (result == DialogResult.OK) RestartAsAdministrator();
        }
      } finally {
        adminPromptOpen = false;
      }
      return true;
    }

    void RestartAsAdministrator() {
      try {
        drag.ForceRelease("restart as administrator");
        ProcessStartInfo start = new ProcessStartInfo(Application.ExecutablePath);
        start.UseShellExecute = true;
        start.Verb = "runas";
        start.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
        Process.Start(start);
        logger.Info("Restarting as administrator");
        ExitApplication();
      } catch (Exception exception) {
        logger.Error("Admin restart failed: " + exception.Message);
        MessageBox.Show(
          "\u65e0\u6cd5\u4ee5\u7ba1\u7406\u5458\u6743\u9650\u542f\u52a8\u3002\u8bf7\u53f3\u952e\u6258\u76d8\u56fe\u6807\u6216\u7a0b\u5e8f\u6587\u4ef6\uff0c\u9009\u62e9\u4ee5\u7ba1\u7406\u5458\u8eab\u4efd\u8fd0\u884c\u3002",
          "ThreeFingerDrag",
          MessageBoxButtons.OK,
          MessageBoxIcon.Warning);
      }
    }

    protected override void ExitThreadCore() {
      input.Dispose();
      tray.Dispose();
      logger.Dispose();
      base.ExitThreadCore();
    }

    static Icon LoadAppIcon() {
      try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
      catch { return (Icon)SystemIcons.Application.Clone(); }
    }

    public new void Dispose() {
      if (!exiting) ExitApplication();
      base.Dispose();
    }
  }
}
