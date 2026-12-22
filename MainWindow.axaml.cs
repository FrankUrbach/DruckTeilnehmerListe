using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;

namespace Teilnehmerliste;

public partial class MainWindow : Window
{
    private Turnier? _turnier;
    private List<KlassenEintrag> _eintraege = [];

    public MainWindow()
    {
        InitializeComponent();
        Opened += (_, _) => AnBildschirmAnpassen();
    }

    /// <summary>Maximiert das Fenster, wenn es sonst über den Bildschirm oder unter die Taskleiste ragt.</summary>
    private void AnBildschirmAnpassen()
    {
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } bildschirm) return;
        var platz = bildschirm.WorkingArea.Size.ToSize(bildschirm.Scaling);
        var fenster = FrameSize ?? ClientSize;
        if (fenster.Width > platz.Width || fenster.Height > platz.Height)
            WindowState = WindowState.Maximized;
    }

    private async void OeffnenGeklickt(object? sender, RoutedEventArgs e)
    {
        try
        {
            var dateien = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Turnierteilnehmer auswählen",
                FileTypeFilter =
                [
                    new FilePickerFileType("XML-Dateien")
                    {
                        Patterns = ["*.xml"],
                        AppleUniformTypeIdentifiers = ["public.xml"],
                    },
                ],
            });
            if (dateien.Count == 0) return;

            await using var strom = await dateien[0].OpenReadAsync();
            Laden(strom);
        }
        catch (Exception fehler)
        {
            StatusText.Text = $"Die Datei konnte nicht gelesen werden: {fehler.Message}";
        }
    }

    private async void ClickTtGeklickt(object? sender, RoutedEventArgs e)
    {
        if (await new ClickTtFenster().ShowDialog<Turnier?>(this) is { } turnier) Anzeigen(turnier);
    }

    public void Laden(Stream xml) => Anzeigen(Turnier.Laden(xml));

    public void Anzeigen(Turnier turnier)
    {
        _turnier = turnier;
        _eintraege = _turnier.Klassen.Select(k => new KlassenEintrag(k)).ToList();
        foreach (var eintrag in _eintraege)
            eintrag.PropertyChanged += (_, _) => AuswahlAnzeigen();

        TurnierText.Text = _turnier.Name;
        KlassenListe.ItemsSource = _eintraege;
        KlassenListe.SelectedIndex = _eintraege.Count > 0 ? 0 : -1;
        AlleBox.IsEnabled = _eintraege.Count > 0;
        AuswahlAnzeigen();
    }

    private void KlasseGewaehlt(object? sender, SelectionChangedEventArgs e)
    {
        var klasse = (KlassenListe.SelectedItem as KlassenEintrag)?.Klasse;
        KlassenTitel.Text = klasse?.Name ?? "Teilnehmer";
        TeilnehmerListe.ItemsSource = klasse?.Teilnehmer;
    }

    private void AlleGeklickt(object? sender, RoutedEventArgs e)
    {
        // Bei einer Teilauswahl wählt der Klick alle Klassen aus.
        var drucken = _eintraege.Any(x => !x.Drucken);
        foreach (var eintrag in _eintraege) eintrag.Drucken = drucken;
    }

    private void AuswahlAnzeigen()
    {
        var anzahl = _eintraege.Count(x => x.Drucken);
        DruckenKnopf.IsEnabled = anzahl > 0;
        AlleBox.IsChecked = anzahl == 0 ? false : anzahl == _eintraege.Count ? true : null;

        var text = _eintraege.Count == 0
            ? "Die Datei enthält keine Einzelklassen."
            : $"{anzahl} von {_eintraege.Count} Klassen für den Druck ausgewählt.";
        var warteliste = _eintraege.Sum(x => x.Klasse.AnzahlWarteliste);
        var gesamtSpieler = _eintraege.Sum(x => x.Klasse.Teilnehmer.Count) - warteliste;
        text += $"\t\tGesamtanzahl der Spieler: {gesamtSpieler}, Warteliste: {warteliste}";
        StatusText.Text = string.Join(Environment.NewLine, _turnier!.Hinweise.Prepend(text));
    }

    private void DruckenGeklickt(object? sender, RoutedEventArgs e)
    {
        try
        {
            var pfad = PdfErzeugen();
            Process.Start(new ProcessStartInfo(pfad) { UseShellExecute = true });
            StatusText.Text = "Das PDF wurde geöffnet und kann dort gedruckt werden.";
        }
        catch (Exception fehler)
        {
            StatusText.Text = $"Das PDF konnte nicht erstellt oder geöffnet werden: {fehler.Message}";
        }
    }

    /// <summary>Schreibt die angehakten Klassen in eine neue PDF-Datei im temporären Ordner.</summary>
    public string PdfErzeugen()
    {
        // Eigener Name je Druck, weil manche PDF-Programme die geöffnete Datei sperren.
        var pfad = Path.Combine(Path.GetTempPath(), $"Teilnehmerliste_{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.pdf");
        using var normal = Schrift("Inter-Regular.ttf");
        using var fett = Schrift("Inter-SemiBold.ttf");
        using var pdf = new ListenPdf(normal, fett);
        using var ziel = File.Create(pfad);
        pdf.Erzeugen(ziel, _turnier!.Name, _eintraege.Where(x => x.Drucken).Select(x => x.Klasse));
        return pfad;
    }

    private static Stream Schrift(string datei) =>
        AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/{datei}"));
}
