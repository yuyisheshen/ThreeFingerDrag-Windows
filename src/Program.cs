using System;
using System.Threading;
using System.Windows.Forms;

namespace ThreeFingerDrag {
  static class Program {
    static Mutex mutex;

    [STAThread]
    static void Main() {
      bool created;
      mutex = new Mutex(true, "ThreeFingerDrag.SingleInstance.Final", out created);
      if (!created) {
        MessageBox.Show("ThreeFingerDrag is already running.", "ThreeFingerDrag");
        return;
      }

      // No app surface accepts text input. Disable IME before the first top-level
      // window is created so third-party input-method modules are not injected.
      Native.DisableImeForProcess();
      Application.EnableVisualStyles();
      Application.SetCompatibleTextRenderingDefault(false);
      Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) {
        MessageBox.Show(e.Exception.ToString(), "ThreeFingerDrag error");
      };
      AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) {
        MessageBox.Show(Convert.ToString(e.ExceptionObject), "ThreeFingerDrag crash");
      };

      using (AppController controller = new AppController()) {
        Application.Run(controller);
      }

      try { mutex.ReleaseMutex(); } catch { }
      mutex.Dispose();
    }
  }
}
