using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Fermento 6b: i tipi di avviso, dal piu' urgente.</summary>
    public enum TipoAvviso
    {
        /// <summary>T72: il tuo sospetto e' alto: quanto sale, da dove viene, quando arriva l'arresto.</summary>
        Sospetto,
        /// <summary>T59: al rivale manca un isolato per far partire il conto.</summary>
        RivaleAUnIsolato,
        /// <summary>T71: la settimana prossima il rivale, che ha meno isolati, riceve crediti (in alto: si vede sempre).</summary>
        RivaleSiRiorganizza,
        /// <summary>T59: in un isolato non suo il rivale ha almeno meta' delle persone che gli servono.</summary>
        RivaleVicinoAPrendere,
        /// <summary>T59: uomini suoi dove tu non hai nessuno e non hai fatto niente da 2 settimane.</summary>
        UominiSenzaDiTe,
        Crediti,
        IsolatoInPericolo,
        /// <summary>T71: il rivale e' alle strette: tra poche settimane lascia il quartiere.</summary>
        RivaleStaPerLasciare,
        Richiesta,
        /// <summary>T64: il poliziotto ha chiuso un occhio senza finestra: il clic mette in mano Denunciare il poliziotto.</summary>
        PoliziottoDaDenunciare,
        EdificioRotto,
        PostoVuoto,
        CantiereFinito
    }

    /// <summary>
    /// Un avviso: <see cref="Chiave"/> lo riconosce tra un ridisegno e l'altro (chiuso resta chiuso finche' la chiave
    /// non cambia); <see cref="Isolato"/> e' dove porta il clic.
    /// </summary>
    public sealed record Avviso(TipoAvviso Tipo, string Chiave, string Testo, int Isolato);

    /// <summary>
    /// Fermento 6b: le cose che aspettano una decisione o stanno per andare male, al massimo 5, le piu' urgenti prima.
    /// Non ripete la cronaca: dice solo cio' che e' vero adesso, e sparisce quando non lo e' piu' o quando lo chiudi.
    /// Con gli incerti nascosti conta come le targhe (chi vedi con te). C# puro, una istanza per partita. [inventata per il gioco]
    /// </summary>
    public sealed class Avvisi
    {
        public const int Massimo = 5;

        /// <summary>Una richiesta si segnala quando mancano al piu' queste settimane alla scadenza.</summary>
        public const int SettimanePerLaRichiesta = 2;

        /// <summary>T59: gli uomini del rivale si segnalano se non hai fatto niente nell'isolato da queste settimane (questa compresa).</summary>
        public const int SettimaneSenzaAzioni = 2;

        /// <summary>T72: da questo sospetto c'e' l'avviso (la soglia della retata).</summary>
        public static double SogliaSospetto(Partita p) => p.Parametri.SogliaRetata;

        /// <summary>T72: con l'arresto entro queste settimane l'avviso chiuso torna ogni settimana.</summary>
        public const int SettimaneUrgenti = 3;

        private const IdFazione Tu = IdFazione.Giocatore;
        private readonly HashSet<string> _chiusi = new HashSet<string>();

        public void Chiudi(Avviso avviso) => _chiusi.Add(avviso.Chiave);

        public List<Avviso> Calcola(Partita p, PrevisioneCrediti previsione)
        {
            var tutti = new List<Avviso>();
            int settimana = p.SettimanaInCorso;
            DoveSiDecideLaPartita(p, tutti);
            IlSospetto(p, tutti);

            if (previsione != null && previsione.NonPagati > 0)
                tutti.Add(new Avviso(TipoAvviso.Crediti, $"crediti:{settimana}", Frasi.AvvisoCrediti(previsione), -1));
            else if (previsione != null && previsione.UsciteNonPagate)
                tutti.Add(new Avviso(TipoAvviso.Crediti, $"uscite:{settimana}", Frasi.AvvisoUscite, -1));

            foreach (Isolato b in p.Quartiere.Isolati)
                if (DatiViste.Avviso(p, b.Id) == AvvisoConsenso.VicinoAllaSoglia)
                    tutti.Add(new Avviso(TipoAvviso.IsolatoInPericolo, $"pericolo:{b.Id}:{settimana}", Frasi.AvvisoPericolo(p, b.Id), b.Id));

            int casaSua = p.Fazione(IdFazione.Rivale).IsolatoDiPartenza; // T71
            if (p.RiorganizzazioneVicina) tutti.Add(new Avviso(TipoAvviso.RivaleSiRiorganizza, $"riorganizza:{settimana}", Frasi.AvvisoRiorganizzazione(p), casaSua));
            if (Frasi.StaPerLasciare(p)) tutti.Add(new Avviso(TipoAvviso.RivaleStaPerLasciare, "lascia", Frasi.RigaRivaleAlleStrette(p), casaSua));

            Richiesta r = p.RichiestaAperta(Tu);
            if (r != null && !r.Promessa && r.Scadenza - settimana <= SettimanePerLaRichiesta)
                tutti.Add(new Avviso(TipoAvviso.Richiesta, $"richiesta:{r.Isolato}:{r.Aperta}", Frasi.AvvisoRichiesta(p, r), r.Isolato));

            if (p.PoliziottoDaDenunciare && p.PostoDiPolizia(out int posto) != null) // T64
            {
                int quando = p.FattiSituazioni.LastOrDefault(f => f.Tipo == TipoFattoSituazione.PoliziottoSenzaFinestra)?.Settimana ?? 0;
                tutti.Add(new Avviso(TipoAvviso.PoliziottoDaDenunciare, $"poliziotto:{quando}", Frasi.AvvisoPoliziotto(p), posto));
            }

            foreach (Isolato b in p.Quartiere.Isolati)
            {
                // Rivale vivo 2: anche sabotato; l'edificio a chi tocca ripararlo (senza Sabotare: chi l'ha costruito, come prima).
                foreach (Edificio e in b.Edifici.Where(e => e.DaRiparare && p.RiparaChi(b, e, Tu)))
                    tutti.Add(new Avviso(TipoAvviso.EdificioRotto, $"rotto:{b.Id}:{e.Base}",
                        Frasi.AvvisoRotto(Frasi.NomeEdificio(e.Base), b.Id, e.Sabotato), b.Id));
                foreach (Attivita a in b.Attivita.Where(a => a.Di == Tu && a.DaRiparare))
                    tutti.Add(new Avviso(TipoAvviso.EdificioRotto, $"rotta:{a.Id}",
                        Frasi.AvvisoRotto(Frasi.NomeAttivita(a.Ramo, a.Livello), b.Id, a.Sabotata), b.Id));
            }

            foreach (Attivita a in p.TutteLeAttivita().Where(a => a.Di == Tu && a.Pronta(settimana) && !a.DaRiparare).OrderBy(a => a.Id))
            {
                int liberi = p.Posti(a.Ramo, a.LivelloPronto(settimana)) - a.Dipendenti.Count;
                if (liberi > 0)
                    tutti.Add(new Avviso(TipoAvviso.PostoVuoto, $"posto:{a.Id}:{a.LivelloPronto(settimana)}",
                        Frasi.AvvisoPosto(Frasi.NomeAttivita(a.Ramo, a.LivelloPronto(settimana)), a.Isolato, liberi), a.Isolato));
            }

            // Pronto da questa settimana: il cantiere e' finito allo scatto appena passato.
            foreach (Isolato b in p.Quartiere.Isolati)
            {
                foreach (Edificio e in b.Edifici.Where(e => e.Di == Tu && e.ProntoDa == settimana))
                    tutti.Add(new Avviso(TipoAvviso.CantiereFinito, $"pronto:{b.Id}:{e.Base}:{e.ProntoDa}", Frasi.AvvisoPronto(Frasi.NomeEdificio(e.Base), b.Id), b.Id));
                if (b.ParcoProntoDa == settimana && b.Parco(settimana) == StatoParco.Pronto && b.TenutoDa == Tu)
                    tutti.Add(new Avviso(TipoAvviso.CantiereFinito, $"parco:{b.Id}:{settimana}", Frasi.AvvisoPronto("Il parco", b.Id), b.Id));
            }

            return tutti.Where(a => !_chiusi.Contains(a.Chiave)).OrderBy(a => a.Tipo).Take(Massimo).ToList();
        }

        /// <summary>T72: chiuso, torna quando il sospetto sale di altri 10 punti, o ogni settimana se l'arresto e' vicino.</summary>
        private static void IlSospetto(Partita p, List<Avviso> tutti)
        {
            ContoSospetto c = p.ContoDelSospetto(Tu);
            if (c.Ora < SogliaSospetto(p)) return;
            string chiave = c.SettimaneAllArresto <= SettimaneUrgenti ? $"sospetto:arresto:{p.SettimanaInCorso}" : $"sospetto:{(int)(c.Ora / 10)}";
            int dove = p.Quartiere.Isolati.FirstOrDefault(b => ElencoAzioni.PizzoTuo(p, b.Id))?.Id ?? -1;
            tutti.Add(new Avviso(TipoAvviso.Sospetto, chiave, Frasi.AvvisoSospetto(p, c), dove));
        }

        /// <summary>
        /// T59: dove si decide la partita, solo con cio' che vedi. Gli isolati che il rivale puo' prendere sono tutti quelli che
        /// puo' raggiungere, mai quello vero del suo piano; le persone con lui si contano come sulla targa (gli incerti no).
        /// </summary>
        private static void DoveSiDecideLaPartita(Partita p, List<Avviso> tutti)
        {
            if (!p.Fazione(IdFazione.Rivale).InScena) return;
            int settimana = p.SettimanaInCorso;
            int suoi = p.IsolatiTenuti(IdFazione.Rivale);
            bool dominio = p.Impostazioni.SenzaScadenza && p.Parametri.RivaleDomina && p.IsolatiTenuti(Tu) == 0 && suoi == p.Parametri.IsolatiDominio - 1; // T71
            if (suoi == p.IsolatiDaTenere - 1 || dominio)
            {
                List<int> dove = DoveSiDecide.Raggiungibili(p);
                var tenuti = p.Quartiere.Isolati.Where(b => b.TenutoDa == IdFazione.Rivale).Select(b => b.Id);
                tutti.Add(new Avviso(TipoAvviso.RivaleAUnIsolato, $"auno:{string.Join(",", tenuti)}",
                    Frasi.AvvisoRivaleAUnIsolato(p, suoi, dove), dove.Count > 0 ? DoveSiDecide.PerLAvviso(p, dove).Nominati[0] : -1));
            }

            foreach (Isolato b in p.Quartiere.Isolati)
            {
                if (b.TenutoDa == IdFazione.Rivale) continue;
                int visti = DoveSiDecide.VisteCon(p, b.Id, IdFazione.Rivale), servono = DoveSiDecide.Servono(p, b.Id);
                if (visti < servono && 2 * visti >= servono)
                    tutti.Add(new Avviso(TipoAvviso.RivaleVicinoAPrendere, $"vicino:{b.Id}:{visti}", Frasi.AvvisoRivaleVicino(p, b.Id, visti, servono), b.Id));

                int uomini = b.Uomini(IdFazione.Rivale);
                if (uomini > 0 && DoveSiDecide.NonHaiNessuno(p, b.Id)
                    && DoveSiDecide.AzioniTueNellIsolato(p, b.Id, settimana - SettimaneSenzaAzioni + 1, settimana) == 0)
                    tutti.Add(new Avviso(TipoAvviso.UominiSenzaDiTe, $"uomini:{b.Id}:{settimana}", Frasi.AvvisoUominiSenzaDiTe(p, b.Id, uomini), b.Id));
            }
        }
    }
}
