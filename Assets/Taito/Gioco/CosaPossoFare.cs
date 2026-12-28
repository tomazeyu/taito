using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T59: una mossa che puoi fare adesso contro cio' che il rivale sta facendo. <see cref="Riga"/> va nel pannello, con
    /// costo e perche'; <see cref="Dettaglio"/> nel riquadro al passaggio (l'anteprima del nucleo). Il clic prende in mano
    /// <see cref="Tipo"/>; per la Tratta apre la proposta, per il posto di polizia seleziona l'isolato (si costruisce da una casella).
    /// </summary>
    public sealed record MossaPossibile(TipoAzione Tipo, Azione Azione, int? Isolato, string Riga, string Dettaglio);

    /// <summary>
    /// T59, "Che cosa posso fare": al massimo <see cref="Massimo"/> mosse possibili adesso (solo quelle che <c>PuoFare</c>
    /// accetta) contro il piano del rivale. Con un informatore contro l'isolato del piano; senza, per tutti gli isolati della
    /// voce allo stesso modo: l'ordine dipende solo da cio' che vedi, mai da quale isolato e' il vero. Niente Difesa che
    /// sarebbe respinta, niente proposta che verrebbe rifiutata di sicuro. C# puro. [inventata per il gioco]
    /// </summary>
    public static class CosaPossoFare
    {
        public const int Massimo = 3;
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        /// <summary>Gli isolati contro cui: con un informatore quello del piano, senza quelli della voce (uno o due, per id).</summary>
        public static IReadOnlyList<int> Bersagli(Partita p)
        {
            if (!p.Fazione(Lui).InScena) return Array.Empty<int>();
            if (Targhe.IsolatoVero(p) is int vero) return new[] { vero };
            return Targhe.IsolatiPuntati(p);
        }

        public static List<MossaPossibile> Calcola(Partita p, IReadOnlyList<string> nomi = null)
        {
            var scelte = new List<MossaPossibile>();
            IReadOnlyList<int> bersagli = Bersagli(p);
            if (bersagli.Count == 0 || p.Esito != EsitoPartita.InCorso) return scelte;

            // Ogni isolato ha le sue mosse, nello stesso ordine per tutti: si prende la prima di ciascuno a turno (per id),
            // cosi' con due isolati nessuno dei due prende tutti i posti e l'ordine non dice quale e' il vero.
            var perIsolato = new List<Queue<MossaPossibile>>();
            foreach (int b in bersagli)
            {
                var mosse = new Queue<MossaPossibile>();
                foreach (MossaPossibile m in DellIsolato(p, b, nomi))
                    if (m != null) mosse.Enqueue(m);
                perIsolato.Add(mosse);
            }

            if (!p.HaUnInformatore) Aggiungi(scelte, Ascoltare(p, bersagli.Count));
            Giro(scelte, perIsolato);
            Aggiungi(scelte, Denunciare(p));
            Aggiungi(scelte, Tratta(p, bersagli));
            while (scelte.Count < Massimo && perIsolato.Exists(q => q.Count > 0)) Giro(scelte, perIsolato);
            return scelte;
        }

        /// <summary>Le mosse su un isolato, dalla piu' utile: contro la banda prima quelle contro gli uomini.</summary>
        private static IEnumerable<MossaPossibile> DellIsolato(Partita p, int b, IReadOnlyList<string> nomi)
        {
            yield return Difesa(p, b);
            yield return PortareVia(p, b);
            yield return Assemblea(p, b);
            yield return AiutareOParlare(p, b, nomi);
            yield return Polizia(p, b);
        }

        private static void Giro(List<MossaPossibile> scelte, List<Queue<MossaPossibile>> perIsolato)
        {
            foreach (Queue<MossaPossibile> q in perIsolato)
                if (q.Count > 0) Aggiungi(scelte, q.Dequeue());
        }

        private static void Aggiungi(List<MossaPossibile> scelte, MossaPossibile m)
        {
            if (m != null && scelte.Count < Massimo) scelte.Add(m);
        }

        private static string Dove(int b) => $"isolato {b}";

        private static MossaPossibile Con(Partita p, TipoAzione tipo, Azione azione, int? isolato, string titolo, string perche)
        {
            Anteprima a = p.Anteprima(azione);
            if (!a.Possibile) return null;
            string riga = $"{titolo} ({Frasi.Costo(a.Tempo, a.Denaro)}): {perche}";
            return new MossaPossibile(tipo, azione, isolato, riga, Frasi.TotaleAnteprima(a, azione, p));
        }

        private static MossaPossibile Ascoltare(Partita p, int isolati)
        {
            foreach (Abitante ab in p.Quartiere.Abitanti)
            {
                var azione = new Azione(Tu, TipoAzione.Ascoltare, ab.Id);
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue;
                string perche = isolati == 2
                    ? "un informatore ti dice quale dei due isolati vuole davvero, e i suoi crediti."
                    : "un informatore ti dice il suo piano esatto e i suoi crediti.";
                return Con(p, TipoAzione.Ascoltare, azione, null, Frasi.NomeBreve(TipoAzione.Ascoltare), perche);
            }

            return null;
        }

        private static MossaPossibile Difesa(Partita p, int b)
        {
            if (p.Rivale != TipoRivale.BandaDelMercato) return null; // solo la banda intimidisce e punisce
            var azione = new Azione(Tu, TipoAzione.OrganizzareLaDifesa, b);
            if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) return null;
            Anteprima a = p.Anteprima(azione);
            if (a.Difesa == null || a.Difesa.Respinta) return null; // T59: mai una Difesa che sarebbe respinta
            int fino = a.Difesa.DifesoFinoA;
            return Con(p, TipoAzione.OrganizzareLaDifesa, azione, b, $"Difesa, {Dove(b)}",
                $"niente intimidazioni né punizioni lì fino alla settimana {fino}.");
        }

        private static MossaPossibile Assemblea(Partita p, int b)
        {
            var azione = new Azione(Tu, TipoAzione.Assemblea, b);
            if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) return null;
            Anteprima a = p.Anteprima(azione);
            (int persone, double sostegno, int nuovi) = Sostegno(a);
            if (sostegno < 0.5) return null;
            string seguono = nuovi == 1 ? ", 1 comincia a seguirti" : nuovi > 1 ? $", {nuovi} cominciano a seguirti" : "";
            return Con(p, TipoAzione.Assemblea, azione, b, $"Assemblea, {Dove(b)}",
                $"sostegno a te {Frasi.ConSegno(sostegno)} a {Frasi.Persone(persone)}{seguono}: più gente con te, meno con {Frasi.IlRivale(p.Rivale)}.");
        }

        /// <summary>Aiutare (o, se non si puo', Parlare) chi nell'isolato e' piu' vicino a seguirti: lo vedi, non ti segue gia'.</summary>
        private static MossaPossibile AiutareOParlare(Partita p, int b, IReadOnlyList<string> nomi)
        {
            Abitante scelto = null;
            double quota = -1;
            foreach (Abitante ab in p.Quartiere.Isolati[b].Abitanti)
            {
                if (p.Incerto(ab) || p.PosizioneVista(ab).Segue(Tu)) continue;
                double q = ab.Sostegno(Tu) / p.Parametri.SogliaSegue;
                if (q > quota) // a pari quota il primo per id
                {
                    quota = q;
                    scelto = ab;
                }
            }

            if (scelto == null) return null;
            foreach (TipoAzione tipo in new[] { TipoAzione.Aiutare, TipoAzione.Parlare })
            {
                var azione = new Azione(Tu, tipo, scelto.Id);
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue;
                Anteprima a = p.Anteprima(azione);
                (int _, double sostegno, int nuovi) = Sostegno(a);
                if (sostegno < 0.5) continue;
                string nome = Frasi.Nome(nomi, scelto.Id);
                string poi = nuovi > 0 ? ", e comincia a seguirti" : "";
                return Con(p, tipo, azione, b, $"{Frasi.NomeBreve(tipo)} {nome}, {Dove(b)}",
                    $"è chi è più vicino a seguirti lì: sostegno {Frasi.ConSegno(sostegno)} in tutto{poi}.");
            }

            return null;
        }

        private static MossaPossibile PortareVia(Partita p, int b)
        {
            int uomini = p.Quartiere.Isolati[b].Uomini(Lui);
            if (uomini == 0) return null;
            var azione = new Azione(Tu, TipoAzione.PortareViaUnUomo, b);
            if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) return null;
            Anteprima a = p.Anteprima(azione);
            double riesce = a.Tiro?.Probabilita ?? 1;
            if (riesce <= 0) return null;
            return Con(p, TipoAzione.PortareViaUnUomo, azione, b, $"{Frasi.NomeBreve(TipoAzione.PortareViaUnUomo)}, {Dove(b)}",
                $"lì ha {Frasi.Uomini(uomini)}; riesce con probabilità {Frasi.Percento(riesce)}.");
        }

        private static MossaPossibile Denunciare(Partita p)
        {
            foreach (Abitante ab in p.Quartiere.Abitanti)
            {
                var azione = new Azione(Tu, TipoAzione.Denunciare, ab.Id);
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue;
                return Con(p, TipoAzione.Denunciare, azione, null, Frasi.NomeBreve(TipoAzione.Denunciare), Frasi.PercheDenunciare(p));
            }

            return null;
        }

        /// <summary>Lasciare l'isolato minacciato, se e' tuo e si puo' chiedere; altrimenti una tregua. Mai se rifiuterebbe di sicuro.</summary>
        private static MossaPossibile Tratta(Partita p, IReadOnlyList<int> bersagli)
        {
            if (!p.Parametri.Trattare) return null;
            var proposte = new List<Azione>();
            foreach (int b in bersagli) proposte.Add(Azione.Tratta(Tu, TipoProposta.Lasciare, 0, b));
            proposte.Add(Azione.Tratta(Tu, TipoProposta.Tregua));
            foreach (Azione azione in proposte)
            {
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue;
                PrevisioneTrattativa previsione = p.Prevedi(azione);
                if (previsione.Probabilita <= 0) continue;
                string cosa = azione.Proposta == TipoProposta.Lasciare
                    ? $"proponi di lasciare l'isolato {azione.Bersaglio}"
                    : "proponi una tregua";
                return Con(p, TipoAzione.Trattare, azione, azione.Proposta == TipoProposta.Lasciare ? azione.Bersaglio : (int?)null,
                    "Tratta", $"{cosa}; accetta con probabilità {Frasi.Percento(previsione.Probabilita)}.");
            }

            return null;
        }

        private static MossaPossibile Polizia(Partita p, int b)
        {
            if (p.Rivale != TipoRivale.BandaDelMercato) return null; // serve contro la paura
            for (int casella = 0; casella < 4; casella++)
            {
                Azione azione = Azione.Costruisci(Tu, TipoAzione.PostoDiPolizia, b, casella);
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue;
                return Con(p, TipoAzione.PostoDiPolizia, azione, b, $"Posto di polizia, {Dove(b)}",
                    Frasi.PercheLaPolizia(p));
            }

            return null;
        }

        /// <summary>Dall'anteprima: persone toccate, sostegno verso di te in tutto, quanti cominciano a seguirti.</summary>
        private static (int Persone, double Sostegno, int Nuovi) Sostegno(Anteprima a)
        {
            double sostegno = 0;
            var persone = new HashSet<int>();
            foreach (Variazione v in a.Variazioni)
            {
                if (v.Fazione != Tu || v.Grandezza != Grandezza.Sostegno) continue;
                sostegno += v.Quantita;
                persone.Add(v.IdAbitante);
            }

            int nuovi = 0;
            foreach (CambioDiPosizione c in a.Cambi)
                if (c.Dopo.Segue(Tu) && !c.Prima.Segue(Tu)) nuovi++;
            return (persone.Count, sostegno, nuovi);
        }
    }
}
