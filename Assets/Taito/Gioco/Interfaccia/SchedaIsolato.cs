using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La scheda dell'isolato: chi lo tiene e con che quota, coesione, ricchezza, uomini, pizzo, difesa;
    /// azioni sull'isolato e il presidio (porta o ritira uomini).
    /// </summary>
    public sealed class SchedaIsolato
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Quanti uomini portare o ritirare con un clic.</summary>
        private int _quanti = 1;

        private int _ultimoIsolato = -1;

        public void Ridisegna(VisualElement scheda, Partita p, int id, Action<Azione> fai, Action ridisegna)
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
            fissa.Add(Quota("Con te", conTe, abitanti, Colori.TuSeguaci));
            fissa.Add(Quota("Col rivale", colRivale, abitanti, Colori.RivaleSeguaci));
            fissa.Add(Testo($"A fine settimana: si prende con il {par.PercentualeConquista}% degli abitanti, si perde sotto il {par.PercentualePerdita}%.", "piccolo", "attenuato"));

            VisualElement dati = Blocco("tabella");
            Dato(dati, "Coesione", $"{(int)Math.Round(isolato.Coesione)} · ricchezza {(int)Math.Round(isolato.Ricchezza)}");
            Dato(dati, "Uomini", $"tuoi {isolato.Uomini(Tu)} · del rivale {isolato.Uomini(IdFazione.Rivale)}");
            if (isolato.PizzoAttivo)
                Dato(dati, "Pizzo", isolato.TenutoDa == Tu ? "lo pagano a te" : "lo pagano al rivale");
            if (isolato.DifesoDa(Tu, p.SettimanaInCorso)) Dato(dati, "Difesa", "la gente si è organizzata con te");
            fissa.Add(dati);

            List<VoceAzione> voci = ElencoAzioni.PerIsolato(p, id);
            SchedaAbitante.Gruppo(fissa, "ATTIVISTA", voci.Where(v => ElencoAzioni.DellAttivista(v.Tipo)), p, fai);
            SchedaAbitante.Gruppo(fissa, "BANDA", voci.Where(v => !ElencoAzioni.DellAttivista(v.Tipo)), p, fai);
            Presidio(fissa, p, id, fai, ridisegna);
        }

        private static VisualElement Quota(string chi, int quanti, int su, UnityEngine.Color colore)
        {
            VisualElement riga = Blocco("riga", "riga-centrata");
            riga.Add(Testo($"{chi}: {quanti} su {su} ({(su == 0 ? 0 : 100 * quanti / su)}%)", "piccolo", "quota-testo"));
            VisualElement barretta = Barretta(out VisualElement pieno, colore, "barretta-quota");
            Riempi(pieno, su == 0 ? 0 : (double)quanti / su);
            riga.Add(barretta);
            return riga;
        }

        private static void Dato(VisualElement tabella, string nome, string valore)
        {
            VisualElement riga = Blocco("riga", "tabella-riga");
            riga.Add(Testo(nome, "tabella-voce"));
            riga.Add(Testo(valore, "tabella-valore-largo"));
            tabella.Add(riga);
        }

        /// <summary>B2: porta qui uomini dai liberi o da un altro isolato, o ritirali tra i liberi.</summary>
        private void Presidio(VisualElement dove, Partita p, int id, Action<Azione> fai, Action ridisegna)
        {
            VisualElement blocco = Blocco("presidio");
            dove.Add(blocco);

            VisualElement testa = Blocco("riga", "riga-centrata");
            testa.Add(Testo(Frasi.NomeAzione(TipoAzione.Presidiare), "azione-nome"));
            testa.Add(Pulsante("-", () => { _quanti = Math.Max(1, _quanti - 1); ridisegna(); }, "passo"));
            testa.Add(Testo(_quanti == 1 ? "1 uomo" : $"{_quanti} uomini", "piccolo", "quanti"));
            testa.Add(Pulsante("+", () => { _quanti++; ridisegna(); }, "passo"));
            blocco.Add(testa);
            blocco.Add(Testo(Frasi.Effetto(TipoAzione.Presidiare, p.Parametri), "azione-effetto"));
            blocco.Add(Testo("Rischio: " + Frasi.Rischio(TipoAzione.Presidiare, p.Parametri, p.Rivale), "azione-rischio"));

            List<OrigineUomini> origini = ElencoAzioni.Origini(p, id);
            if (origini.Count == 0) blocco.Add(Testo(Frasi.NessunUomoDaPortare, "azione-spenta"));

            foreach (OrigineUomini origine in origini)
            {
                string da = origine.Da == Azione.NonAssegnati ? $"dai liberi ({origine.Disponibili})" : $"dall'isolato {origine.Da} ({origine.Disponibili})";
                blocco.Add(PulsanteAzione(ElencoAzioni.Porta(p, origine.Da, id, _quanti), p, fai, $"Porta qui {da}", false));
            }

            if (p.Quartiere.Isolati[id].Uomini(Tu) > 0)
                blocco.Add(PulsanteAzione(ElencoAzioni.Ritira(p, id, _quanti), p, fai, "Ritira tra i liberi", false));
        }
    }
}
