using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

public class Panel {
    static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    readonly Window window = (Window)XamlReader.Load(Resource("Panel.xaml"));
    T Get<T>(string name) where T : class { return (T)window.FindName(name); }
    ComboBox folders;
    Button install, check, scan, browse;
    TextBlock current, latest, info;
    Pack release;
    Launcher upgrade;
    bool updating, checkingLauncher;
    Button launcherButton;
    TextBlock launcherStatus;
    string version, error;
    bool checking, reading, installing;
    bool searching;
    string Dir { get { return folders.SelectedItem as string; } }

    public Panel() {
        Get<DockPanel>("Header").MouseLeftButtonDown += delegate { window.DragMove(); };
        Get<Button>("Minimize").Click += delegate { window.WindowState = WindowState.Minimized; };
        Get<Button>("CloseWindow").Click += delegate { window.Close(); };
        folders = Get<ComboBox>("Folders");
        current = Get<TextBlock>("Current");
        latest = Get<TextBlock>("Latest");
        info = Get<TextBlock>("Info");
        launcherButton = Get<Button>("LauncherButton");
        launcherStatus = Get<TextBlock>("LauncherStatus");
        Get<TextBlock>("LauncherVersion").Text = "Launcher  v" + Launcher.Current.ToString(3);
        launcherButton.Click += delegate { if (upgrade == null) CheckLauncher(); else Upgrade(); };
        window.Closing += (s,e) => { if (updating) e.Cancel = true; };
        install = Get<Button>("Install");
        check = Get<Button>("Check");
        scan = Get<Button>("Scan");
        browse = Get<Button>("Browse");
        foreach (var name in new [] {"Logo","Hero"}) {
            using (var stream = Resource(name == "Logo" ? "coop.png" : "coop2.png"))
                Get<Image>(name).Source = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }
        window.Icon = Get<Image>("Logo").Source;
        folders.SelectionChanged += delegate { ReadVersion(); };
        browse.Click += delegate {
            using (var dialog = new Forms.FolderBrowserDialog()) {
                dialog.Description = "Elige la carpeta del juego (.minecraft), de la instancia o de resourcepacks.";
                if (dialog.ShowDialog() != Forms.DialogResult.OK) return;
                string path = dialog.SelectedPath;
                if (!Pack.IsPackFolder(Path.GetFileName(path)))
                    path = Path.Combine(path,"resourcepacks");
                Add(path);
                folders.SelectedItem = path;
            }
        };
        scan.Click += delegate { Search(true); };
        check.Click += delegate { Check(); };
        install.Click += delegate { Install(); };
        window.Loaded += delegate { Search(); Check(); CheckLauncher(); };
    }
    void Add(string path) {
        if (!folders.Items.Cast<string>().Contains(path,StringComparer.OrdinalIgnoreCase)) folders.Items.Add(path);
    }
    async void Search(bool manual = false) {
        var result = Get<TextBlock>("SearchResult");
        result.Text = "Buscando en Roaming…";
        searching = true;
        scan.IsEnabled = false;
        Update();
        try {
            var paths = await Task.Run(() => Pack.Search(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData))
                .ToList());
            if (!installing) {
                result.Text = paths.Count == 0 ? "No se encontró ninguna carpeta de recursos dentro de las carpetas con punto de Roaming."
                    : paths.Count == 1 ? "Carpeta encontrada: " + paths[0].Substring(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData).Length + 1)
                    : "Carpetas de recursos encontradas: " + paths.Count + ". Elige la de tu partida.";
                var previous = Dir;
                folders.Items.Clear();
                foreach (var path in paths) Add(path);
                if (previous != null && paths.Contains(previous)) folders.SelectedItem = previous;
                else if (paths.Count > 0) folders.SelectedIndex = 0;
                else folders.ToolTip = "Pulsa Elegir… para seleccionar la carpeta manualmente.";
                if (manual && paths.Count > 0) {
                    folders.Focus();
                    folders.IsDropDownOpen = true;
                }
            }
        } catch (Exception ex) { result.Text = "Error al buscar en Roaming. " + ex.Message; }
        searching = false;
        scan.IsEnabled = !installing;
        Update();
    }
    async void ReadVersion() {
        string path = Dir;
        if (path == null) { version = null; reading = false; Update(); return; }
        folders.ToolTip = path;
        reading = true;
        Update();
        try {
            var value = await Task.Run(() => Pack.Version(path));
            if (path != Dir) return;
            version = value;
        } catch (Exception ex) { version = ""; error = ex.Message; }
        reading = false;
        Update();
    }
    async void CheckLauncher() {
        checkingLauncher = true;
        launcherButton.IsEnabled = false;
        launcherStatus.Foreground = Brushes.LightGray;
        launcherStatus.Text = "Consultando GitHub…";
        try {
            upgrade = await Task.Run(() => Launcher.Latest());
            if (upgrade != null) {
                launcherStatus.Text = "Nueva versión disponible: " + upgrade.tag_name;
                launcherStatus.Foreground = Brushes.LightGreen;
                launcherButton.Content = "Actualizar launcher";
            } else launcherStatus.Text = "No hay versiones nuevas publicadas.";
        } catch (Exception ex) {
            launcherStatus.Text = "No se pudo comprobar la versión. " + ex.Message;
            launcherStatus.Foreground = Brushes.LightSalmon;
        }
        checkingLauncher = false;
        launcherButton.IsEnabled = !installing;
    }

    async void Upgrade() {
        if (installing || updating || upgrade == null) return;
        if (MessageBox.Show(window, "¿Descargar " + upgrade.tag_name + " desde GitHub y reiniciar el launcher?",
            "Actualizar Unilume", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        updating = true;
        window.IsEnabled = false;
        launcherStatus.Text = "Descargando y verificando la actualización…";
        try {
            await Task.Run(() => upgrade.Install());
            updating = false;
            window.Close();
        } catch (Exception ex) {
            updating = false;
            window.IsEnabled = true;
            launcherStatus.Text = "No se pudo actualizar. " + ex.Message;
            launcherStatus.Foreground = Brushes.LightSalmon;
        }
    }

    async void Check() {
        checking = true;
        error = null;
        Update();
        try { release = await Task.Run(() => Pack.Latest()); }
        catch (Exception ex) { release = null; error = "No se pudo consultar GitHub. " + ex.Message; }
        checking = false;
        Update();
    }
    void Update() {
        if (installing) return;
        current.Text = reading ? "Leyendo…" : Dir == null ? "—" : version == null ? "Sin instalar" : version == "" ? "Desconocida" : version;
        latest.Text = checking ? "Consultando…" : release == null ? "—" : release.tag_name;
        current.ToolTip = current.Text;
        latest.ToolTip = latest.Text;
        bool same = release != null && version == release.tag_name;
        check.IsEnabled = !checking;
        install.IsEnabled = release != null && Dir != null && !same && !checking && !reading && !searching;
        install.Content = same ? "Al día" : version == null ? "Instalar" : version == "" ? "Reemplazar" : "Actualizar";
        info.Foreground = Brushes.LightGray;
        info.Text = error ?? (Dir == null ? (searching ? "Buscando en Roaming…" : "Elige la carpeta del juego en la lista o pulsa Elegir…")
            : checking || reading ? "Comprobando versiones…" : same ? "Ya tienes la última versión. Activa Unilume en Opciones → Paquetes de recursos."
            : version == null ? "Se guardará Unilume.zip en la carpeta seleccionada."
            : version == "" ? "Ya existe Unilume.zip. No se reconoce su versión." : "Hay una nueva versión disponible para descargar.");
        if (error != null) info.Foreground = Brushes.LightSalmon;
        else if (same || (install.IsEnabled && !String.IsNullOrEmpty(version))) info.Foreground = Brushes.LightGreen;
    }
    async void Install() {
        string path = Dir;
        if (version == "" && MessageBox.Show(window,"¿Reemplazar el Unilume.zip existente?","Unilume",MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        installing = true;
        launcherButton.IsEnabled = false;
        error = null;
        scan.IsEnabled = check.IsEnabled = browse.IsEnabled = folders.IsEnabled = install.IsEnabled = false;
        info.Text = "Descargando y comprobando el pack…";
        try {
            await Task.Run(() => release.Install(path));
            version = release.tag_name;
        } catch (Exception ex) { error = ex.Message; }
        installing = false;
        launcherButton.IsEnabled = !checkingLauncher;
        scan.IsEnabled = browse.IsEnabled = folders.IsEnabled = true;
        Update();
    }
    [STAThread]
    public static void Main() { new Application().Run(new Panel().window); }
}
