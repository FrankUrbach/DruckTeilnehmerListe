using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Teilnehmerliste;

/// <summary>
/// Öffnet click-TT im Browser und wartet, bis der Anwender dort die Teilnehmerdatei gesichert hat.
/// Ergebnis ist das gelesene Turnier oder null.
/// </summary>
public partial class ClickTtFenster : Window
{
    private static readonly Uri Startseite = new("https://wttv.click-tt.de/cgi-bin/WebObjects/nuLigaTTDE.woa/wa/home");

    private readonly DispatcherTimer _takt = new() { Interval = TimeSpan.FromSeconds(1) };
    private DownloadSuche? _suche;
    private Turnier? _turnier;

    public ClickTtFenster() : this(null) { }

    /// <param name="ordner">Überwachter Ordner; ohne Angabe der Download-Ordner des Anwenders.</param>
    public ClickTtFenster(string? ordner)
    {
        InitializeComponent();
        _takt.Tick += (_, _) => Suchen();
        Opened += async (_, _) =>
        {
            ordner ??= (await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads))?.TryGetLocalPath()
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            try
            {
                _suche = new DownloadSuche(ordner);
                FundText.Text = $"Warte auf die Datei im Ordner „{Path.GetFileName(ordner)}“ …";
                _takt.Start();
            }
            catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
            {
                KeinZugriff();
            }
        };
        Closed += (_, _) => _takt.Stop();
    }

    private void Suchen()
    {
        try
        {
            if (_suche!.NeuesTurnier() is not var (datei, turnier)) return;
            _turnier = turnier;
            WarteBalken.IsVisible = false;
            FundText.Text = $"Gefunden: {turnier.Name}{Environment.NewLine}{turnier.Klassen.Count} Klassen, Datei „{Path.GetFileName(datei)}“";
            LadenKnopf.IsEnabled = true;
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            KeinZugriff();
        }
    }

    private void KeinZugriff()
    {
        _takt.Stop();
        WarteBalken.IsVisible = false;
        FundText.Text = "Der Ordner „Downloads“ kann nicht gelesen werden. Bitte die Datei sichern, dieses Fenster schließen und sie über „XML-Datei auswählen“ öffnen.";
    }

    private async void BrowserGeklickt(object? sender, RoutedEventArgs e)
    {
        if (!await Launcher.LaunchUriAsync(Startseite))
            FundText.Text = $"Der Browser konnte nicht geöffnet werden. Bitte diese Adresse selbst aufrufen: {Startseite}";
    }

    private void LadenGeklickt(object? sender, RoutedEventArgs e) => Close(_turnier);

    private void AbbrechenGeklickt(object? sender, RoutedEventArgs e) => Close(null);
}
