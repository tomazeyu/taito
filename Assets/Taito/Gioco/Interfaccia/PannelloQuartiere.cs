using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// "Il quartiere" (T20): per te e per il rivale le caselle dell'obiettivo (isolati tenuti) e le settimane di fila (§5.1).
    /// La legenda dei colori sta a destra senza selezione e nella guida.
    /// </summary>
    public sealed class PannelloQuartiere
    {
        private readonly VisualElement _contenuto;

        public PannelloQuartiere(VisualElement colonna)
        {
            colonna.Add(Testo("IL QUARTIERE", "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        public void Ridisegna(Partita p)
        {
            _contenuto.Clear();
            ParametriSimulazione par = p.Parametri;

            _contenuto.Add(Testo(Frasi.RigaQuartiere(p), "piccolo")); // T62
            if (p.TipoDiPartenza != TipoPartenza.Attivista) _contenuto.Add(Testo(Frasi.RigaPartenza(p), "piccolo")); // T63
            _contenuto.Add(Testo(Frasi.ObiettivoDelQuartiere(p), "piccolo"));
            if (p.Impostazioni.SenzaScadenza)
            {
                SenzaScadenza(p);
                return;
            }

            _contenuto.Add(Caselle(Colori.TuSeguaci, "Tu", p.IsolatiTenuti(IdFazione.Giocatore), p.Fazione(IdFazione.Giocatore).SettimaneInVantaggio, par));
            _contenuto.Add(Caselle(Colori.RivaleSeguaci, Frasi.NomeRivale(p.Rivale), p.IsolatiTenuti(IdFazione.Rivale), p.Fazione(IdFazione.Rivale).SettimaneInVantaggio, par));
        }

        /// <summary>
        /// T71: nove caselle a testa, le tue con il traguardo segnato a 3, 5 e 7 (un tassello giallo, pieno quando e' raggiunto);
        /// il conto delle settimane compare solo quando parte.
        /// </summary>
        private void SenzaScadenza(Partita p)
        {
            Nove(p, IdFazione.Giocatore, "Tu", Colori.TuSeguaci);
            string riga = Frasi.RigaTraguardo(p);
            if (riga.Length > 0) _contenuto.Add(Testo(riga, "piccolo", "attenuato", "riga-traguardo"));
            if (!p.Fazione(IdFazione.Rivale).InScena)
            {
                _contenuto.Add(Testo($"{Frasi.NomeRivale(p.Rivale)}: non è più nel quartiere.", "piccolo", "attenuato"));
                return;
            }

            Nove(p, IdFazione.Rivale, Frasi.NomeRivale(p.Rivale), Colori.RivaleSeguaci);
            string strette = Frasi.RigaRivaleAlleStrette(p);
            if (strette.Length > 0) _contenuto.Add(Testo(strette, "piccolo", "attenuato"));
        }

        private void Nove(Partita p, IdFazione chi, string nome, UnityEngine.Color colore)
        {
            bool tu = chi == IdFazione.Giocatore;
            int isolati = p.IsolatiTenuti(chi), diFila = p.Fazione(chi).SettimaneInVantaggio;
            VisualElement blocco = Blocco("obiettivo");
            VisualElement testa = Blocco("riga", "riga-centrata");
            testa.Add(Testo(nome, "obiettivo-nome"));
            testa.Add(Testo(diFila > 0 ? $"tutti: settimana {diFila} di {p.Parametri.SettimanePerVittoria}" : Frasi.Isolati(isolati), "piccolo"));
            blocco.Add(testa);
            VisualElement riga = Blocco("riga", "nove-caselle");
            for (int i = 0; i < p.IsolatiDaTenere; i++)
            {
                VisualElement posto = Blocco("posto-casella");
                VisualElement casella = Blocco("casella");
                casella.style.borderTopColor = casella.style.borderBottomColor = casella.style.borderLeftColor = casella.style.borderRightColor = colore;
                if (i < isolati) casella.style.backgroundColor = colore;
                posto.Add(casella);
                if (tu && System.Linq.Enumerable.Contains(Partita.IsolatiDeiTraguardi, i + 1))
                {
                    VisualElement tassello = Blocco("tassello-traguardo");
                    tassello.EnableInClassList("raggiunto", p.TraguardoRaggiunto(i + 1) > 0);
                    posto.Add(tassello);
                }

                riga.Add(posto);
            }

            blocco.Add(riga);
            _contenuto.Add(blocco);
        }

        /// <summary>Nome, una casella per ogni isolato dell'obiettivo (piena se tenuto), isolati e settimane di fila.</summary>
        private static VisualElement Caselle(UnityEngine.Color colore, string chi, int isolati, int diFila, ParametriSimulazione par)
        {
            VisualElement blocco = Blocco("obiettivo");
            VisualElement riga = Blocco("riga", "riga-centrata");
            riga.Add(Testo(chi, "obiettivo-nome"));
            for (int i = 0; i < par.IsolatiPerVittoria; i++)
            {
                VisualElement casella = Blocco("casella");
                casella.style.borderTopColor = casella.style.borderBottomColor = casella.style.borderLeftColor = casella.style.borderRightColor = colore;
                if (i < isolati) casella.style.backgroundColor = colore;
                riga.Add(casella);
            }

            riga.Add(Testo(isolati > par.IsolatiPerVittoria ? $"+{isolati - par.IsolatiPerVittoria}" : "", "piccolo"));
            blocco.Add(riga);
            blocco.Add(Testo(isolati == 1 ? $"1 isolato · di fila {diFila} di {par.SettimanePerVittoria}"
                : $"{isolati} isolati · di fila {diFila} di {par.SettimanePerVittoria}", "piccolo", "attenuato"));
            return blocco;
        }

        private static VisualElement RigaFazione(UnityEngine.Color colore, string chi, int isolati)
        {
            VisualElement riga = Blocco("riga", "riga-fazione");
            riga.Add(Quadratino(colore, "quadratino-legenda"));
            riga.Add(Testo(chi, "riga-fazione-nome"));
            riga.Add(Testo(isolati == 1 ? "1 isolato" : $"{isolati} isolati", "riga-fazione-valore"));
            return riga;
        }

        /// <summary>Le persone della legenda (T22) e la staccionata, ogni riga con il suo disegno.</summary>
        public static void RigheLegenda(VisualElement colonna, string classe, ParametriSimulazione par = null)
        {
            bool legno = MappaDiLegno.Accesa;
            for (int i = 0; i < AspettoPersona.Legenda.Length; i++)
            {
                VisualElement riga = Blocco("riga", "riga-legenda");
                riga.Add(new IconaPersona(AspettoPersona.Legenda[i]));
                riga.Add(Testo(legno ? Frasi.LegendaLegno[i] : Frasi.Legenda[i], classe));
                colonna.Add(riga);
            }

            if (legno) RigheDelLegno(colonna, classe); // paese di legno: i ruoli sulla persona e i simboli sopra la testa

            VisualElement staccionata = Blocco("riga", "riga-legenda");
            staccionata.Add(new IconaStaccionata());
            staccionata.Add(Testo(Frasi.LegendaStaccionata, classe));
            colonna.Add(staccionata);

            Riga(colonna, new IconaSede(), Frasi.LegendaSede, classe);
            Riga(colonna, new IconaArco(false), MappaDiLegno.Accesa ? Frasi.LegendaPerle : Frasi.LegendaArcoPieno, classe);
            Riga(colonna, new IconaArco(true), MappaDiLegno.Accesa ? Frasi.LegendaRombi : Frasi.LegendaArcoTratteggiato, classe);

            // T35: il parco (prato con il bordo di ghiaia) e il nastro sottile della sua voce.
            VisualElement prato = Blocco("quadratino-legenda", "legenda-parco");
            Riga(colonna, prato, Frasi.LegendaParco, classe);
            var voce = new IconaArco(false);
            voce.style.opacity = ArchiEFumetti.OpacitaVoce;
            Riga(colonna, voce, Frasi.LegendaVoce, classe);

            // T48: l'aspetto dell'isolato, trascurato e curato.
            if (par != null && par.QualitaEMerito)
            {
                Riga(colonna, Blocco("quadratino-legenda", "legenda-trascurato"), Frasi.LegendaTrascurato, classe);
                Riga(colonna, Blocco("quadratino-legenda", "legenda-curato"), Frasi.LegendaCurato, classe);
            }

            // Parte 4: gli edifici in fondo all'isolato (bianco con la croce verde come l'ambulatorio).
            if (par != null && MenuDelLotto.ConLotti(par)) Riga(colonna, Blocco("quadratino-legenda", "legenda-edificio"), par.CaselleEPiccoli ? Frasi.LegendaCaselle : Frasi.LegendaEdifici, classe);
            // T59: i segni del rivale sulla mappa che prima andavano chiesti.
            if (par != null && par.Ascoltare)
            {
                Riga(colonna, new FrecciaGiu(), Frasi.LegendaFreccia, classe);
                if (!legno) Riga(colonna, Blocco("quadratino-legenda", "legenda-rombo"), Frasi.LegendaRombo, classe);
            }

            if (par != null && par.PianoDelRivale)
            {
                VisualElement anello = Blocco("icona-mossa-rivale", "legenda-anello-rivale");
                anello.Add(new Icona(TipoAzione.Intimidire));
                Riga(colonna, anello, Frasi.LegendaAnelloRivale, classe);
                Label dubbio = Testo("?", "targa-dubbio", "legenda-dubbio");
                Riga(colonna, dubbio, Frasi.LegendaDubbio, classe);
            }

            if (par != null && par.RichiestePossibili)
            {
                VisualElement richiesta = Blocco("riga", "riga-centrata", "targa-richiesta");
                var icona = new Icona(TipoAzione.ParcoConIVicini);
                icona.AddToClassList("targa-icona");
                richiesta.Add(icona);
                richiesta.Add(Testo(Frasi.SettimaneBrevi(8), "targa-richiesta-settimane"));
                Riga(colonna, richiesta, Frasi.LegendaRichiesta, classe);
            }

            // T50: il posto di polizia corrotto, con il lampeggiante spento.
            if (par != null && par.PoliziaPossibile && par.CorromperePossibile)
                Riga(colonna, Blocco("quadratino-legenda", "legenda-polizia-corrotta"), Frasi.LegendaPoliziaCorrotta, classe);
        }

        /// <summary>Paese di legno: i segni del ruolo sulla persona, poi i simboli sopra la testa, una riga ciascuno.</summary>
        private static void RigheDelLegno(VisualElement colonna, string classe)
        {
            Tinta n = Tinta.Nessuno, tu = Tinta.TuSeguaci;
            var ruoli = new (ChiavePersona Chiave, string Testo)[]
            {
                (new ChiavePersona(n, n, null, Posa.Dritta, IdFazione.Giocatore, null, false, false, false, false, 0), Frasi.LegendaGrembiule),
                (new ChiavePersona(n, n, null, Posa.Dritta, null, IdFazione.Rivale, false, false, false, false, 0), Frasi.LegendaBorsa),
                (new ChiavePersona(n, n, null, Posa.Dritta, null, null, true, false, false, false, 0), Frasi.LegendaPaglia),
                (new ChiavePersona(tu, tu, null, Posa.Dritta, null, null, false, true, false, false, 0), Frasi.LegendaCartellina),
                (new ChiavePersona(tu, tu, null, Posa.Dritta, null, null, false, false, true, false, 0), Frasi.LegendaGiornale),
                (new ChiavePersona(Tinta.RivaleSeguaci, Tinta.RivaleSeguaci, null, Posa.Dritta, null, null, false, false, false, true, 0), Frasi.LegendaCoppola)
            };
            foreach ((ChiavePersona chiave, string testo) in ruoli)
                Riga(colonna, new IconaPersona(new Aspetto(chiave.Meta, chiave.AltraMeta, null, false), chiave), testo, classe);

            colonna.Add(Testo(Frasi.TitoloSimboli, classe, "attenuato"));
            foreach ((SegnoPersona segno, string testo) in Frasi.LegendaSimboli) Riga(colonna, new IconaSimbolo(segno), testo, classe);
        }

        private static void Riga(VisualElement colonna, VisualElement icona, string testo, string classe)
        {
            VisualElement riga = Blocco("riga", "riga-legenda");
            riga.Add(icona);
            riga.Add(Testo(testo, classe));
            colonna.Add(riga);
        }

        /// <summary>La legenda dei colori: per chi guarda la mappa la prima volta.</summary>
        public static void Legenda(VisualElement colonna, ParametriSimulazione par = null)
        {
            colonna.Add(Testo("LEGENDA", "sezione"));
            RigheLegenda(colonna, "piccolo", par);

            colonna.Add(Testo(Frasi.LegendaBlocchi, "piccolo", "attenuato"));
        }
    }
}
