namespace Teilnehmerliste;

/// <summary>Findet Turnierdateien, die seit dem Anlegen dieses Objekts in einem Ordner neu dazugekommen sind.</summary>
public sealed class DownloadSuche
{
    private readonly DirectoryInfo _ordner;

    // Bereits bekannte Dateien mit ihrem Stand. Ändert sich der Stand, wird die Datei erneut geprüft.
    private readonly Dictionary<string, (DateTime, long)> _bekannt;

    public DownloadSuche(string ordner)
    {
        _ordner = new DirectoryInfo(ordner);
        _bekannt = Dateien().ToDictionary(d => d.FullName, Stand);
    }

    /// <summary>Liefert die neueste neue Turnierdatei oder null. Andere und unfertige XML-Dateien werden übergangen.</summary>
    public (string Datei, Turnier Turnier)? NeuesTurnier()
    {
        foreach (var datei in Dateien().OrderByDescending(d => d.LastWriteTimeUtc))
        {
            var stand = Stand(datei);
            if (_bekannt.TryGetValue(datei.FullName, out var alt) && alt == stand) continue;
            try
            {
                using var strom = datei.OpenRead();
                var turnier = Turnier.Laden(strom);
                _bekannt[datei.FullName] = stand;
                return (datei.FullName, turnier);
            }
            catch (IOException)
            {
                // Der Browser schreibt noch, beim nächsten Mal erneut versuchen.
            }
            catch (Exception)
            {
                _bekannt[datei.FullName] = stand;
            }
        }
        return null;
    }

    private List<FileInfo> Dateien() => _ordner.EnumerateFiles("*.xml").ToList();

    private static (DateTime, long) Stand(FileInfo datei) => (datei.LastWriteTimeUtc, datei.Length);
}
