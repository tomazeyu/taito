using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 1: quello che la vista aggiunge alle schede e al pannello di destra senza selezione. Solo lettura, con
    /// <see cref="DatiViste"/>. [inventata per il gioco]
    /// </summary>
    public static class SchedaVista
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Nella scheda dell'isolato.</summary>
        public static void Isolato(VisualElement dove, Partita p, int id, Vista vista, IReadOnlyList<string> nomi)
        {
            switch (vista)
            {
                case Vista.Consenso: Consenso(dove, p, id); break;
                case Vista.Paura: Paura(dove, p, id); break;
                case Vista.Influenze: Influenze(dove, p, id); break;
                case Vista.Legami: Legami(dove, p, id, nomi); break;
                case Vista.Soldi: Soldi(dove, p, id); break;
            }
        }

        /// <summary>Parte 4: entrate e uscite dell'isolato alla prossima settimana.</summary>
        private static void Soldi(VisualElement dove, Partita p, int id)
        {
            dove.Add(Testo(Frasi.NomeVista(Vista.Soldi).ToUpperInvariant(), "sezione"));
            PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
            StatoSoldi stato = DatiViste.Soldi(p, prev, id);
            if (stato == StatoSoldi.NonMio)
            {
                dove.Add(Testo("Non è tuo: qui non incassi e non paghi niente.", "piccolo", "attenuato"));
                return;
            }

            VisualElement tabella = Blocco("tabella");
            foreach (EntrataIsolato e in prev.PerIsolato)
                if (e.Isolato == id) Riga(tabella, "Entrate", Frasi.NotaEntrataIsolato(p, e) is { Length: > 0 } nota ? nota : "niente");
            foreach (PagamentoEdificio e in prev.Edifici)
                if (e.Isolato == id)
                    Riga(tabella, Frasi.Maiuscola(Frasi.NomeEdificio(e.Tipo)),
                        e.Pagato ? Frasi.Segno(-e.Costo) : $"chiuso: {Frasi.MotivoChiusoBreve(e.Motivo)}");
            (int entrate, int uscite) = DatiViste.SoldiDi(prev, id);
            Riga(tabella, "Netto a settimana", $"{Frasi.Segno(entrate - uscite)} ({Frasi.EtichettaSoldi(stato)})");
            dove.Add(tabella);
        }

        private static void Consenso(VisualElement dove, Partita p, int id)
        {
            dove.Add(Testo(Frasi.NomeVista(Vista.Consenso).ToUpperInvariant(), "sezione"));
            double media = DatiViste.Media(p, id, Tu, Grandezza.Sostegno);
            List<(Causa Causa, double PerPersona)> cause = DatiViste.CauseDelConsenso(p, id, p.Settimana);
            double[] arrotondate = DatiViste.ArrotondaASomma(cause.Select(c => c.PerPersona).ToList());
            double totale = arrotondate.Sum();
            dove.Add(Testo(Frasi.TitoloConsensoScheda(media, totale, p.Settimana), "piccolo"));
            VisualElement tabella = Blocco("tabella");
            for (int i = 0; i < cause.Count; i++)
                if (arrotondate[i] != 0)
                    Riga(tabella, Frasi.Maiuscola(Frasi.Causa(cause[i].Causa)), Frasi.ConSegno(arrotondate[i]));
            if (cause.Count > 0) Riga(tabella, "In tutto", Frasi.ConSegno(totale));
            dove.Add(tabella);
            double dopo = DatiViste.VariazioneDelConsenso(p, id, p.SettimanaInCorso);
            if (System.Math.Round(dopo, 1) != 0)
                dove.Add(Testo($"Poi, nella settimana {p.SettimanaInCorso} finora: {Frasi.ConSegno(System.Math.Round(dopo, 1))} a persona.", "piccolo", "attenuato"));
            string avviso = Frasi.AvvisoConsenso(DatiViste.Avviso(p, id), p);
            if (avviso != null) dove.Add(Testo(avviso, "piccolo", "avviso-vista"));
        }

        private static void Paura(VisualElement dove, Partita p, int id)
        {
            dove.Add(Testo(Frasi.NomeVista(Vista.Paura).ToUpperInvariant(), "sezione"));
            dove.Add(Testo(Frasi.TitoloPauraScheda(DatiViste.Media(p, id, IdFazione.Rivale, Grandezza.Paura), p.Rivale), "piccolo"));
            IReadOnlyList<Abitante> abitanti = p.Quartiere.Isolati[id].Abitanti;
            int piegati = abitanti.Count(a => !p.Incerto(a) && p.PosizioneDi(a).Tipo == TipoPosizione.SiPiega);
            int divisi = abitanti.Count(a => !p.Incerto(a) && p.PosizioneDi(a).Tipo == TipoPosizione.Diviso && DatiViste.PerPaura(p, a));
            int incerti = Visti.Incerti(p, id); // fermento 3c
            string altri = incerti > 0 ? $", {Frasi.IncertiQui(incerti)}" : "";
            dove.Add(Testo($"Si piegano {piegati}, divisi per paura {divisi}{altri}, su {abitanti.Count}.", "piccolo", "attenuato"));
            // T50: il conto della prossima settimana e il posto di polizia qui, con il suo stato (pulito, protetto, corrotto).
            if (Frasi.ContoDellaPaura(p, id) is string conto) dove.Add(Testo(conto, "piccolo"));
            if (Frasi.PostoAperto(p, out int posto) != null && posto == id) dove.Add(Testo(Frasi.EffettoPoliziaQui(p), "piccolo"));
        }

        private static void Influenze(VisualElement dove, Partita p, int id)
        {
            if (p.Settimana == 0) return;
            List<Freccia> frecce = DatiViste.Frecce(p, p.Settimana).Where(f => f.Da == id || f.A == id).ToList();
            dove.Add(Testo(Frasi.NomeVista(Vista.Influenze).ToUpperInvariant(), "sezione"));
            if (frecce.Count == 0)
            {
                dove.Add(Testo($"Nella settimana {p.Settimana} nessuna spinta tra questo isolato e gli altri.", "piccolo", "attenuato"));
                return;
            }

            foreach (Freccia f in frecce)
            {
                string verso = f.Chi == Tu ? "a te" : Frasi.NomeBreveRivale(p.Rivale) == "banda" ? "alla banda" : "al rivale";
                string chi = f.A == id ? $"Dall'isolato {f.Da}" : $"All'isolato {f.A}";
                dove.Add(Testo($"{chi}: {Frasi.EtichettaFreccia(f)} {verso}", "piccolo"));
            }

            if (frecce.Any(f => f.Parti.Any(x => x.Tipo == TipoSpinta.Passaparola)))
                dove.Add(Testo("Il passaparola si conta dal conoscente più ascoltato: è un'approssimazione.", "piccolo", "attenuato"));
        }

        private static void Legami(VisualElement dove, Partita p, int id, IReadOnlyList<string> nomi)
        {
            dove.Add(Testo(Frasi.NomeVista(Vista.Legami).ToUpperInvariant(), "sezione"));
            int cerchi = p.Quartiere.Isolati[id].Abitanti.Count(a => DatiViste.PassaparolaGiaArriva(p, a.Id));
            bool tutti = p.Quartiere.Isolati[id].Abitanti.All(a => p.PosizioneVista(a).Segue(Tu));
            dove.Add(Testo(tutti ? "Qui ti seguono tutti." : cerchi == 0 ? "Qui il passaparola verso di te non arriva ancora a nessuno."
                : $"Qui il passaparola verso di te arriva già a {cerchi} {(cerchi == 1 ? "persona" : "persone")} che non ti {(cerchi == 1 ? "segue" : "seguono")}.", "piccolo"));
            (int Abitante, int Altri)? stella = DatiViste.Stella(p, id);
            if (stella.HasValue) dove.Add(Testo(Frasi.SeLaConvinci(Frasi.Nome(nomi, stella.Value.Abitante), stella.Value.Altri), "piccolo"));
        }

        /// <summary>Nella scheda della persona, vista Legami: conoscenti, chi ti segue, ponti; cerchio e stella.</summary>
        public static void Abitante(VisualElement dove, Partita p, int id, Vista vista, IReadOnlyList<string> nomi)
        {
            if (vista != Vista.Legami) return;
            (int conosce, int tiSeguono, List<int> ponte) = DatiViste.Legami(p, id);
            dove.Add(Testo(Frasi.LegamiDi(conosce, tiSeguono, ponte), "piccolo"));
            if (DatiViste.PassaparolaGiaArriva(p, id)) dove.Add(Testo(Frasi.PassaparolaGiaArriva(tiSeguono), "piccolo"));
            int altri = DatiViste.PortaIlPassaparola(p, id);
            if (altri > 0) dove.Add(Testo(Frasi.SeLaConvinci(Frasi.Nome(nomi, id), altri), "piccolo"));
        }

        /// <summary>Senza selezione, sopra "Come si gioca": il riepilogo della vista per tutto il quartiere.</summary>
        public static void Quartiere(VisualElement dove, Partita p, Vista vista)
        {
            switch (vista)
            {
                case Vista.Influenze when p.Settimana > 0:
                {
                    List<Freccia> frecce = DatiViste.Frecce(p, p.Settimana);
                    dove.Add(Testo($"Settimana {p.Settimana}", "titolo"));
                    VisualElement tabella = Blocco("tabella");
                    Riga(tabella, "Spinto verso di te", Frasi.Punti(frecce.Where(f => f.Chi == Tu).Sum(f => f.Totale)));
                    Riga(tabella, $"Verso {Frasi.IlRivale(p.Rivale)}", Frasi.Punti(frecce.Where(f => f.Chi != Tu).Sum(f => f.Totale)));
                    foreach (Isolato b in p.Quartiere.Isolati)
                        foreach (IdFazione chi in new[] { Tu, IdFazione.Rivale })
                        {
                            (double finora, _) = DatiViste.DalParco(p, b.Id, chi);
                            if (finora >= 0.5)
                                Riga(tabella, $"Parco dell'isolato {b.Id}{(chi == Tu ? "" : $" ({Frasi.NomeBreveRivale(p.Rivale)})")}, finora", Frasi.Punti(finora));
                        }

                    dove.Add(tabella);
                    break;
                }
                case Vista.Consenso:
                {
                    var tuoi = p.Quartiere.Isolati.Where(b => DatiViste.Avviso(p, b.Id) != AvvisoConsenso.Nessuno).ToList();
                    if (tuoi.Count == 0) return;
                    dove.Add(Testo("Da tenere d'occhio", "titolo"));
                    foreach (Isolato b in tuoi)
                        dove.Add(Testo($"Isolato {b.Id}: {Frasi.AvvisoConsenso(DatiViste.Avviso(p, b.Id), p)}", "piccolo"));
                    break;
                }
                case Vista.Paura:
                {
                    if (DatiViste.NessunoFaPaura(p)) return;
                    dove.Add(Testo("Dove c'è più paura", "titolo"));
                    VisualElement tabella = Blocco("tabella");
                    foreach (Isolato b in p.Quartiere.Isolati.OrderByDescending(b => DatiViste.Media(p, b.Id, IdFazione.Rivale, Grandezza.Paura)).ThenBy(b => b.Id).Take(3))
                        Riga(tabella, $"Isolato {b.Id}", $"{System.Math.Round(DatiViste.Media(p, b.Id, IdFazione.Rivale, Grandezza.Paura)):0}");
                    dove.Add(tabella);
                    break;
                }
                case Vista.Soldi:
                {
                    PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
                    var tuoi = p.Quartiere.Isolati.Where(b => b.TenutoDa == Tu).ToList();
                    if (tuoi.Count == 0) return;
                    dove.Add(Testo("I tuoi isolati, dal più caro", "titolo"));
                    VisualElement tabella = Blocco("tabella");
                    foreach (Isolato b in tuoi.OrderBy(b => { (int e, int u) = DatiViste.SoldiDi(prev, b.Id); return e - u; }).ThenBy(b => b.Id))
                    {
                        (int e, int u) = DatiViste.SoldiDi(prev, b.Id);
                        Riga(tabella, $"Isolato {b.Id}", Frasi.Segno(e - u));
                    }

                    dove.Add(tabella);
                    dove.Add(Testo($"Stipendi a parte: {Frasi.Segno(-prev.Stipendi)}. Saldo {Frasi.SaldoBreve(prev)}.", "piccolo", "attenuato"));
                    break;
                }
                case Vista.Legami:
                {
                    int cerchi = p.Quartiere.Abitanti.Count(a => p.Quartiere.Isolati[a.Isolato].TenutoDa != Tu && DatiViste.PassaparolaGiaArriva(p, a.Id));
                    dove.Add(Testo("Da chi cominciare", "titolo"));
                    dove.Add(Testo($"Fuori dai tuoi isolati {cerchi} {(cerchi == 1 ? "persona ha" : "persone hanno")} già il passaparola verso di te (cerchio). Clic su una persona: solo i suoi legami.", "piccolo"));
                    break;
                }
            }
        }

        private static void Riga(VisualElement tabella, string nome, string valore)
        {
            VisualElement riga = Blocco("riga", "riga-vista");
            riga.Add(Testo(nome, "riga-vista-nome"));
            riga.Add(Testo(valore, "riga-vista-valore"));
            tabella.Add(riga);
        }
    }
}
