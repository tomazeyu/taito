using System;

namespace Taito.Simulazione
{
    /// <summary>Un abitante: tratti fissi e stato verso ogni fazione (§1.3).</summary>
    public sealed class Abitante
    {
        // Indici: [grandezza, fazione].
        private readonly double[,] _stato = new double[3, 2];
        private readonly bool[] _conosce = new bool[2];
        private readonly int[] _parlatoInSettimana = new int[2];

        internal Abitante(int id, int isolato, int socievolezza, int testardaggine, int prudenza)
        {
            Id = id;
            Isolato = isolato;
            Socievolezza = socievolezza;
            Testardaggine = testardaggine;
            Prudenza = prudenza;
        }

        public int Id { get; }

        public int Isolato { get; }

        public int Socievolezza { get; }

        public int Testardaggine { get; }

        /// <summary>E' anche la soglia di rivolta (§5.2).</summary>
        public int Prudenza { get; }

        public double Sostegno(IdFazione fazione) => Valore(Grandezza.Sostegno, fazione);

        public double Paura(IdFazione fazione) => Valore(Grandezza.Paura, fazione);

        public double Rancore(IdFazione fazione) => Valore(Grandezza.Rancore, fazione);

        public double Valore(Grandezza grandezza, IdFazione fazione) => _stato[(int)grandezza, (int)fazione];

        /// <summary>Se conosce la fazione (§3.1.1). Non si torna indietro.</summary>
        public bool Conosce(IdFazione fazione) => _conosce[(int)fazione];

        internal void Incontra(IdFazione fazione) => _conosce[(int)fazione] = true;

        /// <summary>A1: la fazione gli ha gia' parlato in quella settimana.</summary>
        public bool HaParlatoCon(IdFazione fazione, int settimana) => _parlatoInSettimana[(int)fazione] == settimana;

        internal void Parla(IdFazione fazione, int settimana) => _parlatoInSettimana[(int)fazione] = settimana;

        /// <summary>T61: l'ultima settimana in cui la fazione gli ha parlato (0: mai).</summary>
        public int SettimanaParlato(IdFazione fazione) => _parlatoInSettimana[(int)fazione];

        /// <summary>Fermento 3a: il carattere, al massimo uno (Nessuno per il 28%).</summary>
        public Carattere Carattere { get; internal set; }

        // --- Fermento 1c: lavora per una fazione ---

        /// <summary>Dipendente o cliente di un'attivita' (Nessuno: niente).</summary>
        public Impiego Impiego { get; internal set; }

        /// <summary>Di chi e' l'attivita' dove lavora o compra.</summary>
        public IdFazione ImpiegoDi { get; internal set; }

        /// <summary>L'attivita' (id); -1 nessuna.</summary>
        public int ImpiegoIn { get; internal set; } = -1;

        /// <summary>1e: in sciopero, non conta.</summary>
        public bool InSciopero { get; internal set; }

        /// <summary>Per chi lavora adesso (dipendente o cliente, non in sciopero); null nessuno.</summary>
        public IdFazione? LavoraPer => Impiego != Impiego.Nessuno && !InSciopero ? ImpiegoDi : (IdFazione?)null;

        internal void Lascia()
        {
            Impiego = Impiego.Nessuno;
            ImpiegoIn = -1;
            InSciopero = false;
        }

        /// <summary>
        /// Valore di partenza, senza causa: solo per la generazione e per preparare i test.
        /// Durante la partita si passa sempre da Partita.Varia, che scrive nel registro.
        /// </summary>
        internal void Imposta(Grandezza grandezza, IdFazione fazione, double valore) =>
            _stato[(int)grandezza, (int)fazione] = Math.Max(0, Math.Min(100, valore));

        /// <summary>Una copia indipendente, per l'anteprima delle azioni (T29).</summary>
        internal Abitante Copia()
        {
            var copia = new Abitante(Id, Isolato, Socievolezza, Testardaggine, Prudenza);
            Array.Copy(_stato, copia._stato, _stato.Length);
            Array.Copy(_conosce, copia._conosce, _conosce.Length);
            Array.Copy(_parlatoInSettimana, copia._parlatoInSettimana, _parlatoInSettimana.Length);
            copia.Impiego = Impiego;
            copia.ImpiegoDi = ImpiegoDi;
            copia.ImpiegoIn = ImpiegoIn;
            copia.InSciopero = InSciopero;
            copia.Carattere = Carattere;
            return copia;
        }
    }
}
