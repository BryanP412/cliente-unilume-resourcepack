using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

public class Pack {
    const string Api = "https://api.github.com/repos/BryanP412/unilume_resourcepack/releases/latest";
    public class Asset { public string name; public string browser_download_url; public string digest; }
    public string tag_name;
    public Asset[] assets;
    public string zipball_url;
    static string Cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Unilume", "packs");

    internal static WebClient Client() {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var web = new WebClient();
        web.Headers["User-Agent"] = "Unilume-Resourcepack";
        web.Encoding = System.Text.Encoding.UTF8;
        return web;
    }
    public static Pack Latest() {
        using (var web = Client())
            return new JavaScriptSerializer().Deserialize<Pack>(web.DownloadString(Api));
    }
    internal static string Hash(string file) {
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }
    public static string Target(string dir) { return Path.Combine(dir, "Unilume.zip"); }
    public static string Version(string dir) {
        if (!File.Exists(Target(dir))) return null;
        var record = Path.Combine(Cache, Hash(Target(dir)));
        return File.Exists(record) ? File.ReadAllText(record) : "";
    }
    public void Install(string dir) {
        var choices = assets.Where(a => a.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)).ToList();
        if (choices.Count > 1) choices = choices.Where(a => a.name.ToLowerInvariant().Contains("unilume")).ToList();
        if (choices.Count > 1) throw new InvalidDataException("Hay varios ZIP de Unilume en la release.");
        var asset = choices.FirstOrDefault();
        Directory.CreateDirectory(dir);
        string tmp = Path.Combine(dir, Guid.NewGuid() + ".tmp"), ready = tmp + ".ready";
        try {
            using (var web = Client()) web.DownloadFile(asset == null ? zipball_url : asset.browser_download_url, tmp);
            if (asset != null && !String.IsNullOrEmpty(asset.digest) && asset.digest != "sha256:" + Hash(tmp))
                throw new InvalidDataException("El ZIP descargado no coincide con GitHub.");
            Normalize(tmp, ready);
            Directory.CreateDirectory(Cache);
            File.WriteAllText(Path.Combine(Cache, Hash(ready)), tag_name);
            if (File.Exists(Target(dir))) File.Replace(ready, Target(dir), null);
            else File.Move(ready, Target(dir));
        } finally {
            File.Delete(tmp);
            File.Delete(ready);
        }
    }
    static void Normalize(string source, string ready) {
        using (var zip = ZipFile.OpenRead(source)) {
            var metadata = zip.Entries.Where(e => e.Name == "pack.mcmeta").OrderBy(e => e.FullName.Length).FirstOrDefault();
            if (metadata == null) throw new InvalidDataException("El ZIP no contiene pack.mcmeta.");
            string prefix = metadata.FullName.Substring(0, metadata.FullName.Length - metadata.Name.Length);
            if (!zip.Entries.Any(e => e.FullName.StartsWith(prefix + "assets/", StringComparison.Ordinal) && e.Name != ""))
                throw new InvalidDataException("El ZIP no contiene recursos.");
            if (prefix != "") {
                using (var output = ZipFile.Open(ready, ZipArchiveMode.Create))
                    foreach (var item in zip.Entries) {
                        if (!item.FullName.StartsWith(prefix, StringComparison.Ordinal) || item.Name == "") continue;
                        var name = item.FullName.Substring(prefix.Length);
                        if (name.StartsWith(".git")) continue;
                        using (var input = item.Open())
                        using (var dest = output.CreateEntry(name, CompressionLevel.Fastest).Open()) input.CopyTo(dest);
                    }
                return;
            }
        }
        File.Move(source, ready);
    }

    public static bool IsPackFolder(string name) {
        return String.Equals(name, "resourcepacks", StringComparison.OrdinalIgnoreCase)
            || String.Equals(name, "resourcepack", StringComparison.OrdinalIgnoreCase);
    }

    public static IEnumerable<string> Search(string roaming) {
        if (String.IsNullOrEmpty(roaming) || !Directory.Exists(roaming)) yield break;
        var roots = new DirectoryInfo(roaming).EnumerateDirectories(".*", SearchOption.TopDirectoryOnly)
            .Where(d => d.Name.StartsWith(".", StringComparison.Ordinal) &&
                        (d.Attributes & FileAttributes.ReparsePoint) == 0)
            .OrderByDescending(d => d.Name.Equals(".minecraft", StringComparison.OrdinalIgnoreCase));
        var pending = new Queue<DirectoryInfo>(roots);
        while (pending.Count > 0) {
            var dir = pending.Dequeue();
            if (IsPackFolder(dir.Name)) {
                yield return dir.FullName;
                continue;
            }
            try {
                foreach (var child in dir.EnumerateDirectories()) {
                    if ((child.Attributes & FileAttributes.ReparsePoint) == 0) pending.Enqueue(child);
                }
            } catch (UnauthorizedAccessException) { continue; }
              catch (IOException) { continue; }
        }
    }
}
