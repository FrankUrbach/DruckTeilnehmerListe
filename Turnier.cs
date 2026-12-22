using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Teilnehmerliste;

public sealed record Teilnehmer(string Nachname, string Vorname, string Verein, int? Ttr, bool Warteliste, string Doppelpartner)
{
    public string Name => $"{Nachname}, {Vorname}";
    public string TtrText => Ttr?.ToString(CultureInfo.InvariantCulture) ?? "–";
    public string WartelisteText => Warteliste ? "Warteliste" : "";
}

public sealed record Klasse(string Name, DateTime Beginn, decimal? Startgeld, IReadOnlyList<Teilnehmer> Teilnehmer)
{
    public int AnzahlWarteliste => Teilnehmer.Count(t => t.Warteliste);
    public string BeginnText => Beginn.ToString("ddd, dd.MM.yyyy, HH:mm 'Uhr'", Turnier.Deutsch);
    public string StartgeldText => Startgeld is { } s ? $"Startgeld {s.ToString("0.00", Turnier.Deutsch)} €" : "";
    public string AnzahlText => AnzahlWarteliste == 0
        ? $"{Teilnehmer.Count} Teilnehmer"
        : $"{Teilnehmer.Count - AnzahlWarteliste} Teilnehmer + {AnzahlWarteliste} Warteliste";
}

public sealed record Turnier(string Name, IReadOnlyList<Klasse> Klassen, IReadOnlyList<string> Hinweise)
{
    public static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    public static Turnier Laden(Stream xml)
    {
        // Die Datei verweist auf eine DTD im Internet. Sie wird nicht geladen, damit alles offline läuft.
        var einstellungen = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        using var leser = XmlReader.Create(xml, einstellungen);
        var wurzel = XDocument.Load(leser).Root!;
        if (wurzel.Name.LocalName != "tournament")
            throw new InvalidDataException("Die Datei ist keine Turnierteilnehmer-Datei (Element „tournament“ fehlt).");

        var wettbewerbe = wurzel.Elements("competition").ToList();
        var doppel = wettbewerbe.Where(w => Text(w, "type") == "Doppel").ToList();
        var hinweise = new List<string>();

        var klassen = wettbewerbe
            .Where(w => Text(w, "type") == "Einzel")
            .Select(w => KlasseLesen(w, doppel.Where(d => Schluessel(d) == Schluessel(w)), hinweise))
            .OrderBy(k => k.Beginn)
            .ToList();
        return new Turnier(Text(wurzel, "name"), klassen, hinweise);
    }

    private static Klasse KlasseLesen(XElement wettbewerb, IEnumerable<XElement> doppel, List<string> hinweise)
    {
        var name = KlassenName(wettbewerb);

        // Bereits gemeldete Doppel: interne Nummer -> Name des Partners
        var partner = new Dictionary<string, string>();
        foreach (var paar in doppel.SelectMany(d => d.Descendants("player")))
        {
            var personen = paar.Elements("person").ToList();
            if (personen.Count != 2) continue;
            partner[Text(personen[0], "internal-nr")] = VollerName(personen[1]);
            partner[Text(personen[1], "internal-nr")] = VollerName(personen[0]);
        }

        var vergleich = StringComparer.Create(Deutsch, ignoreCase: true);
        var teilnehmer = new List<Teilnehmer>();
        foreach (var spieler in wettbewerb.Descendants("player"))
        foreach (var person in spieler.Elements("person"))
        {
            partner.Remove(Text(person, "internal-nr"), out var doppelpartner);
            teilnehmer.Add(new Teilnehmer(
                Text(person, "lastname"),
                Text(person, "firstname"),
                Text(person, "club-name"),
                int.TryParse(Text(person, "ttr"), CultureInfo.InvariantCulture, out var ttr) && ttr > 0 ? ttr : null,
                Text(spieler, "waiting-list-player") == "true",
                doppelpartner ?? ""));
        }

        if (partner.Count > 0)
            hinweise.Add($"{name}: {partner.Count} Doppelspieler sind nicht im Einzel gemeldet und fehlen auf der Liste.");

        return new Klasse(
            name,
            DateTime.ParseExact(Text(wettbewerb, "start-date"), ["yyyy-MM-dd HH:mm", "yyyy-MM-dd"], CultureInfo.InvariantCulture),
            decimal.TryParse(Text(wettbewerb, "entry-fee"), NumberStyles.Number, CultureInfo.InvariantCulture, out var geld) ? geld : null,
            teilnehmer
                .OrderBy(t => t.Warteliste)
                .ThenBy(t => t.Nachname, vergleich)
                .ThenBy(t => t.Vorname, vergleich)
                .ToList());
    }

    private static string KlassenName(XElement w)
    {
        var name = Text(w, "ttr-remarks") is { Length: > 0 } bemerkung ? bemerkung : Text(w, "age-group");
        var (von, bis) = (Text(w, "ttr-from"), Text(w, "ttr-to"));
        return (von, bis) switch
        {
            ("" or "0", "" or "3000") => name,
            ("" or "0", _) => $"{name} (bis {bis} TTR)",
            (_, "" or "3000") => $"{name} (ab {von} TTR)",
            _ => $"{name} ({von}–{bis} TTR)",
        };
    }

    // Einzel und Doppel derselben Klasse stimmen in diesen Angaben überein.
    private static (string, string, string, string, string, string) Schluessel(XElement w) =>
        (Text(w, "start-date"), Text(w, "age-group"), Text(w, "ttr-from"), Text(w, "ttr-to"), Text(w, "ttr-remarks"), Text(w, "sex"));

    private static string VollerName(XElement person) => $"{Text(person, "lastname")}, {Text(person, "firstname")}";

    private static string Text(XElement element, string attribut) => element.Attribute(attribut)?.Value.Trim() ?? "";
}
