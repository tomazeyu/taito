using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Fermento 1b: i due rami delle attivita'.</summary>
    public enum Ramo
    {
        Commercio,
        Artigianato
    }

    /// <summary>
    /// Fermento 1a, 1b: un'attivita' in un isolato. <see cref="Di"/> null: un negozio (o una bancarella) indipendente, con il
    /// suo gestore. Livello 1: bancarella o bottega (nessuna casella, sul marciapiede); 2: negozio o laboratorio (una
    /// casella); 3: supermercato (tutte le caselle) o officina (una meta'). Mentre si ingrandisce, il livello di prima
    /// continua a funzionare. [inventata per il gioco]
    /// </summary>
    public sealed class Attivita
    {
        private readonly List<int> _dipendenti = new List<int>();
        private readonly List<int> _clienti = new List<int>();

        internal Attivita(int id, Ramo ramo, IdFazione? di, int isolato, int livello, int prontaDa)
        {
            Id = id;
            Ramo = ramo;
            Di = di;
            Isolato = isolato;
            Livello = livello;
            ProntaDa = prontaDa;
        }

        public int Id { get; }

        public Ramo Ramo { get; }

        /// <summary>Di chi e'; null: indipendente.</summary>
        public IdFazione? Di { get; internal set; }

        public bool Indipendente => Di == null;

        public int Isolato { get; }

        /// <summary>Il livello piu' alto, anche in cantiere (1, 2 o 3).</summary>
        public int Livello { get; internal set; }

        /// <summary>Il livello che funziona mentre si ingrandisce (0: nessuno, la prima apertura).</summary>
        public int LivelloPrima { get; internal set; }

        /// <summary>La settimana da cui <see cref="Livello"/> funziona.</summary>
        public int ProntaDa { get; internal set; }

        /// <summary>Il livello che funziona in quella settimana (0: ancora in cantiere).</summary>
        public int LivelloPronto(int settimana) => settimana >= ProntaDa ? Livello : LivelloPrima;

        public bool Pronta(int settimana) => LivelloPronto(settimana) > 0;

        public bool InCantiere(int settimana) => settimana < ProntaDa;

        /// <summary>Da quante settimane funziona il livello di adesso (0 se e' in cantiere).</summary>
        public int SettimaneAperta(int settimana) => settimana >= ProntaDa ? settimana - ProntaDa : 0;

        /// <summary>La prima casella occupata (-1: nessuna, bancarella e bottega).</summary>
        public int Casella { get; internal set; } = -1;

        /// <summary>Quante caselle occupa (anche il cantiere del livello nuovo).</summary>
        public int Larghezza { get; internal set; }

        /// <summary>Il gestore di un negozio indipendente (resta se lo compri); -1 nessuno.</summary>
        public int Gestore { get; internal set; } = -1;

        /// <summary>Quanto e' costato l'ultimo livello (per vendere a meta').</summary>
        public int CostoUltimoLivello { get; internal set; }

        public IReadOnlyList<int> Dipendenti => _dipendenti;

        public IReadOnlyList<int> Clienti => _clienti;

        /// <summary>1f: segnata come copertura.</summary>
        public bool Copertura { get; internal set; }

        /// <summary>1f: chiusa fino a questa settimana compresa dopo una retata o una denuncia (0: mai).</summary>
        public int ChiusaFinoA { get; internal set; }

        /// <summary>1e: in sciopero: resa zero e i dipendenti non contano, finche' chi la tiene decide.</summary>
        public bool InSciopero { get; internal set; }

        /// <summary>1e: chiusa per ascoltare i dipendenti fino a questa settimana compresa.</summary>
        public int AscoltoFinoA { get; internal set; }

        /// <summary>1e: dopo uno sciopero risolto, niente sciopero nuovo fino a questa settimana compresa.</summary>
        public int TreguaFinoA { get; internal set; }

        /// <summary>1d: settimane di fila soffocata da un supermercato con la qualita' bassa (solo indipendenti).</summary>
        public int SettimaneSoffocata { get; internal set; }

        /// <summary>Fermento 4: bruciata, resta chiusa finche' non si ripara.</summary>
        public bool Incendiata { get; internal set; }

        /// <summary>Rivale vivo 2.1: sabotata, resta chiusa finche' non si ripara.</summary>
        public bool Sabotata { get; internal set; }

        /// <summary>T62: un negozio di partenza chiuso dalla crisi: si riapre con Riparare.</summary>
        public bool ChiusaPerLaCrisi { get; internal set; }

        /// <summary>Bruciata o sabotata (T62: o chiusa dalla crisi): fuori uso finche' non si ripara.</summary>
        public bool DaRiparare => Incendiata || Sabotata || ChiusaPerLaCrisi;

        /// <summary>Fermento 4: senza luce (blackout) fino a questa settimana compresa.</summary>
        public int SpentaFinoA { get; internal set; }

        /// <summary>Fermento 4: il supermercato con l'accordo con i negozianti: rende un quarto in meno, non soffoca.</summary>
        public bool Accordo { get; internal set; }

        /// <summary>Chiusa in quella settimana (copertura scoperta, ascolto; fermento 4: incendio, blackout): non rende.</summary>
        public bool Chiusa(int settimana) =>
            settimana <= ChiusaFinoA || settimana <= AscoltoFinoA || Incendiata || Sabotata || ChiusaPerLaCrisi || settimana <= SpentaFinoA;

        internal void Assume(int abitante) => _dipendenti.Add(abitante);

        internal bool Licenzia(int abitante) => _dipendenti.Remove(abitante);

        internal void AggiungiCliente(int abitante) => _clienti.Add(abitante);

        internal bool TogliCliente(int abitante) => _clienti.Remove(abitante);

        internal Attivita Copia()
        {
            var copia = new Attivita(Id, Ramo, Di, Isolato, Livello, ProntaDa)
            {
                LivelloPrima = LivelloPrima,
                Casella = Casella,
                Larghezza = Larghezza,
                Gestore = Gestore,
                CostoUltimoLivello = CostoUltimoLivello,
                Copertura = Copertura,
                ChiusaFinoA = ChiusaFinoA,
                InSciopero = InSciopero,
                AscoltoFinoA = AscoltoFinoA,
                TreguaFinoA = TreguaFinoA,
                SettimaneSoffocata = SettimaneSoffocata,
                Incendiata = Incendiata,
                Sabotata = Sabotata,
                ChiusaPerLaCrisi = ChiusaPerLaCrisi,
                SpentaFinoA = SpentaFinoA,
                Accordo = Accordo
            };
            copia._dipendenti.AddRange(_dipendenti);
            copia._clienti.AddRange(_clienti);
            return copia;
        }
    }

    /// <summary>Fermento 1c: che lavoro ha una persona per una fazione.</summary>
    public enum Impiego
    {
        Nessuno,
        Dipendente,
        Cliente
    }

    /// <summary>Fermento 1g: da chi viene il prestito.</summary>
    public enum TipoPrestito
    {
        Banca,
        Strozzino
    }

    /// <summary>Fermento 1g: un prestito in corso. [inventata per il gioco]</summary>
    public sealed class Prestito
    {
        internal Prestito(TipoPrestito tipo, IdFazione di, int rate, int rata, int preso)
        {
            Tipo = tipo;
            Di = di;
            RateRestanti = rate;
            Rata = rata;
            PresoIn = preso;
        }

        public TipoPrestito Tipo { get; }

        public IdFazione Di { get; }

        public int RateRestanti { get; internal set; }

        /// <summary>La rata di adesso (lo strozzino la alza a ogni rata saltata).</summary>
        public int Rata { get; internal set; }

        public int RateSaltate { get; internal set; }

        public int PresoIn { get; }

        internal Prestito Copia() => new Prestito(Tipo, Di, RateRestanti, Rata, PresoIn) { RateSaltate = RateSaltate };
    }
}
