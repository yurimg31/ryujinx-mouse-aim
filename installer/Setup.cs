using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MouseAim
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try {
                if (args.Length == 1 && args[0] == "--play") {
                    string directory = AppDomain.CurrentDomain.BaseDirectory;
                    var proc = new ProcessStartInfo(Path.Combine(directory, Install.Game)) { WorkingDirectory = directory, UseShellExecute = false };
                    proc.EnvironmentVariables["RYUJINX_MOUSE_GYRO"] = "1";
                    Process.Start(proc); return 0;
                }
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                bool first;
                using (var mutex = new Mutex(true, @"Local\NextendoMouseAimInstaller", out first)) {
                    if (!first) { MessageBox.Show("O instalador já está aberto."); return 1; }
                    Application.Run(new SetupWindow());
                }
                return 0;
            } catch (Exception ex) { MessageBox.Show(ex.Message, "Mira com Mouse"); return 1; }
        }
    }

    internal sealed class SetupWindow : Form
    {
        readonly RadioButton fresh = new RadioButton { Text = "Baixar Nextendo e instalar a mira", AutoSize = true };
        readonly RadioButton existing = new RadioButton { Text = "Usar um Nextendo que já está instalado", AutoSize = true };
        readonly TextBox path = new TextBox { Dock = DockStyle.Fill };
        readonly Button browse = new Button { Text = "Procurar...", AutoSize = true };
        readonly Button install = new Button { Text = "Instalar", AutoSize = true, Padding = new Padding(12, 3, 12, 3) };
        readonly Label status = new Label { Text = "O atalho será criado na área de trabalho.", AutoSize = true, MaximumSize = new Size(485, 0) };
        bool busy, finished;
        internal SetupWindow() {
            Text = "Mira com Mouse para Nextendo"; Font = new Font("Segoe UI", 10);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(18), Dock = DockStyle.Fill };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 395)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Controls.Add(layout);
            Action<Control,int> row = (control,i) => { layout.Controls.Add(control,0,i); layout.SetColumnSpan(control,2); };
            row(new Label { Text = "Instalar o Nextendo com mira por mouse", AutoSize = true, Font = new Font(Font,FontStyle.Bold), Margin = new Padding(3,2,3,12) },0);
            row(fresh,1); row(existing,2);
            layout.Controls.Add(path,0,3); layout.Controls.Add(browse,1,3);
            row(status,4); row(install,5);
            status.Margin = new Padding(3,12,3,12);
            string detected = Install.Detect();
            path.Text = detected ?? ""; existing.Checked = detected != null; fresh.Checked = !existing.Checked;
            Action enable = () => { path.Enabled = browse.Enabled = existing.Checked && !busy && !finished; };
            existing.CheckedChanged += (s,e) => enable(); enable();
            browse.Click += (s,e) => {
                using (var dialog = new FolderBrowserDialog { Description = "Selecione a pasta que contém Ryujinx.exe ou a pasta acima de publish." }) {
                    if (dialog.ShowDialog(this) == DialogResult.OK) path.Text = dialog.SelectedPath;
                }
            };
            install.Click += async (s,e) => {
                if (finished) { Close(); return; }
                string directory = existing.Checked ? Install.FindBase(path.Text.Trim()) : null;
                if (existing.Checked && directory == null) { status.Text = "Ryujinx.exe não foi encontrado. Escolha a pasta ou selecione a instalação automática."; return; }
                busy = true; fresh.Enabled = existing.Enabled = install.Enabled = false; enable();
                Log("Procurando a versão mais recente da mira...");
                try {
                    string result = await Task.Run(() => RunInstall(directory));
                    finished = true; install.Text = "Concluir";
                    Log("Instalado em " + result + ". Abra “Nextendo com Mira” na área de trabalho.");
                } catch (OperationCanceledException) { Log("Instalação cancelada."); }
                catch (Exception ex) { Log("Falha na instalação: " + ex.Message); }
                finally { busy = false; fresh.Enabled = existing.Enabled = !finished; install.Enabled = true; enable(); }
            };
            FormClosing += (s,e) => { if (busy) e.Cancel = true; };
        }
        void Log(string message) {
            if (InvokeRequired) { Invoke(new Action<string>(Log), message); return; }
            status.Text = message;
        }
        bool Confirm(string message) {
            return (bool)Invoke(new Func<bool>(() => MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes));
        }
        string RunInstall(string directory) {
            string parent = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
            string stage = Path.Combine(parent, ".stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try {
                string patch = Install.GetFix(stage, Log);
                Fix fix = Install.ReadFix(patch);
                if (directory == null) directory = Install.Auto(patch, fix, stage, Install.Home, Log, Confirm);
                else { Log("Verificando o emulador e aplicando a mira " + fix.version + "..."); Install.Apply(patch, fix, directory); }
                Finish(directory, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Install.Home, Assembly.GetExecutingAssembly().Location);
                return directory;
            } finally { Install.RemoveStage(parent, stage); }
        }
        internal static void Finish(string directory, string desktop, string home, string setup) {
            string starter = Path.Combine(directory, Install.Starter);
            if (!File.Exists(starter) || !Install.Match(Install.Hash(starter), Install.Hash(setup))) {
                string temp = starter + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try { File.Copy(setup,temp); Install.Replace(temp,starter); } finally { File.Delete(temp); }
            }
            Directory.CreateDirectory(desktop);
            string shortcut = Path.Combine(desktop, "Nextendo com Mira.lnk");
            string stagedLink = Path.Combine(desktop, ".mouse-" + Guid.NewGuid().ToString("N") + ".lnk");
            try {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic link = shell.CreateShortcut(stagedLink);
                link.TargetPath = starter; link.Arguments = "--play"; link.WorkingDirectory = directory;
                link.IconLocation = Path.Combine(directory, "Ryujinx.exe") + ",0"; link.Save();
                Install.Replace(stagedLink, shortcut);
            } finally { File.Delete(stagedLink); }
            Directory.CreateDirectory(home);
            string record = Path.Combine(home,"last-install.txt"), tempRecord = record + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { File.WriteAllText(tempRecord,directory); Install.Replace(tempRecord, record); } finally { File.Delete(tempRecord); }
        }
    }
}
