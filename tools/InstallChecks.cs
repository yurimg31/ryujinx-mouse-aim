using System;
using System.IO;
using System.Net;
using MouseAim;

internal static class InstallChecks
{
    [STAThread]
    static void Main(string[] args) {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        string root = args[0], setup = args[1];
        Directory.CreateDirectory(root);
        string patch = Install.GetFix(root, Console.WriteLine);
        Fix fix = Install.ReadFix(patch);
        string folder = args.Length > 2 ? Install.InstallArchive(patch, fix, args[2], Path.Combine(root,"versions")) :
            Install.Auto(patch, fix, root, root, Console.WriteLine, m => true);
        string game = Path.Combine(folder, Install.Game), original = Path.Combine(folder, "Ryujinx.exe");
        if (!Install.Match(Install.Hash(game), fix.resultHash) || !Install.Match(Install.Hash(original), fix.baseHash)) throw new Exception("Wrong install");
        string data = Path.Combine(folder, "portable", "Config.json");
        Directory.CreateDirectory(Path.GetDirectoryName(data)); File.WriteAllText(data, "preserve me");
        Install.Apply(patch, fix, folder);
        if (File.ReadAllText(data) != "preserve me") throw new Exception("Configuration changed");
        string desktop = Path.Combine(root,"test-desktop");
        SetupWindow.Finish(folder, desktop, root, setup);
        SetupWindow.Finish(folder, desktop, root, setup);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(Path.Combine(desktop,"Nextendo com Mira.lnk"));
        if (!Install.Match((string)link.TargetPath, Path.Combine(folder, Install.Starter)) ||
            (string)link.Arguments != "--play" || !Install.Match((string)link.WorkingDirectory, folder))
            throw new Exception("Wrong shortcut");
        string invalid = Path.Combine(root,"wrong-base"); Directory.CreateDirectory(invalid);
        File.WriteAllText(Path.Combine(invalid, "Ryujinx.exe"), "other release");
        try { Install.Apply(patch, fix, invalid); throw new Exception("Accepted wrong version"); }
        catch (InvalidDataException) { }
        if (File.Exists(Path.Combine(invalid, Install.Game))) throw new Exception("Partial install");
        Console.WriteLine("PASS: official download, verified v4, reinstallation, user data, desktop shortcut and mismatched base.");
    }
}
