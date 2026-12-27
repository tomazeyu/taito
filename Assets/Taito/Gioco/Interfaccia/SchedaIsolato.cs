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
            int conTe = isolato.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Tu));
            int colRivale = isolato.Abitanti.Count(a => p.PosizioneDi(a).StaCon(IdFazione.Rivale));
            fissa.Add(BarraSoglia($"Con te {conTe}", Percento(conTe, abitanti), par.PercentualeConquista, Colori.TuSeguaci, unita: "%"));
            fissa.Add(BarraSoglia($"Col rivale {colRivale}", Percento(colRivale, abitanti), par.PercentualeConquista, Colori.RivaleSeguaci, unita: "%"));
            fissa.Add(Testo($"Su {abitanti}. A fine settimana si prende con il {par.PercentualeConquista}%, si perde sotto il {par.PercentualePerdita}%.", "piccolo", "attenuato"));
            SchedaVista.Isolato(fissa, p, id, Vista, Nomi);

            VisualElement dati = Blocco("tabella");
            // T35: con la qualita' accesa la ricchezza sta nella sua sezione, con il perche'.
            Dato(dati, "Coesione", par.QualitaEMerito ? $"{(int)Math.Round(isolato.Coesione)}"
                : $"{(int)Math.Round(isolato.Coesione)} · ricchezza {(int)Math.Round(isolato.Ricchezza)}");
            Dato(dati, "Uomini", $"tuoi {isolato.Uomini(Tu)} · del rivale {isolato.Uomini(IdFazione.Rivale)}");
            if (isolato.PizzoAttivo)
                Dato(dati, "Pizzo", isolato.TenutoDa == Tu ? "lo pagano a te" : "lo pagano al rivale");
            if (par.CreditiContributo > 0) Dato(dati, "Contributi", Frasi.ContributiQui(p, id)); // T31
            if (isolato.DifesoDa(Tu, p.SettimanaInCorso)) Dato(dati, "Difesa", "la gente si è organizzata con te");
            fissa.Add(dati);
            Qualita(fissa, p, id);

            FaiSubitoENonOra(fissa, ElencoAzioni.PerIsolato(p, id), p, fai, suggerimento);
            Presidio(fissa, p, id, fai, ridisegna, suggerimento);
            if (Storia != null && Storia.DellIsolato(id).Count >= 2)
            {
                fissa.Add(Testo(Frasi.TitoloStoria, "sezione"));
                fissa.Add(GraficoStoria.ConLegenda(Storia.DellIsolato(id)));
            }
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

        private static double Percento(int quanti, int su) => su == 0 ? 0 : 100.0 * quanti / su;

        private static void Dato(VisualElement tabella, string nome, string valore)
        {
            VisualElement riga = Blocco("riga", "tabella-riga");
            riga.Add(Testo(nome, "tabella-voce"));
            riga.Add(Testo(valore, "tabella-valore-largo"));
            tabella.Add(riga);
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
            if (origini.Count == 0) blocco.Add(Testo(Frasi.NessunUomoDaPortare, "non-ora"));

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
