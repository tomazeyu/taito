using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Costruisce il quartiere e le posizioni di partenza dal seme (§1.1, §1.2, §4).</summary>
    internal static class GeneratoreQuartiere
    {
        /// <summary>V5: angoli opposti della griglia.</summary>
        internal const int IsolatoDiCasa = 0;
        internal const int IsolatoDelRivale = Rete.NumeroIsolati - 1;

        /// <summary>
        /// La mappa dipende solo dal seme, non dal tipo di rivale. T62: il tipo di quartiere cambia solo gli estremi di
        /// coesione e ricchezza, con le stesse estrazioni.
        /// </summary>
        internal static Quartiere Genera(ParametriSimulazione p, IRng rng, TipoQuartiere tipo = TipoQuartiere.Misto)
        {
            (int coesioneMin, int coesioneMax, int ricchezzaMin, int ricchezzaMax) = Partita.Estremi(p, tipo);
            var isolati = new Isolato[Rete.NumeroIsolati];
            var abitanti = new List<Abitante>();
            var isolatoDi = new List<int>();

            for (int b = 0; b < isolati.Length; b++)
            {
                int coesione = TraEstremi(coesioneMin, coesioneMax, rng);
                int ricchezza = TraEstremi(ricchezzaMin, ricchezzaMax, rng);
                var residenti = new Abitante[TraEstremi(p.AbitantiMinimi, p.AbitantiMassimi, rng)];
                for (int i = 0; i < residenti.Length; i++)
                {
                    int socievolezza = Tratto(p, rng);
                    int testardaggine = Tratto(p, rng);
                    int prudenza = Tratto(p, rng);
                    residenti[i] = new Abitante(abitanti.Count, b, socievolezza, testardaggine, prudenza);
                    abitanti.Add(residenti[i]);
                    isolatoDi.Add(b);
                }

                isolati[b] = new Isolato(b, coesione, ricchezza, residenti);
            }

            Rete rete = Rete.Griglia(isolatoDi.ToArray(), p, rng);
            return new Quartiere(isolati, abitanti.ToArray(), rete);
        }

        /// <summary>Quartiere vivo: le due serie di numeri a caso non si toccano.</summary>
        private const int SemeDellAmbiente = 0x5A1D7E3B;

        /// <summary>
        /// Quartiere vivo: l'ambiente iniziale di ogni isolato, in ordine di id, con un generatore a parte ricavato dal seme.
        /// Il generatore della partita non si muove: mappa, abitanti e tiri restano quelli di prima.
        /// </summary>
        internal static void Ambienti(Quartiere quartiere, ParametriSimulazione p, int seme)
        {
            var rng = new Rng(seme ^ SemeDellAmbiente);
            foreach (Isolato isolato in quartiere.Isolati)
            {
                isolato.AmbienteIniziale = TraEstremi(p.AmbienteMinimo, p.AmbienteMassimo, rng);
                isolato.Ambiente = isolato.AmbienteIniziale;
            }
        }

        /// <summary>Mette in campo le due fazioni (§4.2, §4.3).</summary>
        /// <remarks>T63: la partenza cambia i tuoi seguaci e i crediti; le estrazioni sono le stesse.</remarks>
        internal static Fazione[] Schiera(Quartiere quartiere, TipoRivale rivale, ParametriSimulazione p, IRng rng,
            TipoPartenza partenza = TipoPartenza.Attivista)
        {
            var giocatore = new Fazione(IdFazione.Giocatore, IsolatoDiCasa)
            {
                Tempo = p.TempoSettimanale,
                Denaro = Partita.DenaroDiPartenza(p, partenza)
            };
            PartenzaAttivista(quartiere.Isolati[IsolatoDiCasa], giocatore.Id, Partita.SeguaciDiPartenza(p, partenza), p, rng);

            bool banda = rivale == TipoRivale.BandaDelMercato;
            var avversario = new Fazione(IdFazione.Rivale, IsolatoDelRivale)
            {
                Tempo = p.TempoSettimanale,
                Denaro = banda ? p.DenaroInizialeBanda
                    : p.DenaroInizialeAttivista + (rivale == TipoRivale.Imprenditore ? p.DenaroInPiuImprenditore : 0) // rivale vivo 5
            };
            if (banda)
                PartenzaBanda(quartiere.Isolati[IsolatoDelRivale], avversario.Id, p);
            else
                PartenzaAttivista(quartiere.Isolati[IsolatoDelRivale], avversario.Id, p.SeguaciInizialiAttivistaRivale, p, rng);

            return new[] { giocatore, avversario };
        }

        /// <summary>V6, V7, V9: i seguaci sono contigui sull'anello dell'isolato, quindi si conoscono.</summary>
        private static void PartenzaAttivista(Isolato isolato, IdFazione fazione, int seguaci, ParametriSimulazione p, IRng rng)
        {
            int n = isolato.Abitanti.Count;
            foreach (Abitante abitante in isolato.Abitanti)
            {
                abitante.Incontra(fazione);
                abitante.Imposta(Grandezza.Sostegno, fazione, TraEstremi(0, p.SostegnoInizialeMassimo, rng));
            }

            int primo = rng.ProssimoIntero(n);
            for (int i = 0; i < seguaci; i++)
                isolato.Abitanti[(primo + i) % n].Imposta(Grandezza.Sostegno, fazione, p.SostegnoSeguaciIniziali);
        }

        /// <summary>V8, V9: i piu' prudenti si piegano; uomini sul posto e pizzo attivo.</summary>
        private static void PartenzaBanda(Isolato isolato, IdFazione fazione, ParametriSimulazione p)
        {
            var perPrudenza = new List<Abitante>(isolato.Abitanti);
            perPrudenza.Sort((a, b) => a.Prudenza != b.Prudenza ? b.Prudenza.CompareTo(a.Prudenza) : a.Id.CompareTo(b.Id));

            int piegati = (perPrudenza.Count * p.PercentualePiegatiMercato + 99) / 100;
            for (int i = 0; i < perPrudenza.Count; i++)
            {
                perPrudenza[i].Incontra(fazione);
                perPrudenza[i].Imposta(Grandezza.Paura, fazione, i < piegati ? p.PauraPiegatiMercato : p.PauraAltriMercato);
            }

            isolato.ImpostaUomini(fazione, p.UominiInizialiBanda);
            isolato.PassaA(fazione);
            isolato.PizzoAttivo = true;

            // Quartiere vivo: nel mercato il pizzo c'e' dall'inizio, quindi la ricchezza iniziale e' gia' quella con il pizzo.
            if (p.PizzoImpoverisce) isolato.RicchezzaSenzaPizzo = Math.Min(100, isolato.Ricchezza + p.CaloRicchezzaPizzo);
        }

        /// <summary>V1: media di due numeri a caso, senza logaritmi ne' coseni che cambiano da una macchina all'altra.</summary>
        private static int Tratto(ParametriSimulazione p, IRng rng)
        {
            int media = (rng.ProssimoIntero(101) + rng.ProssimoIntero(101)) / 2;
            return Math.Max(p.TrattoMinimo, Math.Min(p.TrattoMassimo, media));
        }

        private static int TraEstremi(int minimo, int massimo, IRng rng) => minimo + rng.ProssimoIntero(massimo - minimo + 1);
    }
}
