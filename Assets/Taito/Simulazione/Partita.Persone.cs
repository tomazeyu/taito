using System;

namespace Taito.Simulazione
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 3: le persone. 3a i caratteri, sorteggiati con un generatore loro ricavato dal
    /// seme (gli altri sorteggi non cambiano); i fattori qui sotto valgono 1 per chi non ha carattere. 3c gli incerti:
    /// solo quello che vede il giocatore, le regole usano il valore vero. [inventata per il gioco]
    /// </summary>
    public sealed partial class Partita
    {
        private const int SemeDeiCaratteri = 0x6A1C3E59;

        /// <summary>3a: un carattere a ogni abitante, in ordine di id: il 28% nessuno, gli altri sei alla pari.</summary>
        private void PreparaICaratteri()
        {
            if (!Parametri.CaratteriPossibili) return;
            var rng = new Rng(Impostazioni.Seme ^ SemeDeiCaratteri);
            int senza = Parametri.PercentualeSenzaCarattere;
            int tipi = Enum.GetValues(typeof(Carattere)).Length - 1;
            foreach (Abitante a in Quartiere.Abitanti)
            {
                int tiro = rng.ProssimoIntero(100);
                a.Carattere = tiro < senza ? Carattere.Nessuno : (Carattere)(1 + (tiro - senza) * tipi / (100 - senza));
            }
        }

        /// <summary>3a: quanto vale una conversazione (Parlare, il collaboratore che convince).</summary>
        internal double FattoreParlare(Abitante a)
        {
            ParametriSimulazione p = Parametri;
            switch (a.Carattere)
            {
                case Carattere.Ambizioso: return p.ParlareAmbizioso;
                case Carattere.Brontolone: return p.ParlareBrontolone;
                case Carattere.Orgoglioso: return p.ParlareOrgoglioso;
                case Carattere.Festaiolo: return p.ParlareFestaiolo;
                case Carattere.Riservato: return p.ParlareRiservato;
                default: return 1;
            }
        }

        /// <summary>3a: assemblee, feste e volantini.</summary>
        internal double FattoreRiunioni(Abitante a) =>
            a.Carattere == Carattere.Festaiolo ? Parametri.RiunioniFestaiolo
            : a.Carattere == Carattere.Riservato ? Parametri.RiunioniRiservato
            : 1;

        /// <summary>3a: aiutare e favori fatti proprio a lei.</summary>
        internal double FattoreAiuto(Abitante a) => a.Carattere == Carattere.Orgoglioso ? Parametri.AiutoOrgoglioso : 1;

        /// <summary>3a: quello che arriva a lei da un aiuto o da un'intimidazione a un suo conoscente.</summary>
        internal double FattoreConoscente(Abitante a) => a.Carattere == Carattere.Altruista ? Parametri.AltruistaConoscenti : 1;

        /// <summary>3a: merito e richieste, esaudite o ignorate.</summary>
        internal double FattoreBrontolone(Abitante a) => a.Carattere == Carattere.Brontolone ? Parametri.Brontolone : 1;

        /// <summary>3a: quanto rende un collaboratore.</summary>
        internal double FattoreCollaboratore(Abitante collaboratore) =>
            collaboratore.Carattere == Carattere.Ambizioso ? Parametri.CollaboratoreAmbizioso : 1;

        // --- 3c: gli incerti ---

        /// <summary>
        /// 3c: l'opzione del menu. Spenta, il giocatore vede tutto. Solo quello che vede il giocatore: non cambia le regole.
        /// </summary>
        public bool IncertiNascosti { get; set; } = true;

        /// <summary>3c: la posizione come la vede il giocatore: un incerto appare piegato al rivale.</summary>
        public Posizione PosizioneVista(Abitante a) => Incerto(a) ? Posizione.Piegata(IdFazione.Rivale) : PosizioneDi(a);

        /// <summary>
        /// 3c: per il giocatore, il sostegno verso di lui di questa persona e' incerto: teme il rivale almeno 50 e da 4
        /// settimane non le ha parlato ne' l'ha aiutata. Solo quello che vede il giocatore.
        /// </summary>
        public bool Incerto(Abitante a)
        {
            ParametriSimulazione p = Parametri;
            if (!p.IncertiPossibili || !IncertiNascosti || !Fazione(IdFazione.Rivale).InScena) return false;
            if (a.Paura(IdFazione.Rivale) < p.SogliaPauraIncerto) return false;
            int da = SettimanaInCorso - p.SettimaneVistoDaVicino;
            for (int i = _azioni.Count - 1; i >= 0; i--)
            {
                AzioneFatta f = _azioni[i];
                if (f.Settimana <= da) break;
                if (f.Fatta && f.Azione.Chi == IdFazione.Giocatore && f.Azione.Bersaglio == a.Id
                    && (f.Azione.Tipo == TipoAzione.Parlare || f.Azione.Tipo == TipoAzione.Aiutare)) return false;
            }

            return true;
        }

        /// <summary>
        /// 3c: l'intervallo largo 30 che contiene il sostegno vero senza essere centrato su di esso. Lo spostamento dipende
        /// dal seme, dalla persona e dalla settimana: non cambia a ogni sguardo, e non si ricava il valore vero da una
        /// settimana all'altra. Tra 0 e 100.
        /// </summary>
        public (int Da, int A) IntervalloIncerto(Abitante a)
        {
            int largo = Parametri.LarghezzaIncerto;
            int vero = (int)Math.Round(a.Sostegno(IdFazione.Giocatore));
            uint h = unchecked((uint)(Impostazioni.Seme * 73856093) ^ (uint)(a.Id * 19349663) ^ (uint)(SettimanaInCorso * 83492791) ^ 0x9E3779B9u);
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            int sotto = 3 + (int)(h % (uint)(largo - 5)); // da 3 a largo - 3
            if (sotto == largo / 2) sotto++; // mai centrato
            int da = vero - sotto;
            if (da < 0) da = 0;
            if (da + largo > 100) da = 100 - largo;
            return (da, da + largo);
        }
    }
}
