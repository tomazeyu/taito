using System;
using System.Collections.Generic;
using System.Linq;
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
            Posizione posizione = p.PosizioneVista(a);
            ParametriSimulazione par = p.Parametri;

            VisualElement fissa = Blocco("scheda-fissa");
            scheda.Add(fissa);
            fissa.Add(Testo(Frasi.Nome(nomi, id), "titolo"));

            VisualElement dove = Blocco("riga", "riga-centrata");
            dove.Add(new IconaPersona(AspettoPersona.Di(p, a), PersonaDiLegno.Chiave(p, a)));
            if (MappaDiLegno.Accesa && SimboloPersona.Di(p, a) is SegnoPersona segno && segno.Simbolo != Simbolo.Nessuno)
                dove.Add(new IconaSimbolo(segno)); // paese di legno: il suo simbolo
            bool incerto = p.Incerto(a); // fermento 3c
            dove.Add(Testo(incerto ? $"Isolato {a.Isolato} · {Frasi.IncertoTitolo} (?)" : $"Isolato {a.Isolato} · {Frasi.Posizione(posizione, p.Rivale)}", "piccolo"));
            fissa.Add(dove);
            string diviso = incerto ? null : DescriviBersaglio.PercheDiviso(a, p);
            if (incerto) fissa.Add(Testo(Frasi.IncertoSpiegazione(par), "piccolo", "frase-diviso"));
            else if (diviso != null) fissa.Add(Testo(diviso, "piccolo", "frase-diviso"));
            else if (DescriviBersaglio.ChiConvinceDiPiu(a, p) is string distanza) fissa.Add(Testo(distanza, "piccolo", "frase-diviso"));
            // T32: come cala la sua paura del rivale, se e' quella che lo tiene diviso.
            if (diviso != null && a.Paura(IdFazione.Rivale) >= p.Parametri.SogliaSiPiega)
                fissa.Add(Testo(Frasi.PauraDelDiviso(p, a.Isolato), "piccolo", "frase-diviso"));

            // T50: quanto manca per essere militante (conta per la Difesa).
            if (Frasi.Militante(p, a) is string militante) fissa.Add(Testo(militante, "piccolo"));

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

            // Fermento 3a: il carattere, con la sua icona e una frase.
            if (Frasi.FraseCarattere(a.Carattere, par) is string carattere)
            {
                VisualElement riga = Blocco("riga", "riga-centrata");
                var icona = new Icona(a.Carattere);
                icona.AddToClassList("icona-carattere");
                riga.Add(icona);
                riga.Add(Testo(carattere, "piccolo", "frase-carattere"));
                fissa.Add(riga);
            }

            // Fermento 3b: perche' non ti segue (o perche' ti segue).
            if (p.Fazione(IdFazione.Rivale).InScena || posizione.Tipo != TipoPosizione.Segue)
            {
                VisualElement tabella = Blocco("tabella", "perche-non-segue");
                foreach ((string voce, string testo) in Frasi.PercheNonTiSegue(p, a)) Dato(tabella, voce, testo);
                fissa.Add(tabella);
            }

            if (incerto)
            {
                (int da, int fino) = p.IntervalloIncerto(a);
                fissa.Add(Testo("VERSO DI TE", "sezione"));
                fissa.Add(Testo($"Sostegno {Frasi.SostegnoIncerto(da, fino)} (?)", "piccolo"));
                fissa.Add(BarraSoglia("Paura", a.Paura(IdFazione.Giocatore), par.SogliaSiPiega, Colori.TuSeguaci));
                fissa.Add(BarraSoglia("Rancore", a.Rancore(IdFazione.Giocatore), null, Colori.TuSeguaci));
            }
            else Verso(fissa, "VERSO DI TE", a, IdFazione.Giocatore, par, Colori.TuSeguaci);
            Verso(fissa, p.Rivale == TipoRivale.BandaDelMercato ? "VERSO LA BANDA" : p.Rivale == TipoRivale.Imprenditore ? "VERSO L'IMPRENDITORE" : "VERSO L'ATTIVISTA RIVALE", a, IdFazione.Rivale, par, Colori.RivaleSeguaci);

            // T72: ti sostiene gia' ma ha paura: prima di «Fai subito» le azioni che servono (la frase in cima dice perche' Parlare no).
            ControLaPaura(fissa, p, Rimedi.FermatiDallaPaura(p, new[] { id }), nomi, fai, suggerimento);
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

            // T61: l'incarico (affidare un isolato), con la revoca; per un tuo militante senza incarico, gli isolati da affidare.
            List<VoceAzione> incarico = ElencoAzioni.PerIncarico(p, id);
            Incarico inCorso = p.IncaricoDi(id);
            if (inCorso != null || incarico.Count > 0)
            {
                fissa.Add(Testo("INCARICO", "sezione"));
                if (inCorso != null) fissa.Add(Testo(Frasi.StatoIncarico(p, inCorso), "piccolo", "stato-incarico"));
                else fissa.Add(Testo(Frasi.Effetto(TipoAzione.Affidare, p), "piccolo", "attenuato"));
                foreach (VoceAzione voce in incarico.Where(v => v.Possibile))
                    fissa.Add(RigaAzione(voce, p, fai, suggerimento,
                        voce.Tipo == TipoAzione.Affidare ? Frasi.AffidaLIsolato(voce.Azione.Da) : Frasi.NomeAzione(voce.Tipo)));
                VoceAzione no = incarico.FirstOrDefault(v => !v.Possibile);
                if (inCorso == null && incarico.All(v => !v.Possibile) && no != null)
                    fissa.Add(Testo($"{Frasi.NonOra}: {Frasi.RifiutoAzione(no.Tipo, no.Motivo, p)}", "non-ora"));
            }

            // Fermento 4: le scelte delle storie che la riguardano.
            List<Ricordo> ricordi = p.RicordiDi(id);
            if (ricordi.Count > 0)
            {
                fissa.Add(Testo(Frasi.TitoloRicordi, "sezione"));
                foreach (Ricordo r in ricordi) fissa.Add(Testo(Frasi.Ricordo(r), "piccolo"));
            }

            scheda.Add(Testo("PERCHÉ È CAMBIATA", "sezione"));
            var cause = new ScrollView(ScrollViewMode.Vertical);
            cause.AddToClassList("cause");
            foreach (string riga in PercheECambiata.Testi(p, id)) cause.Add(Testo(riga, "piccolo", "riga-causa"));
            if (cause.childCount == 0) cause.Add(Testo(Frasi.NienteDiNuovo, "piccolo", "attenuato"));
            scheda.Add(cause);
        }

        private static void Dato(VisualElement tabella, string nome, string valore)
        {
            VisualElement riga = Blocco("riga", "tabella-riga");
            riga.Add(Testo(nome, "tabella-voce"));
            riga.Add(Testo(valore, "tabella-valore-largo"));
            tabella.Add(riga);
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
