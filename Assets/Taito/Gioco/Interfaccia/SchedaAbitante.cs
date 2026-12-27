using System;
using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La scheda dell'abitante (T19, piu' corta): nome, isolato e posizione, tratti, barrette con la tacca della soglia
    /// verso te e verso il rivale, "Fai subito" con le azioni possibili su questa persona, "Non ora", "Perche' e' cambiata".
    /// </summary>
    public static class SchedaAbitante
    {
        public static void Ridisegna(VisualElement scheda, Partita p, int id, IReadOnlyList<string> nomi, Action<Azione> fai, Suggerimento suggerimento,
            Vista vista = Vista.Potere)
        {
            scheda.Clear();
            Abitante a = p.Quartiere.Abitanti[id];
            Posizione posizione = p.PosizioneDi(a);
            ParametriSimulazione par = p.Parametri;

            VisualElement fissa = Blocco("scheda-fissa");
            scheda.Add(fissa);
            fissa.Add(Testo(Frasi.Nome(nomi, id), "titolo"));

            VisualElement dove = Blocco("riga", "riga-centrata");
            dove.Add(new IconaPersona(AspettoPersona.Di(p, a)));
            dove.Add(Testo($"Isolato {a.Isolato} · {Frasi.Posizione(posizione, p.Rivale)}", "piccolo"));
            fissa.Add(dove);
            string diviso = DescriviBersaglio.PercheDiviso(a, p);
            if (diviso != null) fissa.Add(Testo(diviso, "piccolo", "frase-diviso"));
            else if (DescriviBersaglio.ChiConvinceDiPiu(a, p) is string distanza) fissa.Add(Testo(distanza, "piccolo", "frase-diviso"));
            // T32: come cala la sua paura del rivale, se e' quella che lo tiene diviso.
            if (diviso != null && a.Paura(IdFazione.Rivale) >= p.Parametri.SogliaSiPiega)
                fissa.Add(Testo(Frasi.PauraDelDiviso(p, a.Isolato), "piccolo", "frase-diviso"));

            // Fermento 1c: dove lavora, se e' cliente, se gestisce un negozio.
            if (Frasi.LavoroDi(p, a) is string lavoro) fissa.Add(Testo(lavoro, "piccolo"));
            SchedaVista.Abitante(fissa, p, id, vista, nomi); // parte 1: i legami nella vista Legami

            List<string> tratti = Frasi.Tratti(a, par);
            if (tratti.Count > 0)
            {
                VisualElement etichette = Blocco("riga", "etichette");
                foreach (string tratto in tratti) etichette.Add(Testo(tratto, "etichetta"));
                fissa.Add(etichette);
            }

            Verso(fissa, "VERSO DI TE", a, IdFazione.Giocatore, par, Colori.TuSeguaci);
            Verso(fissa, p.Rivale == TipoRivale.BandaDelMercato ? "VERSO LA BANDA" : "VERSO L'ATTIVISTA RIVALE", a, IdFazione.Rivale, par, Colori.RivaleSeguaci);

            FaiSubitoENonOra(fissa, ElencoAzioni.PerAbitante(p, id), p, fai, suggerimento);

            // Fermento 2e: il collaboratore, i suoi ordini e la revoca.
            if (p.CollaboratoreDi(id) is Collaboratore collaboratore)
            {
                fissa.Add(Testo("COLLABORATORE", "sezione"));
                fissa.Add(Testo(Frasi.StatoCollaboratore(p, collaboratore), "piccolo"));
                foreach (VoceAzione voce in ElencoAzioni.PerCollaboratore(p, id))
                    if (voce.Possibile)
                        fissa.Add(RigaAzione(voce, p, fai, suggerimento, Frasi.NomeOrdineOppureRevoca(voce.Azione)));
            }

            scheda.Add(Testo("PERCHÉ È CAMBIATA", "sezione"));
            var cause = new ScrollView(ScrollViewMode.Vertical);
            cause.AddToClassList("cause");
            foreach (string riga in PercheECambiata.Testi(p, id)) cause.Add(Testo(riga, "piccolo", "riga-causa"));
            if (cause.childCount == 0) cause.Add(Testo(Frasi.NienteDiNuovo, "piccolo", "attenuato"));
            scheda.Add(cause);
        }

        /// <summary>Sostegno e paura con la tacca della soglia di posizione; il rancore non ne ha una.</summary>
        private static void Verso(VisualElement dove, string titolo, Abitante a, IdFazione f, ParametriSimulazione par, UnityEngine.Color colore)
        {
            dove.Add(Testo(titolo, "sezione"));
            dove.Add(BarraSoglia("Sostegno", a.Sostegno(f), par.SogliaSegue, colore));
            dove.Add(BarraSoglia("Paura", a.Paura(f), par.SogliaSiPiega, colore));
            dove.Add(BarraSoglia("Rancore", a.Rancore(f), null, colore));
        }
    }
}
