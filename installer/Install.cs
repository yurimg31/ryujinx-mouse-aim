using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace MouseAim
{
    public class Block { public int offset { get; set; } public int size { get; set; } }
    public class Fix {
        public int format { get; set; } public string version { get; set; }
        public string upstream { get; set; } public string asset { get; set; }
        public string archiveHash { get; set; } public string baseHash { get; set; }
        public string resultHash { get; set; } public int resultSize { get; set; }
        public Block[] blocks { get; set; }
    }
    public class Asset { public string name { get; set; } public string browser_download_url { get; set; } public string digest { get; set; } }
    public class Release { public string tag_name { get; set; } public Asset[] assets { get; set; } }

    internal sealed class Http : WebClient {
        internal Http() {
            Headers["User-Agent"] = "Ryujinx-Mouse-Aim-Installer";
            Uri proxy;
            if (Uri.TryCreate(Environment.GetEnvironmentVariable("HTTPS_PROXY"), UriKind.Absolute, out proxy) &&
                proxy.Scheme == Uri.UriSchemeHttp && String.IsNullOrEmpty(proxy.UserInfo))
                Proxy = new WebProxy(proxy);
        }
        protected override WebRequest GetWebRequest(Uri uri) {
            var request = base.GetWebRequest(uri); request.Timeout = 30000;
            var http = request as HttpWebRequest;
            if (http != null) http.ReadWriteTimeout = 90000;
            return request;
        }
    }

    internal static class Install
    {
        internal const string Repo = "yurimg31/ryujinx-mouse-aim";
        internal const string Upstream = "https://git.nextendo.network";
        internal const string Project = "/NextendoNetwork/Ryujinx-Nextendo";
        internal const string Game = "Ryujinx.MouseAim.exe", Starter = "MouseAim.Start.exe";
        internal static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NextendoMouseAim");
        internal static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        internal static string Hash(string path) {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }
        internal static bool Match(string a, string b) { return String.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static void Require(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }
        internal static string FileIn(string folder, string name) { return Path.Combine(folder, name); }
        internal static void Replace(string temp, string target) {
            if (File.Exists(target)) File.Replace(temp, target, null);
            else File.Move(temp, target);
        }
        internal static string FindBase(string path) {
            if (String.IsNullOrWhiteSpace(path)) return null;
            foreach (string folder in new[] { path, FileIn(path, "publish") })
                if (File.Exists(FileIn(folder, "Ryujinx.exe"))) return Path.GetFullPath(folder);
            return null;
        }
        internal static string Detect() {
            var choices = new List<string>();
            string record = FileIn(Home, "last-install.txt");
            if (File.Exists(record)) choices.Add(File.ReadAllText(record).Trim());
            choices.Add(AppDomain.CurrentDomain.BaseDirectory);
            choices.Add(FileIn(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ryujinx"));
            foreach (var process in System.Diagnostics.Process.GetProcessesByName("Ryujinx")) {
                using (process) { try { choices.Add(Path.GetDirectoryName(process.MainModule.FileName)); } catch (Exception) { } }
            }
            string downloads = FileIn(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            var roots = new List<string> { downloads };
            roots.AddRange(DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed).Select(d => FileIn(d.Name, "Games")));
            foreach (string root in roots) {
                try {
                    if (Directory.Exists(root)) choices.AddRange(Directory.GetDirectories(root, "*Nextendo*"));
                } catch (UnauthorizedAccessException) { } catch (IOException) { }
            }
            return choices.Select(FindBase).FirstOrDefault(x => x != null);
        }
        internal static string GetFix(string temp, Action<string> log) {
            string path = FileIn(temp, "MouseAimFix.zip");
            Release release;
            try {
                using (var client = new Http()) release = Json.Deserialize<Release>(client.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest"));
            } catch (WebException) {
                log("O GitHub está indisponível. Usando a mira incluída no instalador.");
                using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("MouseAimFix.zip"))
                using (var output = File.Create(path)) input.CopyTo(output);
                return path;
            }
            Asset fix = release.assets.FirstOrDefault(a => a.name == "MouseAimFix.zip");
            Require(fix != null, "A última release da mira não contém MouseAimFix.zip.");
            Require(fix.browser_download_url.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.OrdinalIgnoreCase), "Origem inesperada para a mira.");
            log("Baixando a mira " + release.tag_name + "...");
            using (var client = new Http()) client.DownloadFile(fix.browser_download_url, path);
            Require(Match(fix.digest, "sha256:" + Hash(path)), "A assinatura de integridade do download da mira não confere.");
            return path;
        }
        internal static Fix ReadFix(string patch) {
            using (var zip = ZipFile.OpenRead(patch))
            using (var reader = new StreamReader(zip.GetEntry("manifest.json").Open())) {
                var fix = Json.Deserialize<Fix>(reader.ReadToEnd());
                Require(fix.format == 1 && Regex.IsMatch(fix.upstream, @"^v[0-9]+(\.[0-9]+){2,3}$") &&
                    fix.asset == "Nextendo-" + fix.upstream.Substring(1) + "-win-x64.zip" &&
                    fix.resultSize > 0 && fix.blocks != null, "Pacote de mira incompatível com este instalador.");
                return fix;
            }
        }
        internal static void Apply(string patch, Fix fix, string folder) {
            string original = FileIn(folder, "Ryujinx.exe"), target = FileIn(folder, Game);
            Require(Match(Hash(original), fix.baseHash), "Esta instalação não corresponde ao Nextendo " + fix.upstream + " (Windows x64). Escolha a instalação automática para obter a versão compatível.");
            if (File.Exists(target) && Match(Hash(target), fix.resultHash)) return;
            string staged = FileIn(folder, ".mouse-" + Guid.NewGuid().ToString("N") + ".tmp");
            try {
                File.Copy(original, staged);
                using (var output = File.OpenWrite(staged))
                using (var zip = ZipFile.OpenRead(patch))
                using (var changes = zip.GetEntry("changes.bin").Open()) {
                    int end = 0;
                    var buffer = new byte[65536];
                    foreach (var block in fix.blocks) {
                        Require(block.offset >= end && block.size > 0 && (long)block.offset + block.size <= fix.resultSize, "Bloco inválido no pacote da mira.");
                        output.Position = block.offset;
                        for (int rest = block.size; rest > 0;) {
                            int count = changes.Read(buffer, 0, Math.Min(rest, buffer.Length));
                            if (count == 0) throw new EndOfStreamException();
                            output.Write(buffer, 0, count); rest -= count;
                        }
                        end = block.offset + block.size;
                    }
                    Require(changes.ReadByte() == -1, "O pacote contém dados inesperados.");
                    output.SetLength(fix.resultSize);
                }
                Require(Match(Hash(staged), fix.resultHash), "Falhou a verificação final da mira. Tente baixar o instalador novamente.");
                Replace(staged, target);
            } finally { File.Delete(staged); }
        }
        internal static string Auto(string patch, Fix fix, string temp, string home, Action<string> log, Func<string,bool> confirm) {
            string versions = FileIn(home, "versions"), final = FileIn(versions, fix.upstream);
            string latestUrl = Upstream + "/api/v1/repos" + Project + "/releases/latest";
            string compatibleUrl = Upstream + Project + "/releases/download/" + fix.upstream + "/" + fix.asset;
            try {
                Release latest;
                using (var client = new Http()) latest = Json.Deserialize<Release>(client.DownloadString(latestUrl));
                if (latest.tag_name != fix.upstream) {
                    if (!confirm("O Nextendo mais recente é " + latest.tag_name + ". Esta mira foi validada para " + fix.upstream + ". Instalar a versão compatível em uma pasta separada?")) throw new OperationCanceledException();
                } else {
                    var asset = latest.assets.FirstOrDefault(a => a.name == fix.asset);
                    Require(asset != null && asset.browser_download_url == compatibleUrl, "O arquivo oficial esperado não está nesta release.");
                }
            } catch (WebException) { log("Não foi possível consultar a última versão. Usando a versão oficial validada " + fix.upstream + "."); }
            if (Directory.Exists(final)) { Apply(patch, fix, final); return final; }
            string archive = FileIn(temp, "upstream.zip");
            log("Baixando o Nextendo " + fix.upstream + "...");
            using (var client = new Http()) client.DownloadFile(compatibleUrl, archive);
            log("Extraindo o Nextendo e verificando a mira...");
            return InstallArchive(patch, fix, archive, versions);
        }
        internal static string InstallArchive(string patch, Fix fix, string archive, string versions) {
            string final = FileIn(versions, fix.upstream);
            Require(Match(Hash(archive), fix.archiveHash), "O ZIP do Nextendo difere da versão oficial validada.");
            Directory.CreateDirectory(versions);
            string stage = FileIn(versions, ".stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try {
                ZipFile.ExtractToDirectory(archive, stage);
                string folder = FindBase(stage);
                Require(folder != null, "Ryujinx.exe ausente no ZIP.");
                Apply(patch, fix, folder);
                Directory.Move(folder, final);
                return final;
            } finally { RemoveStage(versions, stage); }
        }
        internal static void RemoveStage(string parent, string stage) {
            if (Path.GetDirectoryName(Path.GetFullPath(stage)) != Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar) ||
                !Regex.IsMatch(Path.GetFileName(stage), @"^\.stage-[a-f0-9]{32}$")) throw new IOException("Pasta temporária inesperada.");
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
    }
}
