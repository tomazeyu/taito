using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La scheda dell'isolato (T19, piu' corta): chi lo tiene, quote con la tacca della conquista, coesione, uomini,
    /// pizzo, difesa; "Fai subito", "Non ora" e il presidio compatto (porta o ritira uomini).
    /// </summary>
    public sealed class SchedaIsolato
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Quanti uomini portare o ritirare con un clic.</summary>
        private int _quanti = 1;

        private int _ultimoIsolato = -1;

        /// <summary>Parte 1: la vista della mappa e i nomi, per la sezione della vista.</summary>
        public Vista Vista { get; set; }
        public IReadOnlyList<string> Nomi { get; set; }

        /// <summary>Parte 2: la storia della partita, per il grafico dell'isolato (null: niente grafico).</summary>
        public StoriaDellaPartita Storia { get; set; }

        /// <summary>T66: la sezione «Le sue persone» con le azioni del gruppo (il pannello del gruppo).</summary>
        public Action<VisualElement, Partita, int> PersoneDellIsolato { get; set; }

        /// <summary>Parte 4: apre il menu di un lotto (isolato, lotto).</summary>
        public Action<int, int> ApriLotto { get; set; }

        public void Ridisegna(VisualElement scheda, Partita p, int id, Action<Azione> fai, Action ridisegna, Suggerimento suggerimento)
        {
            if (id != _ultimoIsolato) _quanti = 1;
            _ultimoIsolato = id;

            scheda.Clear();
            Isolato isolato = p.Quartiere.Isolati[id];
            ParametriSimulazione par = p.Parametri;
            // Di solito sta tutta nella colonna; se no scorre invece di uscire dallo schermo.
            var scorre = new ScrollView(ScrollViewMode.Vertical);
            scorre.AddToClassList("scheda-scorre");
            scheda.Add(scorre);
            VisualElement fissa = Blocco("scheda-fissa");
            scorre.Add(fissa);

            fissa.Add(Testo($"Isolato {id}", "titolo"));
            string chi = isolato.TenutoDa == null ? "Non lo tiene nessuno"
                : isolato.TenutoDa == Tu ? "Lo tieni tu" : $"Lo tiene {Frasi.IlRivale(p.Rivale)}";
            fissa.Add(Testo(chi, "piccolo"));

            int abitanti = isolato.Abitanti.Count;
            int conTe = isolato.Abitanti.Count(a => Visti.StaCon(p, a, Tu));
            int colRivale = isolato.Abitanti.Count(a => Visti.StaCon(p, a, IdFazione.Rivale));
            int incerti = Visti.Incerti(p, id); // fermento 3c: il conto sicuro, gli incerti a parte
            fissa.Add(BarraSoglia($"Con te {conTe}", Percento(conTe, abitanti), par.PercentualeConquista, Colori.TuSeguaci, unita: "%"));
            fissa.Add(BarraSoglia($"Col rivale {colRivale}", Percento(colRivale, abitanti), par.PercentualeConquista, Colori.RivaleSeguaci, unita: "%"));
            if (incerti > 0) fissa.Add(Testo(Frasi.IncertiNellIsolato(incerti), "piccolo", "frase-diviso"));
            PersoneDellIsolato?.Invoke(fissa, p, id); // T66: le azioni per le sue persone, subito dopo le barre (ritocco)
            fissa.Add(Testo($"Su {abitanti}. A fine settimana si prende con il {par.PercentualeConquista}%, si perde sotto il {par.PercentualePerdita}%.", "piccolo", "attenuato"));
            SchedaVista.Isolato(fissa, p, id, Vista, Nomi);

            VisualElement dati = Blocco("tabella");
            // T35: con la qualita' accesa la ricchezza sta nella sua sezione, con il perche'.
            Dato(dati, "Coesione", par.QualitaEMerito ? $"{(int)Math.Round(isolato.Coesione)}"
                : $"{(int)Math.Round(isolato.Coesione)} · ricchezza {(int)Math.Round(isolato.Ricchezza)}");
            Dato(dati, "Uomini", $"tuoi {isolato.Uomini(Tu)} · del rivale {isolato.Uomini(IdFazione.Rivale)}");
            if (Frasi.MilitantiPerLaDifesa(p, id) is string militanti) Dato(dati, "Militanti", militanti); // T50
            if (Frasi.PoliziaQui(p, id) != null) Dato(dati, "Polizia", Frasi.StatoPolizia(p)); // T50
            if (isolato.PizzoAttivo)
                Dato(dati, "Pizzo", isolato.TenutoDa == Tu ? Frasi.PizzoTuoQui(p, id) : "lo pagano al rivale");
            if (par.CreditiContributo > 0) Dato(dati, "Contributi", Frasi.ContributiQui(p, id)); // T31
            if (isolato.DifesoDa(Tu, p.SettimanaInCorso)) Dato(dati, "Difesa", "la gente si è organizzata con te");
            // Fermento 2: luci nuove e collaboratore.
            if (p.Illuminato(id)) Dato(dati, "Luci", Frasi.Minuscola(Frasi.LuciAccese(p, id).Replace("Luci nuove: ", "")));
            if (p.CollaboratoreDellIsolato(id, Tu) is Collaboratore c)
                Dato(dati, "Collaboratore", $"{Frasi.Nome(Nomi, c.Abitante)} · {Frasi.Minuscola(Frasi.NomeOrdine(c.Ordine))}");
            fissa.Add(dati);
            UominiDelRivale(fissa, p, id);
            SezioneRichiesta(fissa, p, id, fai, suggerimento);
            SezioneLotti(fissa, p, id);
            SezioneQuota(fissa, p, id, fai, suggerimento);
            Qualita(fissa, p, id);

            FaiSubitoENonOra(fissa, ElencoAzioni.PerIsolato(p, id), p, fai, suggerimento);
            Presidio(fissa, p, id, fai, ridisegna, suggerimento);
            IlCollaboratore(fissa, p, id, fai, suggerimento);
            if (Storia != null && Storia.DellIsolato(id).Count >= 2)
            {
                fissa.Add(Testo(Frasi.TitoloStoria, "sezione"));
                fissa.Add(GraficoStoria.ConLegenda(Storia.DellIsolato(id)));
            }
        }

        /// <summary>
        /// T50: dove il rivale ha uomini (o la paura si muove), il conto della paura della prossima settimana; poi che cosa
        /// ferma la Difesa e i modi per mandarli via, con il costo e il motivo se sono spenti.
        /// </summary>
        private void UominiDelRivale(VisualElement dove, Partita p, int id)
        {
            if (Vista == Vista.Paura) return; // la vista Paura lo dice gia' sopra
            string conto = p.Quartiere.Isolati[id].Uomini(IdFazione.Rivale) > 0 || Frasi.PoliziaQui(p, id) != null ? Frasi.ContoDellaPaura(p, id) : null;
            if (conto != null) dove.Add(Testo(conto, "piccolo"));
            List<string> modi = Frasi.ModiPerMandarliVia(p, id);
            if (modi.Count == 0) return;
            dove.Add(Testo("Difesa: " + Frasi.Minuscola(Frasi.DifesaNonFermaGliUomini(p, id)), "piccolo", "attenuato"));
            dove.Add(Testo(Frasi.TitoloMandarliVia, "sezione"));
            foreach (string riga in modi) dove.Add(Testo(riga, "piccolo"));
        }

        /// <summary>T35: qualita', le tre voci con il perche', merito ed effetto; il parco e la sua voce.</summary>
        private static void Qualita(VisualElement dove, Partita p, int id)
        {
            List<(string Voce, string Valore)> righe = Frasi.QualitaDellIsolato(p, id);
            if (righe.Count == 0) return;
            dove.Add(Testo(Frasi.TitoloQualita, "sezione"));
            VisualElement tabella = Blocco("tabella");
            foreach ((string voce, string valore) in righe) Dato(tabella, voce, valore);
            string parco = Frasi.ParcoQui(p, id);
            if (parco != null) Dato(tabella, "Parco", parco);
            dove.Add(tabella);
            foreach (string riga in Frasi.VoceDaQui(p, id).Concat(Frasi.VoceVersoQui(p, id))) dove.Add(Testo(riga, "piccolo"));
            // Parte 1: quanto ha portato finora la voce di questo parco.
            foreach (IdFazione chi in new[] { Tu, IdFazione.Rivale })
            {
                (double finora, double settimana) = DatiViste.DalParco(p, id, chi);
                if (finora >= 0.5) dove.Add(Testo(Frasi.DalParco(finora, settimana, chi, p.Rivale), "piccolo"));
            }
        }

        /// <summary>Parte 4: la richiesta aperta qui, con «Prometti» e il pulsante verso il lotto che serve.</summary>
        private void SezioneRichiesta(VisualElement dove, Partita p, int id, Action<Azione> fai, Suggerimento suggerimento)
        {
            Richiesta r = p.RichiestaAperta(Tu);
            if (r == null || r.Isolato != id) return;
            VisualElement riquadro = Blocco("riquadro-richiesta");
            riquadro.Add(Testo("RICHIESTA DEGLI ABITANTI", "sezione"));
            riquadro.Add(Testo(Frasi.TestoRichiesta(p, r), "piccolo"));
            riquadro.Add(Testo(Frasi.EffettoRichiesta(p.Parametri, r), "piccolo", "attenuato"));
            VisualElement pulsanti = Blocco("riga", "pulsanti-richiesta");
            VoceAzione prometti = ElencoAzioni.Voce(p, Azione.Prometti(Tu, id));
            Button promettiPulsante = Pulsante("Prometti", () => { if (prometti.Possibile) fai(prometti.Azione); }, "velocita", "pulsante-richiesta");
            promettiPulsante.EnableInClassList("spento", !prometti.Possibile);
            suggerimento?.Collega(promettiPulsante, () => prometti.Possibile
                ? EffettoERischio(TipoAzione.Promettere, p)
                : Frasi.RifiutoAzione(TipoAzione.Promettere, prometti.Motivo, p));
            if (!r.Promessa) pulsanti.Add(promettiPulsante); // promesso: il testo lo dice gia'
            int? lotto = LottoPerLaRichiesta(p, r);
            if (lotto.HasValue && ApriLotto != null)
            {
                int l = lotto.Value;
                pulsanti.Add(Pulsante($"Al lotto {l + 1}", () => ApriLotto(id, l), "velocita", "pulsante-richiesta"));
            }

            riquadro.Add(pulsanti);
            dove.Add(riquadro);
        }

        /// <summary>Dove si esaudisce: il lotto dell'ambulatorio per la clinica, il primo libero per gli altri; null per la quota.</summary>
        private static int? LottoPerLaRichiesta(Partita p, Richiesta r)
        {
            Isolato qui = p.Quartiere.Isolati[r.Isolato];
            if (r.Voce == VoceRichiesta.QuotaPiuBassa) return null;
            if (r.Voce == VoceRichiesta.Clinica) return qui.Edificio(TipoEdificio.Ambulatorio)?.Lotto;
            int libero = p.PrimoLottoLibero(qui);
            return libero >= 0 ? libero : (int?)null;
        }

        /// <summary>Parte 4: i lotti dell'isolato, uno per riga; il clic apre il menu del lotto.</summary>
        private void SezioneLotti(VisualElement dove, Partita p, int id)
        {
            if (!MenuDelLotto.ConLotti(p.Parametri) || ApriLotto == null) return;
            Isolato qui = p.Quartiere.Isolati[id];
            dove.Add(Testo(p.Parametri.CaselleEPiccoli ? "CASELLE" : "LOTTI", "sezione"));
            int caselle = p.Parametri.CaselleEPiccoli ? p.NumeroCaselle : Math.Min(2, p.Parametri.LottiPerIsolato);
            for (int lotto = 0; lotto < caselle; lotto++)
            {
                int l = lotto;
                dove.Add(Pulsante(Frasi.LottoInBreve(p, qui, l), () => ApriLotto(id, l), "azione-riga", "riga-lotto"));
            }

            // Fermento 1b: bancarelle e botteghe sul marciapiede.
            foreach (Attivita a in qui.Attivita)
            {
                if (a.Casella >= 0) continue;
                int lotto = MenuDelLotto.LottoDellAttivita(a.Id);
                dove.Add(Pulsante(Frasi.AttivitaInBreve(p, a), () => ApriLotto(id, lotto), "azione-riga", "riga-lotto"));
            }
        }

        /// <summary>Parte 4: la quota, tre pulsanti con l'effetto e le settimane che mancano per cambiarla.</summary>
        private static void SezioneQuota(VisualElement dove, Partita p, int id, Action<Azione> fai, Suggerimento suggerimento)
        {
            Isolato qui = p.Quartiere.Isolati[id];
            if (!p.Parametri.QuotaPossibile || qui.TenutoDa != Tu) return;
            dove.Add(Testo("QUOTA PER LA CASSA COMUNE", "sezione"));
            VisualElement riga = Blocco("riga", "pulsanti-quota");
            foreach (Quota quota in new[] { Simulazione.Quota.Nessuna, Simulazione.Quota.Normale, Simulazione.Quota.Alta })
            {
                VoceAzione voce = ElencoAzioni.Voce(p, Azione.CambiaQuota(Tu, id, quota));
                Button pulsante = Pulsante(Frasi.NomeQuota(quota), () => { if (voce.Possibile) fai(voce.Azione); }, "velocita", "pulsante-quota");
                pulsante.EnableInClassList("scelto", qui.QuotaScelta == quota);
                pulsante.EnableInClassList("spento", !voce.Possibile && qui.QuotaScelta != quota);
                suggerimento?.Collega(pulsante, () => $"{Frasi.NomeQuota(quota)}: {Frasi.EffettoQuota(quota, p.Parametri)}"
                    + (voce.Possibile || qui.QuotaScelta == quota ? "" : $"\n{Frasi.RifiutoAzione(TipoAzione.CambiareQuota, voce.Motivo, p)}"));
                riga.Add(pulsante);
            }

            dove.Add(riga);
            dove.Add(Testo(Frasi.StatoQuota(p, qui), "piccolo"));
            string limite = Frasi.LimiteQui(p, id);
            if (limite != null) dove.Add(Testo(limite, "piccolo", "avviso-vista"));
        }

        private static double Percento(int quanti, int su) => su == 0 ? 0 : 100.0 * quanti / su;

        private static void Dato(VisualElement tabella, string nome, string valore)
        {
            VisualElement riga = Blocco("riga", "tabella-riga");
            riga.Add(Testo(nome, "tabella-voce"));
            riga.Add(Testo(valore, "tabella-valore-largo"));
            tabella.Add(riga);
        }

        /// <summary>
        /// T72: il collaboratore anche da qui, solo negli isolati tuoi: chi puoi nominare (fino a 3), o quello che c'e' con
        /// gli altri ordini e la revoca, o perche' adesso non si puo'.
        /// </summary>
        private void IlCollaboratore(VisualElement dove, Partita p, int id, Action<Azione> fai, Suggerimento suggerimento)
        {
            if (!p.Parametri.CollaboratoriPossibili || p.Quartiere.Isolati[id].TenutoDa != Tu) return;
            dove.Add(Testo("COLLABORATORE", "sezione"));
            if (p.CollaboratoreDellIsolato(id, Tu) is Collaboratore c)
            {
                dove.Add(Testo($"{Frasi.Nome(Nomi, c.Abitante)}. {Frasi.StatoCollaboratore(p, c)}", "piccolo"));
                foreach (VoceAzione voce in ElencoAzioni.PerCollaboratore(p, c.Abitante).Where(v => v.Possibile))
                    dove.Add(RigaAzione(voce, p, fai, suggerimento, Frasi.NomeOrdineOppureRevoca(voce.Azione)));
                return;
            }

            List<VoceAzione> chi = Rimedi.CollaboratoriDaNominare(p, id, out MotivoRifiuto perche);
            foreach (VoceAzione voce in chi) dove.Add(RigaAzione(voce, p, fai, suggerimento, Frasi.Nomina(Nomi, voce.Azione.Bersaglio)));
            dove.Add(chi.Count > 0 ? Testo(Frasi.CosaFaIlCollaboratore, "piccolo", "attenuato")
                : Testo($"{Frasi.NonOra}: {Frasi.Minuscola(Frasi.RifiutoAzione(TipoAzione.NominareCollaboratore, perche, p))}", "non-ora"));
        }

        /// <summary>B2 in forma compatta: porta qui uomini dai liberi o da un altro isolato, o ritirali tra i liberi.</summary>
        private void Presidio(VisualElement dove, Partita p, int id, Action<Azione> fai, Action ridisegna, Suggerimento suggerimento)
        {
            VisualElement blocco = Blocco("presidio");
            dove.Add(blocco);

            VisualElement testa = Blocco("riga", "riga-centrata");
            Label nome = Testo(Frasi.NomeAzione(TipoAzione.Presidiare), "azione-nome");
            suggerimento?.Collega(nome, () => EffettoERischio(TipoAzione.Presidiare, p));
            testa.Add(nome);
            testa.Add(Pulsante("-", () => { _quanti = Math.Max(1, _quanti - 1); ridisegna(); }, "passo"));
            testa.Add(Testo(_quanti == 1 ? "1 uomo" : $"{_quanti} uomini", "piccolo", "quanti"));
            testa.Add(Pulsante("+", () => { _quanti++; ridisegna(); }, "passo"));
            blocco.Add(testa);

            List<OrigineUomini> origini = ElencoAzioni.Origini(p, id);
            if (origini.Count == 0)
            {
                // T72: senza uomini si recluta da qui; poi compare «Porta qui dai liberi».
                blocco.Add(Testo(Frasi.NessunUomoDaPortare, "non-ora"));
                blocco.Add(RigaRimedio(new Rimedio(ElencoAzioni.Voce(p, Azione.Reclutare(Tu)), Frasi.ReclutaUnUomo), p, fai, suggerimento));
            }

            var no = new List<string>();
            foreach (OrigineUomini origine in origini)
            {
                string da = origine.Da == Azione.NonAssegnati ? $"dai liberi ({origine.Disponibili})" : $"dall'isolato {origine.Da} ({origine.Disponibili})";
                VoceAzione voce = ElencoAzioni.Porta(p, origine.Da, id, _quanti);
                if (voce.Possibile) blocco.Add(RigaAzione(voce, p, fai, suggerimento, $"Porta qui {da}"));
                else no.Add($"Porta qui {da}: {Frasi.RifiutoAzione(TipoAzione.Presidiare, voce.Motivo, p)}");
            }

            if (p.Quartiere.Isolati[id].Uomini(Tu) > 0)
            {
                VoceAzione ritira = ElencoAzioni.Ritira(p, id, _quanti);
                if (ritira.Possibile) blocco.Add(RigaAzione(ritira, p, fai, suggerimento, "Ritira tra i liberi"));
                else no.Add($"Ritira: {Frasi.RifiutoAzione(TipoAzione.Presidiare, ritira.Motivo, p)}");
            }

            foreach (string riga in no) blocco.Add(Testo(riga, "non-ora"));
        }
    }
}
