using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Fermento 6b: i tipi di avviso, dal piu' urgente.</summary>
    public enum TipoAvviso
    {
        Crediti,
        IsolatoInPericolo,
        Richiesta,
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

        private const IdFazione Tu = IdFazione.Giocatore;
        private readonly HashSet<string> _chiusi = new HashSet<string>();

        public void Chiudi(Avviso avviso) => _chiusi.Add(avviso.Chiave);

        public List<Avviso> Calcola(Partita p, PrevisioneCrediti previsione)
        {
            var tutti = new List<Avviso>();
            int settimana = p.SettimanaInCorso;

            if (previsione != null && previsione.NonPagati > 0)
                tutti.Add(new Avviso(TipoAvviso.Crediti, $"crediti:{settimana}", Frasi.AvvisoCrediti(previsione), -1));
            else if (previsione != null && previsione.UsciteNonPagate)
                tutti.Add(new Avviso(TipoAvviso.Crediti, $"uscite:{settimana}", Frasi.AvvisoUscite, -1));

            foreach (Isolato b in p.Quartiere.Isolati)
                if (DatiViste.Avviso(p, b.Id) == AvvisoConsenso.VicinoAllaSoglia)
                    tutti.Add(new Avviso(TipoAvviso.IsolatoInPericolo, $"pericolo:{b.Id}:{settimana}", Frasi.AvvisoPericolo(p, b.Id), b.Id));

            Richiesta r = p.RichiestaAperta(Tu);
            if (r != null && !r.Promessa && r.Scadenza - settimana <= SettimanePerLaRichiesta)
                tutti.Add(new Avviso(TipoAvviso.Richiesta, $"richiesta:{r.Isolato}:{r.Aperta}", Frasi.AvvisoRichiesta(p, r), r.Isolato));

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
    }
}
