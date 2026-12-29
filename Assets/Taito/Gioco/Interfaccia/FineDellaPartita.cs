using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>Fine partita: com'e' andata, come hai vinto (portavoce o padrone, §5.1) o perso, e "Nuova partita".</summary>
    public static class FineDellaPartita
    {
        public static void Ridisegna(VisualElement finestra, Avvio avvio, System.Action apriGrafici = null)
        {
            finestra.Clear();
            Partita p = avvio.Partita;
            bool finita = avvio.Fase == FaseGioco.Fine && p != null;
            Mostra(finestra, finita);
            if (!finita) return;

            bool vinta = Frasi.Vinta(p.Esito);
            finestra.EnableInClassList("fine-vinta", vinta);
            finestra.EnableInClassList("fine-con-storia", avvio.Storia != null);
            finestra.Add(Testo(p.QuartiereConquistato ? Frasi.TitoloConquista : vinta ? "Hai vinto" : "Hai perso", "titolo-grande"));
            if (p.QuartiereConquistato) finestra.Add(Testo(Frasi.LaCittaTiAspetta, "testo-evento", "citta-ti-aspetta")); // T71
            finestra.Add(Testo(Frasi.Esito(p), "testo-evento"));
            finestra.Add(Testo(Frasi.ChiEri(p), "piccolo")); // T63
            finestra.Add(Testo(Frasi.ComeEFinita(p), "piccolo"));
            finestra.Add(Testo(Frasi.Bilancio(p), "piccolo"));
            // Rivale vivo 6: dove sono andati i crediti, tuoi e suoi.
            finestra.Add(Testo(Frasi.RigaDelleSpese(p, IdFazione.Giocatore) + " " + Frasi.RigaDelleSpese(p, IdFazione.Rivale), "piccolo"));
            Storia(finestra, p, avvio.Storia);
            finestra.Add(Testo($"{Frasi.SettimanaFinale(p)} · "
                               + $"{Frasi.NomeRivale(p.Rivale)} · seme {p.Impostazioni.Seme}", "piccolo", "attenuato"));
            VisualElement piede = Blocco("riga", "riga-centrata", "piede-fine"); // T59: stessa altezza e linea, 8 pixel tra i due
            if (apriGrafici != null && avvio.Storia != null) piede.Add(Pulsante(Frasi.PulsanteGrafici, apriGrafici, "scelta-menu")); // fermento 6c
            piede.Add(Pulsante("Nuova partita", avvio.NuovaPartita, "principale"));
            finestra.Add(piede);
        }

        /// <summary>
        /// T27: il grafico degli isolati, al massimo 3 momenti decisivi e che cosa ha reso ogni azione che convince.
        /// Solo fatti della partita, dalla <see cref="StoriaDellaPartita"/>.
        /// </summary>
        private static void Storia(VisualElement finestra, Partita p, StoriaDellaPartita storia)
        {
            if (storia == null || storia.Settimane.Count == 0) return;
            PercheEFinita(finestra, p, storia); // T59: sopra il grafico
            var riga = new VisualElement();
            riga.AddToClassList("fine-storia");
            var grafico = new GraficoIsolati();
            grafico.Mostra(storia.Settimane, p.IsolatiDaTenere, "tu", Frasi.NomeBreveRivale(p.Rivale),
                Colori.Sostegno, Colori.RivaleSeguaci);
            riga.Add(grafico);

            var colonna = new VisualElement();
            colonna.AddToClassList("fine-momenti");
            colonna.Add(Testo("Momenti decisivi", "piccolo", "titoletto-fine"));
            var momenti = storia.MomentiDecisivi(p);
            if (momenti.Count == 0) colonna.Add(Testo("Nessun isolato e' passato di mano.", "piccolo", "attenuato"));
            foreach (PassaggioDiMano m in momenti)
                colonna.Add(Testo(Frasi.Momento(m, p.Rivale, p.Parametri.SettimanePerVittoria), "piccolo", "momento"));
            riga.Add(colonna);
            finestra.Add(riga);

            var rese = storia.Rese();
            finestra.Add(Testo("Che cosa ha reso: sostegno guadagnato per mezza giornata", "piccolo", "titoletto-fine"));
            if (rese.Count == 0)
            {
                // T31: serve soprattutto a chi perde; anche "niente" e' un fatto vero.
                finestra.Add(Testo(Frasi.NessunaResa, "piccolo", "attenuato"));
                return;
            }

            var elenco = new List<string>();
            foreach (Resa r in rese) elenco.Add(Frasi.Resa(r));
            finestra.Add(Testo(string.Join(" · ", elenco), "piccolo"));
        }

        /// <summary>T59: l'isolato che ha deciso la partita, con le tue azioni lì, e una mossa da ricordare (solo se e' un fatto).</summary>
        private static void PercheEFinita(VisualElement finestra, Partita p, StoriaDellaPartita storia)
        {
            if (storia.IsolatoDecisivo(p) is PassaggioDiMano decisivo)
                finestra.Add(Testo(Frasi.RigaIsolatoDecisivo(decisivo, StoriaDellaPartita.AzioniPrima(p, decisivo), p.Rivale), "piccolo", "perche-fine"));
            if (storia.MossaDaRicordare(p) is MossaPotuta mossa)
                finestra.Add(Testo(Frasi.RigaMossaDaRicordare(mossa, p.Rivale, Frasi.Vinta(p.Esito)), "piccolo", "perche-fine"));
        }
    }
}
