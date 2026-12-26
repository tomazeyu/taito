using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Perche' la voce di un parco arriva, o non arriva, in un isolato confinante (T34).</summary>
    public enum MotivoVoce
    {
        Arriva,
        RegolaSpenta,
        ParcoNonPronto,
        IsolatoDiNessuno,
        MeritoNonPositivo,

        /// <summary>Il confinante e' gia' di chi tiene il parco.</summary>
        VicinoGiaSuo,

        /// <summary>Li' arriva gia' la voce di un altro parco della stessa fazione, migliore (o pari, con l'id piu' basso).</summary>
        ArrivaDaUnAltroParco
    }

    /// <summary>
    /// La voce verso un isolato confinante: il sostegno previsto a persona (prima delle idee in concorrenza e del limite a
    /// 100) se arriva; altrimenti il motivo. <see cref="Parco"/> e' il parco da cui arriva la voce (questo o un altro).
    /// </summary>
    public sealed record VoceVerso(int Isolato, MotivoVoce Motivo, double SostegnoPrevisto, int? Parco);

    /// <summary>Dove arriverebbe adesso la voce del parco di un isolato: per chi lo tiene, con il merito di adesso.</summary>
    public sealed record PrevisioneVoce(int Parco, IdFazione? Chi, double? Merito, MotivoVoce Motivo, IReadOnlyList<VoceVerso> Vicini);

    /// <summary>
    /// La voce arrivata nello scatto che chiude la settimana <see cref="Settimana"/> (la stessa delle sue variazioni): dal
    /// parco all'isolato, verso la fazione. <see cref="SostegnoPrevisto"/> a persona; <see cref="SostegnoArrivato"/>
    /// sommato su tutti, dopo le idee in concorrenza e il limite a 100.
    /// </summary>
    public sealed record VoceArrivata(int Settimana, int Parco, int Isolato, IdFazione Chi, double SostegnoPrevisto, double SostegnoArrivato);
}
