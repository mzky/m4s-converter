using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("M4S 视频转换器")]
[assembly: AssemblyDescription("Bilibili 缓存 m4s 音视频合并图形界面")]
[assembly: AssemblyProduct("M4S Converter GUI")]
[assembly: AssemblyCopyright("GUI wrapper of mzky/m4s-converter")]
[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]

namespace M4SConverter
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length > 0 && args[0] == "--smoke-test")
            {
                RunSmokeTest(args.Length > 1 ? args[1] : "smoke-test.png");
                return;
            }
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("程序启动失败：" + ex.Message, "M4S 视频转换器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void RunSmokeTest(string outputPath)
        {
            MainForm form = new MainForm();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.ShowInTaskbar = false;
            form.Show();
            Application.DoEvents();
            form.PerformLayout();
            Application.DoEvents();
            try
            {
                FieldInfo pathField = typeof(MainForm).GetField("_pathBox",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo logField = typeof(MainForm).GetField("_logBox",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                string pathText = ((TextBox)pathField.GetValue(form)).Text;
                string logText = ((RichTextBox)logField.GetValue(form)).Text;
                File.WriteAllText(outputPath + ".txt",
                    "path=" + pathText + Environment.NewLine +
                    "logLength=" + logText.Length + Environment.NewLine +
                    logText);
            }
            catch
            {
            }
            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                bitmap.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
            }
            form.Close();
        }
    }
}
