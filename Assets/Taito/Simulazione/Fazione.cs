using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    public enum IdFazione
    {
        Giocatore = 0,
        Rivale = 1
    }

    /// <summary>Risorse e situazione di una fazione (§3.1). Gli uomini assegnati stanno negli isolati.</summary>
    public sealed class Fazione
    {
        private readonly List<int> _testimoniScoperti = new List<int>();

        internal Fazione(IdFazione id, int isolatoDiPartenza)
        {
            Id = id;
            IsolatoDiPartenza = isolatoDiPartenza;
        }

        public IdFazione Id { get; }

        public int IsolatoDiPartenza { get; }

        /// <summary>Mezze giornate rimaste questa settimana.</summary>
        public int Tempo { get; internal set; }

        /// <summary>Crediti.</summary>
        public int Denaro { get; internal set; }

        public int UominiNonAssegnati { get; internal set; }

        /// <summary>Sospetto della polizia, 0-100.</summary>
        public double Sospetto { get; internal set; }

        /// <summary>Falso quando il rivale e' uscito di scena (§4.1, V18).</summary>
        public bool InScena { get; internal set; } = true;

        /// <summary>Settimane di fila con abbastanza isolati per vincere (§5.1). A 1 scatta la pausa automatica.</summary>
        public int SettimaneInVantaggio { get; internal set; }

        /// <summary>A6: settimana dell'ultima denuncia fatta, 0 se mai (V61).</summary>
        public int UltimaDenuncia { get; internal set; }

        /// <summary>V52: fino a questa settimana il rivale arrestato fa solo la priorita' 5.</summary>
        public int ArrestatoFinoA { get; internal set; }

        /// <summary>Quante volte e' stato arrestato (solo il rivale: per il giocatore la partita finisce).</summary>
        public int Arresti { get; internal set; }

        /// <summary>V44: fino a questa settimana non si mandano uomini negli isolati.</summary>
        public int PresidiSospesiFinoA { get; internal set; }

        /// <summary>V34: chi l'ha denunciata ed e' stato scoperto.</summary>
        public IReadOnlyList<int> TestimoniScoperti => _testimoniScoperti;

        internal void Scopre(int testimone)
        {
            if (!_testimoniScoperti.Contains(testimone)) _testimoniScoperti.Add(testimone);
        }

        /// <summary>Settimane di fila senza nessuno dalla sua parte, contate dalla settimana 8 (§5.2, V17).</summary>
        public int SettimaneSenzaNessuno { get; internal set; }

        /// <summary>Fermento 1g: il prestito in corso; null nessuno.</summary>
        public Prestito Prestito { get; internal set; }

        /// <summary>Fermento 1g: la banca non presta piu' (rate saltate senza attivita' da prendere).</summary>
        public bool BancaChiusa { get; internal set; }

        /// <summary>Fermento 1e: settimane di fila senza riuscire a pagare le uscite fisse.</summary>
        public int SettimaneSenzaPagare { get; internal set; }

        /// <summary>Rivale vivo 6: ha gia' aperto il cantiere dell'opera del quartiere (una per partita).</summary>
        public bool OperaFatta { get; internal set; }

        private readonly int[] _spesi = new int[(int)VoceSpesa.Altro + 1];

        /// <summary>Rivale vivo 6: i crediti spesi per questa voce dall'inizio della partita.</summary>
        public int Spesi(VoceSpesa voce) => _spesi[(int)voce];

        internal void Spende(VoceSpesa voce, int crediti)
        {
            if (crediti > 0) _spesi[(int)voce] += crediti;
        }

        /// <summary>Una copia indipendente, per l'anteprima delle azioni (T29).</summary>
        internal Fazione Copia()
        {
            var copia = new Fazione(Id, IsolatoDiPartenza)
            {
                Tempo = Tempo,
                Denaro = Denaro,
                UominiNonAssegnati = UominiNonAssegnati,
                Sospetto = Sospetto,
                InScena = InScena,
                SettimaneInVantaggio = SettimaneInVantaggio,
                UltimaDenuncia = UltimaDenuncia,
                ArrestatoFinoA = ArrestatoFinoA,
                Arresti = Arresti,
                PresidiSospesiFinoA = PresidiSospesiFinoA,
                SettimaneSenzaNessuno = SettimaneSenzaNessuno,
                Prestito = Prestito?.Copia(),
                BancaChiusa = BancaChiusa,
                SettimaneSenzaPagare = SettimaneSenzaPagare,
                OperaFatta = OperaFatta
            };
            copia._testimoniScoperti.AddRange(_testimoniScoperti);
            Array.Copy(_spesi, copia._spesi, _spesi.Length);
            return copia;
        }
    }
}
