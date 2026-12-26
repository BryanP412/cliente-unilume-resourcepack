using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Web.Script.Serialization;

[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyTitle("Unilume Resourcepack")]

public sealed class Launcher {
    const string Repo = "BryanP412/cliente-unilume-resourcepack";
    const string Api = "https://api.github.com/repos/" + Repo + "/releases/latest";
    const string FileName = "unilume-resourcepack.exe";
    public static readonly Version Current = typeof(Launcher).Assembly.GetName().Version;
    public string tag_name;
    public Pack.Asset[] assets;

    public static Version Parse(string tag) {
        Version value;
        if (String.IsNullOrEmpty(tag) || !Version.TryParse(tag.TrimStart('v','V'), out value))
            throw new InvalidDataException("Etiqueta de versión inválida.");
        return new Version(value.Major, value.Minor, Math.Max(value.Build,0), Math.Max(value.Revision,0));
    }

    public static Launcher Latest() {
        using (var web = Pack.Client()) {
            try {
                var release = new JavaScriptSerializer().Deserialize<Launcher>(web.DownloadString(Api));
                return Parse(release.tag_name) > Current ? release : null;
            } catch (WebException ex) {
                var response = ex.Response as HttpWebResponse;
                if (response == null || response.StatusCode != HttpStatusCode.NotFound) throw;
                response.Dispose();
                return null;
            }
        }
    }

    Pack.Asset SelectAsset() {
        foreach (string name in new [] {FileName, "unilume-resourcepack.zip"}) {
            var asset = assets.FirstOrDefault(a => String.Equals(a.name,name,StringComparison.OrdinalIgnoreCase));
            if (asset == null) continue;
            string expected = "https://github.com/" + Repo + "/releases/download/" + tag_name + "/" + asset.name;
            if (!String.Equals(asset.browser_download_url, expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("El archivo no pertenece a la release del launcher.");
            return asset;
        }
        throw new InvalidDataException("Falta unilume-resourcepack.exe o unilume-resourcepack.zip en la release.");
    }

    internal void Prepare(Pack.Asset asset, string download, string ready) {
        if (!String.Equals(asset.digest, "sha256:" + Pack.Hash(download), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("No se pudo verificar el SHA-256 de la descarga.");
        if (asset.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) {
            using (var zip = ZipFile.OpenRead(download)) {
                var entry = zip.Entries.SingleOrDefault(e => String.Equals(e.Name,FileName,StringComparison.OrdinalIgnoreCase));
                if (entry == null) throw new InvalidDataException("El ZIP no contiene el launcher.");
                entry.ExtractToFile(ready);
            }
        } else File.Move(download, ready);
        var binary = AssemblyName.GetAssemblyName(ready);
        if (binary.Name != typeof(Launcher).Assembly.GetName().Name ||
            binary.Version != Parse(tag_name) || binary.Version <= Current)
            throw new InvalidDataException("El ejecutable no corresponde a la versión anunciada.");
    }

    internal static void Replace(string current, string ready, Action<string> start) {
        string backup = current + ".previous";
        if (File.Exists(backup)) {
            if (AssemblyName.GetAssemblyName(backup).Name != typeof(Launcher).Assembly.GetName().Name)
                throw new IOException("Ya existe otra copia en " + backup);
            File.Delete(backup);
        }
        File.Move(current, backup);
        try {
            File.Move(ready, current);
            try { start(current); }
            catch { File.Move(current, ready); throw; }
        } catch {
            File.Move(backup, current);
            throw;
        }
    }

    public void Install() {
        var asset = SelectAsset();
        string current = typeof(Launcher).Assembly.Location;
        string download = current + "." + Guid.NewGuid() + ".tmp";
        string ready = download + ".exe";
        try {
            using (var web = Pack.Client()) web.DownloadFile(asset.browser_download_url,download);
            Prepare(asset,download,ready);
            Replace(current,ready,path => {
                using (var process = Process.Start(new ProcessStartInfo(path) {
                    WorkingDirectory = Path.GetDirectoryName(path), UseShellExecute = false
                })) {
                    if (process == null) throw new IOException("No se pudo reiniciar el launcher.");
                }
            });
        } finally {
            File.Delete(download);
            File.Delete(ready);
        }
    }
}
