using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Una partita nel quartiere. Non conosce il tempo reale: avanza di una settimana
    /// solo quando si chiama <see cref="AvanzaScatto"/>; tra uno scatto e l'altro si fanno le azioni.
    /// </summary>
    public sealed partial class Partita
    {
        private readonly Fazione[] _fazioni;

        /// <summary>L'unica fonte di caso: generazione, A6, scontri, eventi.</summary>
        private readonly IRng _rng;

        private readonly List<Assemblea> _assemblee = new List<Assemblea>();
        private readonly List<AzioneFatta> _azioni = new List<AzioneFatta>();
        private readonly List<Voce> _voci = new List<Voce>();
        private readonly List<VoceArrivata> _vociDelParco = new List<VoceArrivata>();

        /// <summary>V48: il rivale deve ancora fare il suo turno di questa settimana.</summary>
        private bool _turnoDelRivale;

        /// <summary>Dove finiscono le variazioni dell'azione o della scelta in corso.</summary>
        private List<Variazione> _raccolta;

        public Partita(ImpostazioniPartita impostazioni, ParametriSimulazione parametri = null)
        {
            Impostazioni = impostazioni ?? throw new ArgumentNullException(nameof(impostazioni));
            Parametri = parametri ?? new ParametriSimulazione();
            _rng = new Rng(impostazioni.Seme);

            // Estratto sempre, cosi' la mappa di un seme e' la stessa con ogni rivale.
            bool bandaACaso = _rng.ProssimoIntero(2) == 0;
            Rivale = ScegliIlRivale(impostazioni, Parametri, bandaACaso); // rivale vivo 5: anche l'imprenditore

            // T62: il tipo di quartiere, con un generatore suo che fa sempre la stessa estrazione.
            var rngQuartiere = new Rng(impostazioni.Seme ^ SemeDelQuartiere);
            TipoDiQuartiere = ScegliIlQuartiere(impostazioni, rngQuartiere);
            Quartiere = GeneratoreQuartiere.Genera(Parametri, _rng, TipoDiQuartiere);
            GeneratoreQuartiere.Ambienti(Quartiere, Parametri, impostazioni.Seme);
            TipoDiPartenza = ScegliLaPartenza(impostazioni); // T63, con un generatore suo
            _fazioni = GeneratoreQuartiere.Schiera(Quartiere, Rivale, Parametri, _rng, TipoDiPartenza);
            PreparaICaratteri(); // fermento 3a, con un generatore suo
            PreparaLaParte2(); // prima della qualita': l'ambiente guarda le luci
            PreparaLaQualita();
            PreparaINegozi();
            PreparaIlQuartiere(rngQuartiere); // T62: rete del diviso, macerie e negozio chiuso dell'in crisi
            PreparaLImprenditore(); // rivale vivo 5: la sua bancarella
            PreparaLaPartenza(); // T63: la bancarella del negoziante, gli uomini di chi viene dalla strada
            PreparaLaParte4();
            Cause = new RegistroCause(Quartiere.Abitanti.Count);
            _prossimoEvento = TraEstremi(Parametri.PrimoEventoMinimo, Parametri.PrimoEventoMassimo);
            Fazione(IdFazione.Rivale).Tempo = impostazioni.TempoRivale;
            ScegliIlTemperamento(); // rivale vivo 1b, con un generatore suo
            PreparaLAscolto(); // rivale vivo 3, con un generatore suo
            PreparaLaTrattativa(); // rivale vivo 4, con un generatore suo
            Comportamento = new ComportamentoRivale();
        }

        /// <summary>Situazione costruita a mano, per i test: senza eventi a caso (la retata resta) e senza rivale che agisce.</summary>
        internal Partita(ImpostazioniPartita impostazioni, ParametriSimulazione parametri, Quartiere quartiere, Fazione[] fazioni)
        {
            Impostazioni = impostazioni;
            Parametri = parametri;
            Rivale = impostazioni.Rivale;
            TipoDiQuartiere = impostazioni.Quartiere == TipoQuartiere.ACaso ? TipoQuartiere.Misto : impostazioni.Quartiere;
            TipoDiPartenza = impostazioni.Partenza == TipoPartenza.ACaso ? TipoPartenza.Attivista : impostazioni.Partenza;
            Quartiere = quartiere;
            _fazioni = fazioni;
            _rng = new Rng(impostazioni.Seme);
            Cause = new RegistroCause(quartiere.Abitanti.Count);
            _prossimoEvento = int.MaxValue;
            PreparaLaParte2(); // prima della qualita': l'ambiente guarda le luci
            PreparaLaQualita();
            _rngNegozi = new Rng(impostazioni.Seme ^ SemeDeiNegozi);
            PreparaLaParte4();
            PreparaLAscolto();
            PreparaLaTrattativa();
        }

        public ImpostazioniPartita Impostazioni { get; }

        public ParametriSimulazione Parametri { get; }

        /// <summary>Rivale in campo: mai ACaso.</summary>
        public TipoRivale Rivale { get; }

        public Quartiere Quartiere { get; }

        public RegistroCause Cause { get; }

        /// <summary>Settimane (scatti) gia' giocate.</summary>
        public int Settimana { get; private set; }

        /// <summary>La settimana che si sta giocando: azioni e scatto che la chiude la registrano cosi' (V21).</summary>
        public int SettimanaInCorso => Settimana + 1;

        public EsitoPartita Esito { get; private set; }

        /// <summary>Fazioni in ordine di id.</summary>
        public IReadOnlyList<Fazione> Fazioni => _fazioni;

        /// <summary>Assemblee fatte, dalla piu' vecchia.</summary>
        public IReadOnlyList<Assemblea> Assemblee => _assemblee;

        /// <summary>Tutte le azioni chieste a <see cref="Esegui"/>, fatte o rifiutate, dalla piu' vecchia.</summary>
        public IReadOnlyList<AzioneFatta> Azioni => _azioni;

        /// <summary>§4.1, V49: le voci sul rivale, dalla piu' vecchia.</summary>
        public IReadOnlyList<Voce> Voci => _voci;

        /// <summary>
        /// La voce del parco arrivata a ogni scatto, dalla prima settimana: una per settimana, isolato raggiunto e fazione (T34).
        /// </summary>
        public IReadOnlyList<VoceArrivata> VociDelParco => _vociDelParco;

        /// <summary>Chi decide le mosse del rivale (V48); null: il rivale non agisce da solo.</summary>
        internal IComportamentoRivale Comportamento { get; set; }

        internal void Annuncia(Voce voce) => _voci.Add(voce);

        public Fazione Fazione(IdFazione id) => _fazioni[(int)id];

        /// <summary>Da che parte sta l'abitante in questo momento (§1.4).</summary>
        public Posizione PosizioneDi(Abitante abitante) =>
            Posizione.Calcola(abitante, _fazioni, Parametri, RivaleCheConvince);

        /// <summary>Segue la fazione con sostegno almeno 85 (§1.4).</summary>
        public bool EMilitante(Abitante abitante, IdFazione fazione) =>
            PosizioneDi(abitante).Segue(fazione) && abitante.Sostegno(fazione) >= Parametri.SogliaMilitante;

        public int IsolatiTenuti(IdFazione fazione)
        {
            int tenuti = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == fazione) tenuti++;
            return tenuti;
        }

        /// <summary>Uomini della fazione, assegnati e no.</summary>
        public int UominiTotali(IdFazione fazione)
        {
            int uomini = Fazione(fazione).UominiNonAssegnati;
            foreach (Isolato isolato in Quartiere.Isolati)
                uomini += isolato.Uomini(fazione);
            return uomini;
        }

        /// <summary>Pallini di notorieta', arrotondati per eccesso (§3.1.1).</summary>
        public int PalliniNotorieta(IdFazione fazione)
        {
            int conoscono = 0;
            foreach (Abitante abitante in Quartiere.Abitanti)
                if (abitante.Conosce(fazione)) conoscono++;

            int totale = Quartiere.Abitanti.Count;
            return (conoscono * Parametri.PalliniNotorieta + totale - 1) / totale;
        }

        /// <summary>
        /// Unico modo di cambiare sostegno, paura o rancore durante la partita: ogni variazione
        /// finisce nel registro con la sua causa. Restituisce la variazione vera, dopo i limiti 0-100.
        /// </summary>
        private double Varia(Abitante abitante, IdFazione fazione, Grandezza grandezza, double quantita, Causa causa, int? idOrigine = null)
        {
            double prima = abitante.Valore(grandezza, fazione);

            // Parte 3: il limite del sostegno (quota alta, richiesta ignorata) vale per ogni fonte di aumento.
            if (grandezza == Grandezza.Sostegno && quantita > 0)
            {
                double? limite = LimiteSostegno(abitante.Isolato, fazione);
                if (limite.HasValue) quantita = Math.Min(quantita, Math.Max(0, limite.Value - prima));
            }

            abitante.Imposta(grandezza, fazione, prima + quantita);
            double variazione = abitante.Valore(grandezza, fazione) - prima;

            if (variazione != 0)
            {
                var riga = new Variazione(SettimanaInCorso, abitante.Id, fazione, grandezza, causa, variazione, idOrigine);
                Cause.Aggiungi(riga);
                _raccolta?.Add(riga);
            }

            return variazione;
        }

        /// <summary>Aumento di sostegno con le idee in concorrenza tra due attivisti (§4.3, V24).</summary>
        private double AumentaSostegno(Abitante abitante, IdFazione fazione, double quantita, Causa causa, int? idOrigine = null)
        {
            double aumento = Varia(abitante, fazione, Grandezza.Sostegno, quantita, causa, idOrigine);
            if (aumento > 0 && RivaleCheConvince)
                Varia(abitante, Altra(fazione), Grandezza.Sostegno, -aumento * Parametri.QuotaIdeeInConcorrenza, Causa.IdeeInConcorrenza);
            return aumento;
        }

        /// <summary>
        /// Aumento di sostegno da un'azione o da una scelta di un evento. Di solito come <see cref="AumentaSostegno"/>;
        /// con T36, tra due attivisti, l'altro perde la sua quota della spinta anche se l'aumento vero e' minore
        /// (per esempio a 100). Contagio, merito e voce del parco non passano da qui.
        /// </summary>
        private double Spinge(Abitante abitante, IdFazione fazione, double spinta, Causa causa, int? idOrigine = null)
        {
            if (!SpintaPiena) return AumentaSostegno(abitante, fazione, spinta, causa, idOrigine);
            double aumento = Varia(abitante, fazione, Grandezza.Sostegno, spinta, causa, idOrigine);
            if (spinta > 0)
                Varia(abitante, Altra(fazione), Grandezza.Sostegno, -spinta * Parametri.QuotaIdeeInConcorrenza, Causa.IdeeInConcorrenza);
            return aumento;
        }

        /// <summary>T36: vale solo tra due attivisti.</summary>
        internal bool SpintaPiena =>
            RivaleCheConvince && Parametri.SiSegueChiConvinceDiPiu;

        /// <summary>Aumento di sostegno che nasce dal convincere: lo frena la testardaggine (V23).</summary>
        private double Convince(Abitante abitante, IdFazione fazione, double quantita, Causa causa, int? idOrigine = null) =>
            Spinge(abitante, fazione, quantita * FattoreTestardaggine(abitante), causa, idOrigine);

        /// <summary>V10, V23: quanto dell'aumento resta dopo la testardaggine.</summary>
        internal double FattoreTestardaggine(Abitante abitante) =>
            1 - Parametri.PesoTestardaggine * abitante.Testardaggine / 100.0;

        private void AggiungiSospetto(Fazione fazione, double quantita) =>
            fazione.Sospetto = Math.Max(0, Math.Min(100, fazione.Sospetto + quantita));

        /// <summary>
        /// §3.1.1: le azioni violente producono piu' sospetto se la fazione e' conosciuta. Parte 3: con la polizia aperta
        /// nell'isolato, come con un pallino in piu'.
        /// </summary>
        private double MoltiplicatoreNotorieta(IdFazione fazione, int isolato) =>
            1 + (double)(PalliniNotorieta(fazione) + PalliniInPiu(isolato, fazione)) / Parametri.PalliniNotorieta;

        /// <summary>V41: il giocatore e' arrestato appena un'azione o una scelta porta il sospetto a 100; il rivale anche (V52).</summary>
        private void ControllaArresto()
        {
            if (Esito == EsitoPartita.InCorso && Fazione(IdFazione.Giocatore).Sospetto >= Parametri.SospettoArresto)
                Esito = EsitoPartita.Arrestato;
            ControllaArrestoDelRivale();
        }

        /// <summary>V52: perde meta' degli uomini (per eccesso, come in V15), il sospetto torna a 0, per un po' solo la priorita' 5.</summary>
        private void ControllaArrestoDelRivale()
        {
            Fazione rivale = Fazione(IdFazione.Rivale);
            if (!rivale.InScena || rivale.Sospetto < Parametri.SospettoArresto) return;

            int perde = (UominiTotali(rivale.Id) + 1) / 2;
            for (int i = 0; i < perde; i++) PerdeUnUomo(rivale);
            rivale.Sospetto = 0;
            rivale.ArrestatoFinoA = SettimanaInCorso + Parametri.SettimaneArresto - 1;
            rivale.Arresti++;
        }

        /// <summary>
        /// V48: il rivale agisce all'inizio della settimana, dopo lo scatto e dopo la scelta dell'evento.
        /// V60: se ha chiesto un'assemblea in un tuo isolato, l'evento si apre alla fine del suo turno.
        /// </summary>
        private void TurnoDelRivale()
        {
            _turnoDelRivale = false;
            if (Esito != EsitoPartita.InCorso || !Fazione(IdFazione.Rivale).InScena) return;
            Comportamento?.Agisci(this);
            if (Esito == EsitoPartita.InCorso && _assembleaDelRivale.HasValue)
                Apri(TipoEvento.AssembleaDelRivale);
        }

        private int TraEstremi(int minimo, int massimo) => minimo + _rng.ProssimoIntero(massimo - minimo + 1);

        private static IdFazione Altra(IdFazione fazione) =>
            fazione == IdFazione.Giocatore ? IdFazione.Rivale : IdFazione.Giocatore;
    }
}
