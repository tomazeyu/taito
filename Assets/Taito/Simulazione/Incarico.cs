using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Quartieri diversi, parte 1 (T61): un militante che parla con i vicini al posto di chi lo segue, ogni settimana, in un
    /// isolato (il suo o uno confinante). [inventata per il gioco]
    /// </summary>
    public sealed class Incarico
    {
        public Incarico(IdFazione di, int militante, int isolato, int dallaSettimana)
        {
            Di = di;
            Militante = militante;
            Isolato = isolato;
            DallaSettimana = dallaSettimana;
        }

        public IdFazione Di { get; }

        /// <summary>L'abitante che parla.</summary>
        public int Militante { get; }

        /// <summary>L'isolato affidato.</summary>
        public int Isolato { get; }

        public int DallaSettimana { get; }

        internal Incarico Copia() => new Incarico(Di, Militante, Isolato, DallaSettimana);
    }

    public enum TipoFattoIncarico
    {
        /// <summary>Ha parlato con <see cref="FattoIncarico.Ascoltati"/>.</summary>
        HaParlato,

        /// <summary>Questa settimana non c'erano i crediti: non ha parlato.</summary>
        SenzaCrediti,

        /// <summary>Finito: nell'isolato ti seguono tutti.</summary>
        TuttiSeguono,

        /// <summary>Finito: il suo sostegno e' sceso sotto la soglia.</summary>
        SostegnoBasso,

        /// <summary>Finito: si e' piegato al rivale.</summary>
        SiPiega,

        /// <summary>Finito: lavora per il rivale.</summary>
        LavoraPerIlRivale,

        /// <summary>Finito: revocato da chi l'aveva dato.</summary>
        Revocato
    }

    /// <summary>T61: un fatto degli incarichi, per la cronaca e la mappa. <see cref="Sostegno"/>: il sostegno dato in tutto.</summary>
    public sealed record FattoIncarico(int Settimana, TipoFattoIncarico Tipo, IdFazione Di, int Militante, int Isolato,
        IReadOnlyList<int> Ascoltati = null, double Sostegno = 0)
    {
        /// <summary>L'incarico e' finito con questo fatto.</summary>
        public bool Finito => Tipo != TipoFattoIncarico.HaParlato && Tipo != TipoFattoIncarico.SenzaCrediti;
    }
}
