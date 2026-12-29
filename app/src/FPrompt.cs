using System.Drawing;
using System.Windows.Forms;

namespace PSTools
{
    class FPrompt : Form
    {
        readonly TextBox input;

        FPrompt(string prompt, string title, string start)
        {
            Text = title; Font = UI.Font; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            const int width = 432;
            int h = UI.MeasureHeight(prompt, UI.Font, width) + 6;
            var label = new Label { Text = prompt, Location = new Point(24, 22), Size = new Size(width, h), ForeColor = UI.Text };
            Controls.Add(label);
            input = new TextBox { Text = start ?? "", Location = new Point(24, 22 + h + 8), Width = width, AccessibleName = prompt };
            Controls.Add(input);
            int y = input.Top + input.PreferredHeight + 22;
            var ok = new FButton { Text = "OK", Width = 112, Height = 34, DialogResult = DialogResult.OK, Location = new Point(480 - 24 - 112, y) };
            UI.Primary(ok);
            var no = new FButton { Text = "Cancel", Width = 112, Height = 34, DialogResult = DialogResult.Cancel, Location = new Point(480 - 24 - 112 - 10 - 112, y) };
            Controls.Add(ok);
            Controls.Add(no);
            AcceptButton = ok;
            CancelButton = no;
            ClientSize = new Size(480, y + 34 + 22);
            UI.Apply(this);
            label.ForeColor = UI.Text;
            ActiveControl = input;
            input.SelectAll();
        }

        public static string Show(string prompt, string title, string start)
        {
            IWin32Window owner = null;
            try
            {
                Form f = Form.ActiveForm;
                if (f != null && f.Visible && !f.InvokeRequired) owner = f;
            }
            catch { }
            using (var d = new FPrompt(prompt, title, start))
            {
                d.StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
                if (owner == null) d.Shown += (s, e) => d.Activate();
                return d.ShowDialog(owner) == DialogResult.OK ? d.input.Text : "";
            }
        }
    }
}
