using System.Drawing;
using System.Windows.Forms;

namespace ThreeFingerDrag {
  sealed class AdminPromptForm : Form {
    public AdminPromptForm() {
      Text = "ThreeFingerDrag";
      FormBorderStyle = FormBorderStyle.FixedDialog;
      StartPosition = FormStartPosition.CenterScreen;
      MaximizeBox = false;
      MinimizeBox = false;
      ShowInTaskbar = true;
      ClientSize = new Size(430, 170);

      Label message = new Label();
      message.Left = 18;
      message.Top = 18;
      message.Width = 394;
      message.Height = 78;
      message.Text = "\u5f53\u524d\u7a97\u53e3\u9700\u8981\u7ba1\u7406\u5458\u6743\u9650\u3002\r\n\r\n" +
        "\u8981\u5728\u8fd9\u4e2a\u7a97\u53e3\u4e0a\u4f7f\u7528\u4e09\u6307\u62d6\u79fb\uff0c\u9700\u8981\u5c06 ThreeFingerDrag \u4ee5\u7ba1\u7406\u5458\u6743\u9650\u91cd\u542f\u3002";
      Controls.Add(message);

      Button restart = new Button();
      restart.Left = 178;
      restart.Top = 118;
      restart.Width = 150;
      restart.Height = 32;
      restart.Text = "\u4ee5\u7ba1\u7406\u5458\u6743\u9650\u91cd\u542f";
      restart.DialogResult = DialogResult.OK;
      Controls.Add(restart);

      Button later = new Button();
      later.Left = 338;
      later.Top = 118;
      later.Width = 74;
      later.Height = 32;
      later.Text = "\u7a0d\u540e";
      later.DialogResult = DialogResult.Cancel;
      Controls.Add(later);

      AcceptButton = restart;
      CancelButton = later;
    }
  }
}
