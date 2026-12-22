using SkiaSharp;

namespace Teilnehmerliste;

/// <summary>Zeichnet die Teilnehmerlisten als PDF (A4 hoch, jede Klasse beginnt auf einer neuen Seite).</summary>
public sealed class ListenPdf : IDisposable
{
    // Alle Maße in Punkt (1/72 Zoll)
    private const float Breite = 595.28f, Hoehe = 841.89f;
    private const float Links = 36, Rechts = Breite - 36, Oben = 36, Unten = Hoehe - 48;
    private const float ZeilenHoehe = 24, Kasten = 13;
    private const float XDa = Links, XBezahlt = 72, XName = 112, XVerein = 254, XTtr = 382, XPartner = 418;

    private readonly SKTypeface _normal, _fett;
    private readonly SKPaint _schwarz = new() { Color = SKColors.Black, IsAntialias = true };
    private readonly SKPaint _linie = new() { Color = SKColors.Black, IsStroke = true, StrokeWidth = 0.9f, IsAntialias = true };
    private readonly SKPaint _trenner = new() { Color = new SKColor(0xBB, 0xBB, 0xBB), IsStroke = true, StrokeWidth = 0.5f, IsAntialias = true };

    public ListenPdf(Stream normal, Stream fett)
    {
        _normal = SKTypeface.FromStream(normal) ?? throw new InvalidOperationException("Schrift konnte nicht geladen werden.");
        _fett = SKTypeface.FromStream(fett) ?? throw new InvalidOperationException("Schrift konnte nicht geladen werden.");
    }

    public void Erzeugen(Stream ziel, string turnierName, IEnumerable<Klasse> klassen)
    {
        using var dokument = SKDocument.CreatePdf(ziel);
        foreach (var klasse in klassen)
        {
            var seiten = Umbrechen(klasse);
            for (var i = 0; i < seiten.Count; i++)
            {
                var flaeche = dokument.BeginPage(Breite, Hoehe);
                SeiteZeichnen(flaeche, turnierName, klasse, seiten[i], i + 1, seiten.Count);
                dokument.EndPage();
            }
        }
        dokument.Close();
    }

    /// <summary>Verteilt die Zeilen auf Seiten; null steht für die Überschrift „Warteliste“.</summary>
    private static List<List<Teilnehmer?>> Umbrechen(Klasse klasse)
    {
        var proSeite = (int)((Unten - TabellenStart) / ZeilenHoehe);
        var seiten = new List<List<Teilnehmer?>> { new() };
        var wartelisteBegonnen = false;
        foreach (var t in klasse.Teilnehmer)
        {
            var neueUeberschrift = t.Warteliste && !wartelisteBegonnen;
            // Die Überschrift darf nicht allein am Seitenende stehen.
            if (seiten[^1].Count + (neueUeberschrift ? 2 : 1) > proSeite) seiten.Add([]);
            if (neueUeberschrift)
            {
                seiten[^1].Add(null);
                wartelisteBegonnen = true;
            }
            seiten[^1].Add(t);
        }
        return seiten;
    }

    private const float TabellenStart = Oben + 78;

    private void SeiteZeichnen(SKCanvas c, string turnier, Klasse klasse, List<Teilnehmer?> zeilen, int seite, int seiten)
    {
        Schreiben(c, turnier, Links, Oben + 10, 10, _normal, Rechts - Links);
        Schreiben(c, klasse.Name, Links, Oben + 31, 17, _fett, Rechts - Links);
        var angaben = new[] { klasse.BeginnText, klasse.StartgeldText, klasse.AnzahlText }.Where(s => s != "");
        Schreiben(c, string.Join("   ·   ", angaben), Links, Oben + 48, 10, _normal, Rechts - Links);

        const float kopf = TabellenStart - 6;
        Schreiben(c, "Da", XDa, kopf, 8.5f, _fett, 34);
        Schreiben(c, "Bezahlt", XBezahlt, kopf, 8.5f, _fett, 38);
        Schreiben(c, "Name, Vorname", XName, kopf, 8.5f, _fett, 130);
        Schreiben(c, "Verein", XVerein, kopf, 8.5f, _fett, 120);
        Schreiben(c, "TTR", XTtr, kopf, 8.5f, _fett, 30);
        Schreiben(c, "Doppelpartner", XPartner, kopf, 8.5f, _fett, 140);
        c.DrawLine(Links, TabellenStart, Rechts, TabellenStart, _linie);

        var y = TabellenStart;
        foreach (var t in zeilen)
        {
            var grundlinie = y + ZeilenHoehe / 2 + 3.6f;
            if (t is null)
            {
                Schreiben(c, "Warteliste", Links, grundlinie, 11, _fett, 200);
            }
            else
            {
                var kastenY = y + (ZeilenHoehe - Kasten) / 2;
                c.DrawRect(XDa, kastenY, Kasten, Kasten, _linie);
                c.DrawRect(XBezahlt, kastenY, Kasten, Kasten, _linie);
                Schreiben(c, t.Name, XName, grundlinie, 10, _fett, XVerein - XName - 6);
                Schreiben(c, t.Verein, XVerein, grundlinie, 8.5f, _normal, XTtr - XVerein - 6);
                Schreiben(c, t.TtrText, XTtr, grundlinie, 10, _normal, XPartner - XTtr - 4);
                c.DrawRect(XPartner, y + 2.5f, Rechts - XPartner, ZeilenHoehe - 5, _linie);
                Schreiben(c, t.Doppelpartner, XPartner + 5, grundlinie, 9.5f, _normal, Rechts - XPartner - 10);
            }
            y += ZeilenHoehe;
            c.DrawLine(Links, y, XPartner - 6, y, _trenner);
        }

        Schreiben(c, klasse.Name, Links, Hoehe - 28, 8, _normal, 350);
        var text = $"Seite {seite} von {seiten}";
        using var schrift = new SKFont(_normal, 8);
        Schreiben(c, text, Rechts - schrift.MeasureText(text), Hoehe - 28, 8, _normal, 100);
    }

    /// <summary>Schreibt einzeilig und verkleinert die Schrift, falls der Text sonst nicht in die Spalte passt.</summary>
    private void Schreiben(SKCanvas c, string text, float x, float y, float groesse, SKTypeface schnitt, float maxBreite)
    {
        using var schrift = new SKFont(schnitt, groesse) { Subpixel = true };
        var breite = schrift.MeasureText(text);
        if (breite > maxBreite) schrift.Size = groesse * maxBreite / breite;
        c.DrawText(text, x, y, SKTextAlign.Left, schrift, _schwarz);
    }

    public void Dispose()
    {
        _normal.Dispose(); _fett.Dispose();
        _schwarz.Dispose(); _linie.Dispose(); _trenner.Dispose();
    }
}
