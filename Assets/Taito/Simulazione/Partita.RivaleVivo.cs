using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Un rivale vivo, 1b: il temperamento del rivale, uno per partita [inventata per il gioco].</summary>
    public enum Temperamento
    {
        /// <summary>Regola spenta: i pesi di base.</summary>
        Nessuno,

        /// <summary>Difende, cambia piano tardi, mantiene la parola.</summary>
        Prudente,

        /// <summary>Attacca presto, cambia spesso, tradisce volentieri.</summary>
        Impulsivo,

        /// <summary>Aspetta il momento, colpisce dove sei debole, tradisce solo se conviene.</summary>
        Calcolatore,
    }

    /// <summary>1a: che cosa vuole fare il rivale [inventata per il gioco].</summary>
    public enum TipoPiano
    {
        /// <summary>Prendere un isolato di nessuno.</summary>
        Prendere,

        /// <summary>Toglierti un tuo isolato.</summary>
        Togliere,

        /// <summary>Difendere un suo isolato in bilico.</summary>
        Difendere,

        /// <summary>Colpire una tua struttura (parte 2).</summary>
        Colpire,
    }

    /// <summary>1a: perche' il rivale ha cambiato piano.</summary>
    public enum PerchePiano
    {
        /// <summary>Non aveva un piano (all'inizio, o il vecchio non era piu' possibile).</summary>
        Nuovo,

        /// <summary>Il controllo: la gente che gli manca non e' diminuita.</summary>
        NonFunziona,

        /// <summary>Un altro isolato valeva molto di piu'.</summary>
        MeglioAltrove,

        /// <summary>Ha preso l'isolato (o l'isolato in bilico e' tornato sicuro).</summary>
        Raggiunto,

        /// <summary>L'isolato non si poteva piu' (chiuso, perso, lontano).</summary>
        NonPiuPossibile,

        /// <summary>Rivale vivo 3: ha scoperto il tuo informatore, e cambia isolato.</summary>
        Scoperto,
    }

    /// <summary>
    /// 1a: il piano del rivale. <see cref="DallaSettimana"/> e' quando comincia (la settimana dopo la scelta, come la voce);
    /// <see cref="Mancano"/> la gente che gli mancava quando l'ha scelto; <see cref="Perche"/> perche' ha lasciato il piano prima.
    /// </summary>
    public sealed record PianoRivale(TipoPiano Tipo, int Isolato, int Settimana, int DallaSettimana, PerchePiano Perche, int Mancano,
        double Punteggio);

    public sealed partial class Partita
    {
        private const int SemeDelTemperamento = 0x5E3A71C9;

        private readonly List<PianoRivale> _piani = new List<PianoRivale>();

        /// <summary>1b: il temperamento del rivale (Nessuno con la regola spenta). La grafica lo mostra solo quando e' noto.</summary>
        public Temperamento TemperamentoRivale { get; private set; }

        /// <summary>1a: tutti i piani del rivale, in ordine (per il registro, le prove e, con l'informatore, la grafica).</summary>
        public IReadOnlyList<PianoRivale> Piani => _piani;

        /// <summary>1a: il piano di adesso; null se non ne ha (o la regola e' spenta).</summary>
        public PianoRivale PianoDelRivale { get; private set; }

        /// <summary>1b: il temperamento si sa dopo la meta' della partita (prima, solo spiando: parte 3).</summary>
        public bool TemperamentoNoto =>
            TemperamentoRivale != Temperamento.Nessuno && SettimanaInCorso > Impostazioni.Durata / 2;

        internal void CambiaPiano(PianoRivale piano)
        {
            PianoDelRivale = piano;
            _pianoScoperto = false; // rivale vivo 3: un piano nuovo, la scoperta e' consumata
            if (piano != null) _piani.Add(piano);
        }

        /// <summary>1b: dal seme, con un generatore suo: un terzo ciascuno.</summary>
        private void ScegliIlTemperamento()
        {
            if (!Parametri.Temperamento) return;
            var rng = new Rng(Impostazioni.Seme ^ SemeDelTemperamento);
            TemperamentoRivale = (Temperamento)(1 + rng.ProssimoIntero(3));
        }

        /// <summary>
        /// 1c: le spese fisse di una settimana (stipendi, mantenimento degli edifici, uscite degli affari), dalla previsione
        /// dei crediti, come allo scatto.
        /// </summary>
        public int SpeseFisseSettimanali(IdFazione chi)
        {
            PrevisioneCrediti p = PrevisioneCrediti(chi);
            return p.Uomini * p.StipendioUomo + p.Mantenimento + p.UsciteAffari;
        }

        /// <summary>1c: i crediti oltre le spese fisse di <see cref="ParametriSimulazione.SettimaneCreditiDaTenere"/> settimane.</summary>
        public int CreditiLiberi(IdFazione chi) =>
            Fazione(chi).Denaro - Parametri.SettimaneCreditiDaTenere * SpeseFisseSettimanali(chi);
    }
}
