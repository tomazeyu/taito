using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La scheda dell'abitante: nome, isolato, posizione, tratti, sostegno-paura-rancore, azioni sulla persona
    /// e "perche' e' cambiata". Tutto si vede senza scorrere; scorre solo "perche' e' cambiata".
    /// </summary>
    public static class SchedaAbitante
    {
        public static void Ridisegna(VisualElement scheda, Partita p, int id, IReadOnlyList<string> nomi, Action<Azione> fai)
        {
            scheda.Clear();
            Abitante a = p.Quartiere.Abitanti[id];
            Posizione posizione = p.PosizioneDi(a);

            VisualElement fissa = Blocco("scheda-fissa");
            scheda.Add(fissa);
            fissa.Add(Testo(Frasi.Nome(nomi, id), "titolo"));

            VisualElement dove = Blocco("riga", "riga-centrata");
            dove.Add(Quadratino(Colori.DellaPedina(posizione), "quadratino-legenda"));
            dove.Add(Testo($"Isolato {a.Isolato} · {Frasi.Posizione(posizione, p.Rivale)}", "piccolo"));
            fissa.Add(dove);

            List<string> tratti = Frasi.Tratti(a, p.Parametri);
            if (tratti.Count > 0)
            {
                VisualElement etichette = Blocco("riga", "etichette");
                foreach (string tratto in tratti) etichette.Add(Testo(tratto, "etichetta"));
                fissa.Add(etichette);
            }

            fissa.Add(Tabella(a, p.Rivale));

            List<VoceAzione> voci = ElencoAzioni.PerAbitante(p, id);
            Gruppo(fissa, "ATTIVISTA", voci.Where(v => ElencoAzioni.DellAttivista(v.Tipo)), p, fai);
            Gruppo(fissa, "BANDA", voci.Where(v => !ElencoAzioni.DellAttivista(v.Tipo)), p, fai);

            scheda.Add(Testo("PERCHÉ È CAMBIATA", "sezione"));
            var cause = new ScrollView(ScrollViewMode.Vertical);
            cause.AddToClassList("cause");
            foreach (string riga in PercheECambiata.Testi(p, id)) cause.Add(Testo(riga, "piccolo", "riga-causa"));
            if (cause.childCount == 0) cause.Add(Testo(Frasi.NienteDiNuovo, "piccolo", "attenuato"));
            scheda.Add(cause);
        }

        /// <summary>Un gruppo con il suo titolo: possibili per intero, spente in forma compatta (<see cref="Elementi.Azioni"/>).</summary>
        internal static void Gruppo(VisualElement dove, string titolo, IEnumerable<VoceAzione> voci, Partita p, Action<Azione> fai)
        {
            dove.Add(Testo(titolo, "sezione"));
            Azioni(dove, voci, p, fai);
        }

        private static VisualElement Tabella(Abitante a, TipoRivale rivale)
        {
            VisualElement tabella = Blocco("tabella");
            VisualElement testa = Blocco("riga", "tabella-riga");
            testa.Add(Testo("", "tabella-voce"));
            testa.Add(Testo("verso di te", "tabella-testa"));
            testa.Add(Testo(rivale == TipoRivale.BandaDelMercato ? "verso la banda" : "verso l'attivista", "tabella-testa"));
            tabella.Add(testa);

            Riga(tabella, "Sostegno", a.Sostegno(IdFazione.Giocatore), a.Sostegno(IdFazione.Rivale));
            Riga(tabella, "Paura", a.Paura(IdFazione.Giocatore), a.Paura(IdFazione.Rivale));
            Riga(tabella, "Rancore", a.Rancore(IdFazione.Giocatore), a.Rancore(IdFazione.Rivale));
            return tabella;
        }

        private static void Riga(VisualElement tabella, string nome, double tu, double rivale)
        {
            VisualElement riga = Blocco("riga", "tabella-riga");
            riga.Add(Testo(nome, "tabella-voce"));
            riga.Add(Testo(((int)Math.Round(tu)).ToString(), "tabella-valore"));
            riga.Add(Testo(((int)Math.Round(rivale)).ToString(), "tabella-valore"));
            tabella.Add(riga);
        }
    }
}
