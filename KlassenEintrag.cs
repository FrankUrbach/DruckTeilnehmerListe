using System.ComponentModel;

namespace Teilnehmerliste;

/// <summary>Eine Klasse in der Auswahlliste, mit Häkchen für den Druck.</summary>
public sealed class KlassenEintrag(Klasse klasse) : INotifyPropertyChanged
{
    private bool _drucken;

    public Klasse Klasse { get; } = klasse;

    public bool Drucken
    {
        get => _drucken;
        set
        {
            if (_drucken == value) return;
            _drucken = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Drucken)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
