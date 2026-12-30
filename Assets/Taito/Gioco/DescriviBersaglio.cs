using System;
using System.Linq;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Il riquadro al passaggio del mouse. Con un'azione in mano su un bersaglio valido, <see cref="Effetto"/> e' il
    /// totale dell'anteprima esatta del nucleo (T29, soluzione definitiva di T19) e <see cref="Anteprima"/> la porta
    /// alla mappa per i numeri sopra le teste; <see cref="Rischio"/> resta a parole.
    /// </summary>
    /// <remarks>T32: <see cref="Avviso"/>, se c'e', va subito sotto il titolo nel colore dei rischi (la Difesa respinta).</remarks>
    public sealed record Descrizione(string Titolo, IReadOnlyList<string> Righe, string Effetto, string Rischio, string Rifiuto,
        Anteprima Anteprima = null, string Avviso = null);

    /// <summary>La grandezza di una persona piu' vicina alla sua soglia di posizione.</summary>
    public readonly struct SogliaVicina
    {
        public SogliaVicina(Grandezza grandezza, IdFazione fazione, double valore, double soglia)
        {
            Grandezza = grandezza;
            Fazione = fazione;
            Valore = valore;
            Soglia = soglia;
        }

        public Grandezza Grandezza { get; }
        public IdFazione Fazione { get; }
        public double Valore { get; }
        public double Soglia { get; }
    }

    /// <summary>Che cosa dire di una persona o di un isolato sotto il mouse. C# puro; soglie solo da Parametri.</summary>
    public static class DescriviBersaglio
    {
        /// <summary>
        /// Sostegno contro <see cref="ParametriSimulazione.SogliaSegue"/> e paura contro
        /// <see cref="ParametriSimulazione.SogliaSiPiega"/>, verso te e verso il rivale: vince la distanza minore;
        /// a parita', prima te, prima il sostegno. Con tutti i valori a 0 vale il sostegno verso di te (T20).
        /// </summary>
        public static SogliaVicina PiuVicina(Abitante a, ParametriSimulazione p)
        {
            var candidati = new[]
            {
                new SogliaVicina(Grandezza.Sostegno, IdFazione.Giocatore, a.Sostegno(IdFazione.Giocatore), p.SogliaSegue),
                new SogliaVicina(Grandezza.Paura, IdFazione.Giocatore, a.Paura(IdFazione.Giocatore), p.SogliaSiPiega),
                new SogliaVicina(Grandezza.Sostegno, IdFazione.Rivale, a.Sostegno(IdFazione.Rivale), p.SogliaSegue),
                new SogliaVicina(Grandezza.Paura, IdFazione.Rivale, a.Paura(IdFazione.Rivale), p.SogliaSiPiega)
            };

            SogliaVicina migliore = candidati[0];
            if (Array.TrueForAll(candidati, c => c.Valore == 0)) return migliore;
            foreach (SogliaVicina c in candidati)
                if (Math.Abs(c.Valore - c.Soglia) < Math.Abs(migliore.Valore - migliore.Soglia)) migliore = c;
            return migliore;
        }

        /// <summary>
        /// Un diviso sta con te e col rivale insieme e non conta per nessuno (T20). Dice che cosa del rivale
        /// deve scendere perche' conti per te, con i valori veri e le soglie di Parametri. Null se non e' diviso.
        /// </summary>
        public static string PercheDiviso(Abitante a, Partita p)
        {
            if (p.PosizioneVista(a).Tipo != TipoPosizione.Diviso) return null;
            string distanza = ChiConvinceDiPiu(a, p);
            if (distanza != null) return distanza;
            ParametriSimulazione par = p.Parametri;
            var manca = new List<string>();
            double sostegno = a.Sostegno(IdFazione.Rivale), paura = a.Paura(IdFazione.Rivale);
            if (sostegno >= par.SogliaSegue)
                manca.Add($"{Frasi.Minuscola(Frasi.SostegnoAlRivale(p.Rivale))} {Frasi.Intero(sostegno)}, deve scendere sotto {Frasi.Intero(par.SogliaSegue)}");
            if (paura >= par.SogliaSiPiega)
                manca.Add($"{Frasi.Minuscola(Frasi.PauraDelRivale(p.Rivale))} {Frasi.Intero(paura)}, deve scendere sotto {Frasi.Intero(par.SogliaSiPiega)}");
            return $"Non conta ancora per te: {string.Join("; ", manca)}.{ConLaDifesa(a, p)}";
        }

        /// <summary>
        /// T36: contro l'attivista rivale, chi ha sostegno almeno SogliaSegue verso tutti e due segue chi ha almeno
        /// DistanzaPerSeguire punti in piu'. Dice chi segue e di quanto, o quanti punti mancano; null negli altri casi.
        /// I punti si arrotondano verso chi non segue: mai "15 punti" per chi ne ha 14,6.
        /// </summary>
        public static string ChiConvinceDiPiu(Abitante a, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            if (!par.SiSegueChiConvinceDiPiu || p.Rivale == TipoRivale.BandaDelMercato || !p.Fazione(IdFazione.Rivale).InScena)
                return null;
            double tu = a.Sostegno(IdFazione.Giocatore), lui = a.Sostegno(IdFazione.Rivale);
            if (tu < par.SogliaSegue || lui < par.SogliaSegue) return null;

            double distanza = tu - lui;
            if (distanza >= par.DistanzaPerSeguire)
                return $"Ti segue: ti sostiene {Math.Floor(distanza):0} punti più {Frasi.DelRivale(p.Rivale)}.";
            if (-distanza >= par.DistanzaPerSeguire)
                return $"Segue {Frasi.IlRivale(p.Rivale)}: lo sostiene {Math.Floor(-distanza):0} punti più di te.";
            int mancano = Math.Max(1, (int)Math.Ceiling(par.DistanzaPerSeguire - distanza - 1e-9));
            return $"Diviso: gliene mancano {mancano} per seguirti. Segue chi ha almeno {Frasi.Intero(par.DistanzaPerSeguire)} punti di sostegno più dell'altro.";
        }

        /// <summary>
        /// T21: la Difesa abbassa la paura del rivale a chi ti sostiene (sostegno almeno SogliaSegue), divisi compresi.
        /// Si nomina solo per chi ne e' toccato: dice se una Difesa basta a sbloccarlo (sostegno al rivale sotto
        /// SogliaSegue e paura, tolto CaloPauraDifesa, sotto SogliaSiPiega) o perche' da sola non basta.
        /// </summary>
        private static string ConLaDifesa(Abitante a, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            if (a.Sostegno(IdFazione.Giocatore) < par.SogliaSegue) return "";
            double paura = a.Paura(IdFazione.Rivale), dopo = Math.Max(0, paura - par.CaloPauraDifesa);
            bool sostegnoAlRivale = a.Sostegno(IdFazione.Rivale) >= par.SogliaSegue;
            if (!sostegnoAlRivale && dopo < par.SogliaSiPiega)
                return $" Una Difesa nell'isolato abbassa la paura di {Frasi.Intero(par.CaloPauraDifesa)}: basta per farti seguire.";
            if (sostegnoAlRivale)
                return " Una Difesa da sola non basta: non tocca il sostegno al rivale.";
            return $" Una Difesa da sola non basta: la paura scenderebbe a {Frasi.Intero(dopo)}.";
        }

        /// <summary>
        /// Persona o isolato sotto il mouse; con un'azione in mano anche effetto e rischio, o il motivo del rifiuto.
        /// Con un'azione sull'isolato, una persona vale per il suo isolato (come il clic).
        /// </summary>
        /// <param name="prima">Fermento 2f: con Far incontrare, la prima persona gia' scelta.</param>
        public static Descrizione Di(Partita p, int? abitante, int? isolato, IReadOnlyList<string> nomi, TipoAzione? inMano, int? prima = null)
        {
            if (inMano.HasValue && ElencoAzioni.SuIsolatoDa(inMano.Value) && abitante.HasValue)
            {
                isolato = p.Quartiere.Abitanti[abitante.Value].Isolato;
                abitante = null;
            }

            Descrizione base_;
            int id;
            bool suIsolato;
            if (abitante.HasValue)
            {
                id = abitante.Value;
                suIsolato = false;
                Abitante a = p.Quartiere.Abitanti[id];
                bool incerto = p.Incerto(a); // fermento 3c: niente valori veri verso di te
                string titolo = incerto ? $"{Frasi.Nome(nomi, id)}: {Frasi.Minuscola(Frasi.IncertoTitolo)} (?)"
                    : $"{Frasi.Nome(nomi, id)} {Frasi.Minuscola(Frasi.Posizione(p.PosizioneVista(a), p.Rivale))}";
                var righe = new List<string> { incerto ? Frasi.SostegnoDellIncerto(p, a) : Frasi.Soglia(PiuVicina(a, p.Parametri), p.Rivale) };
                string diviso = incerto ? null : PercheDiviso(a, p) ?? ChiConvinceDiPiu(a, p);
                if (diviso != null) righe.Add(diviso);
                if (Frasi.InformatoreQui(p, a) is string informatore) righe.Add(informatore); // rivale vivo 3
                base_ = new Descrizione(titolo, righe, null, null, null);
            }
            else if (isolato.HasValue)
            {
                id = isolato.Value;
                suIsolato = true;
                Isolato i = p.Quartiere.Isolati[id];
                string chi = i.TenutoDa == null ? "non lo tiene nessuno"
                    : i.TenutoDa == IdFazione.Giocatore ? "lo tieni tu" : $"lo tiene {Frasi.IlRivale(p.Rivale)}";
                var righe = new List<string> { Frasi.ChiStaConChi(Targhe.Di(p, id, 0)) };
                if (Frasi.AspettoBreve(p, id) is string aspetto) righe.Add(aspetto); // T49
                if (Frasi.PoliziaQui(p, id) is string polizia) righe.Add(polizia); // T50
                foreach (IdFazione f in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                {
                    // La staccionata (T22): settimana in corso compresa.
                    int rimaste = StatoStaccionata.SettimaneRimaste(p, id, f);
                    if (rimaste > 0) righe.Add(Frasi.Difeso(rimaste, f, p.Rivale));
                }

                base_ = new Descrizione($"Isolato {id} · {chi}", righe, null, null, null);
            }
            else
            {
                return null;
            }

            if (!inMano.HasValue || ElencoAzioni.SenzaBersaglioDa(inMano.Value) || ElencoAzioni.SuIsolatoDa(inMano.Value) != suIsolato)
                return base_;

            TipoAzione tipo = inMano.Value;
            if (ElencoAzioni.DueBersagliDa(tipo)) return Incontro(p, base_, id, prima, nomi);
            Azione azione = ElencoAzioni.AzioneSu(p, tipo, id);
            Anteprima anteprima = p.Anteprima(azione);
            if (!anteprima.Possibile) return base_ with { Rifiuto = Frasi.RifiutoAzione(tipo, anteprima.Motivo, p) };

            string rischio = Frasi.Rischio(tipo, p.Parametri, p.Rivale);
            // T29: il totale esatto; dove l'azione non tocca nessuno subito (pizzo, presidio), l'effetto a parole.
            bool tocca = anteprima.Variazioni.Count > 0 || anteprima.Coinvolti.Count > 0 || anteprima.Tiro != null
                         || tipo == TipoAzione.OrganizzareLaDifesa || tipo == TipoAzione.Parlare || tipo == TipoAzione.Assemblea
                         || ElencoAzioni.Parchi.Contains(tipo); // T35: quando, dove arrivera' la voce, il merito stimato
            tocca &= tipo != TipoAzione.NominareCollaboratore; // fermento 2e: il lavoro comincia dalla settimana
            string effetto = tocca ? Frasi.TotaleAnteprima(anteprima, azione, p) : Frasi.Effetto(tipo, p);
            if (tipo == TipoAzione.ChiedereIlPizzo) effetto += " " + Frasi.PizzoQui(p, id); // T28
            if (tipo == TipoAzione.Parlare && Frasi.ParlareDaPoco(p, new[] { id }) is string daPoco) effetto += "\n" + daPoco; // T69
            if (tipo == TipoAzione.Parlare && Frasi.ParlareNonToglieLaPaura(p, new[] { id }) is string paura) effetto += "\n" + paura; // T72
            // T32: se la Difesa verrebbe respinta, lo dice l'avviso con i numeri; la riga generica del rischio non serve.
            string avviso = Frasi.AvvisoDifesa(anteprima, p);
            if (avviso == null && Frasi.NonServeControIlRivale(p, tipo) is string inutile) avviso = inutile + "."; // T60
            if (avviso != null) rischio = "";
            return base_ with { Effetto = effetto, Rischio = rischio.Length > 0 ? rischio : null, Anteprima = anteprima, Avviso = avviso };
        }

        /// <summary>Fermento 2f: prima persona (va bene se ha almeno una seconda possibile), poi la seconda con il passaparola.</summary>
        private static Descrizione Incontro(Partita p, Descrizione base_, int id, int? prima, IReadOnlyList<string> nomi)
        {
            const TipoAzione tipo = TipoAzione.FarIncontrare;
            if (!prima.HasValue)
            {
                MotivoRifiuto m = ElencoAzioni.PrimaPersona(p, id);
                return m != MotivoRifiuto.Nessuno
                    ? base_ with { Rifiuto = Frasi.RifiutoAzione(tipo, m, p) }
                    : base_ with { Effetto = Frasi.PrimaDellIncontro };
            }

            if (id == prima.Value) return base_ with { Effetto = Frasi.AnnullaLaPrima };
            Azione azione = ElencoAzioni.Incontro(prima.Value, id);
            MotivoRifiuto motivo = p.PuoFare(azione);
            if (motivo != MotivoRifiuto.Nessuno) return base_ with { Rifiuto = Frasi.RifiutoAzione(tipo, motivo, p) };
            Abitante a = p.Quartiere.Abitanti[prima.Value], b = p.Quartiere.Abitanti[id];
            return base_ with
            {
                Effetto = $"{Frasi.Nome(nomi, a.Id)} e {Frasi.Nome(nomi, b.Id)} si conosceranno. {Frasi.PassaparolaDopoLIncontro(p, a, b)}",
                Rischio = Frasi.Rischio(tipo, p.Parametri, p.Rivale) is { Length: > 0 } r ? r : null
            };
        }
    }
}
