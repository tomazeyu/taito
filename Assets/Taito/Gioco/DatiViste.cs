using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Le viste della mappa (parte 1): ognuna colora gli isolati e mette i suoi segni per una domanda.</summary>
    public enum Vista
    {
        Potere,
        Qualita,
        Influenze,
        Legami,
        Consenso,
        Paura,

        /// <summary>Parte 4: quali isolati rendono e quali costano.</summary>
        Soldi
    }

    /// <summary>Da dove arriva una spinta di sostegno da un isolato a un altro (vista Influenze).</summary>
    public enum TipoSpinta
    {
        Parco,
        Passaparola,
        Militanti,
        Aiuto,
        Negoziante
    }

    /// <summary>
    /// Una freccia della vista Influenze: il sostegno (sommato su tutte le persone) spinto dall'isolato <see cref="Da"/>
    /// all'isolato <see cref="A"/> verso <see cref="Chi"/> nella settimana, diviso per tipo di spinta.
    /// </summary>
    public sealed record Freccia(int Da, int A, IdFazione Chi, IReadOnlyList<(TipoSpinta Tipo, double Sostegno)> Parti)
    {
        public double Totale => Parti.Sum(x => x.Sostegno);
    }

    /// <summary>Parte 4: un isolato nella vista Soldi.</summary>
    public enum StatoSoldi
    {
        NonMio,
        Rende,
        InPari,
        Costa
    }

    /// <summary>Che cosa segnala la vista Consenso su un isolato tuo.</summary>
    public enum AvvisoConsenso
    {
        Nessuno,
        Scende,
        VicinoAllaSoglia
    }

    /// <summary>
    /// Che cosa aggiunge la vista alla targa: un valore con la freccia della variazione e una nota (vuoti se niente),
    /// l'allarme di un tuo isolato vicino alla soglia, chi ha portato la voce di un parco (gli alberelli, in tutte le viste).
    /// </summary>
    public sealed record DatiVistaTarga(string Valore, int Verso, string Nota, bool Allarme, IReadOnlyList<IdFazione> Voci);

    /// <summary>
    /// I dati delle viste, solo in lettura dalla partita e dal registro delle cause: le stesse posizioni e la stessa
    /// soglia del passaparola dello scatto, nessuna copia delle regole. C# puro. [inventata per il gioco]
    /// </summary>
    public static class DatiViste
    {
        // ------------------------------------------------------------------ terreni

        /// <summary>Ogni gradino dei terreni e' largo 20 punti, come per la qualita' (T35).</summary>
        public const int Ampiezza = 20;

        /// <summary>
        /// Consenso: viola, dal chiaro (poco sostegno) allo scuro. Paura: rosa vinaccia. Stessa fascia di luce della vista
        /// Qualita': tra gradini vicini almeno 10,8 di distanza OKLab; niente azzurro ne' arancio.
        /// </summary>
        public static readonly int[] TerrenoConsenso = { 0xEADAF6, 0xCDB1E4, 0xAF8ACF, 0x9064B8, 0x72419C };
        public static readonly int[] TerrenoPaura = { 0xF6D8D6, 0xE3AEB3, 0xCA858D, 0xAC5D69, 0x8B3B4B };

        public static int Gradino(double valore) =>
            Math.Max(0, Math.Min(4, (int)Math.Floor(Math.Round(valore, MidpointRounding.AwayFromZero) / Ampiezza)));

        public static string Etichetta(int gradino) =>
            gradino == 4 ? $"{gradino * Ampiezza}–100" : $"{gradino * Ampiezza}–{(gradino + 1) * Ampiezza - 1}";

        /// <summary>La media di una grandezza verso una fazione tra gli abitanti di un isolato (0 se non c'e' nessuno).</summary>
        public static double Media(Partita p, int isolato, IdFazione verso, Grandezza grandezza)
        {
            IReadOnlyList<Abitante> abitanti = p.Quartiere.Isolati[isolato].Abitanti;
            if (abitanti.Count == 0) return 0;
            double somma = 0;
            foreach (Abitante a in abitanti) somma += Visti.Valore(p, a, grandezza, verso); // 3c: gli incerti non si svelano
            return somma / abitanti.Count;
        }

        /// <summary>Che cosa la vista aggiunge alla targa di un isolato.</summary>
        /// <param name="previsione">Per la vista Soldi; se manca si calcola (e' la stessa per tutti gli isolati).</param>
        public static DatiVistaTarga SullaTarga(Partita p, int isolato, Vista vista, PrevisioneCrediti previsione = null)
        {
            List<IdFazione> voci = VociArrivateQui(p, isolato);
            switch (vista)
            {
                case Vista.Soldi:
                {
                    previsione ??= p.PrevisioneCrediti(IdFazione.Giocatore);
                    if (Soldi(p, previsione, isolato) == StatoSoldi.NonMio) return new DatiVistaTarga("", 0, "", false, voci);
                    (int entrate, int uscite) = SoldiDi(previsione, isolato);
                    return new DatiVistaTarga($"{Frasi.Segno(entrate - uscite)} cr", 0, "", false, voci);
                }
                case Vista.Consenso:
                {
                    double media = Media(p, isolato, IdFazione.Giocatore, Grandezza.Sostegno);
                    double variazione = Math.Round(VariazioneDelConsenso(p, isolato, p.Settimana), 1);
                    return new DatiVistaTarga($"{Math.Round(media):0}", Math.Sign(variazione), Frasi.VariazioneConsenso(variazione),
                        Avviso(p, isolato) == AvvisoConsenso.VicinoAllaSoglia, voci);
                }
                case Vista.Paura:
                    return new DatiVistaTarga($"paura {Math.Round(Media(p, isolato, IdFazione.Rivale, Grandezza.Paura)):0}", 0, "", false, voci);
                case Vista.Influenze:
                {
                    var note = new List<string>();
                    foreach (IdFazione chi in new[] { IdFazione.Rivale, IdFazione.Giocatore })
                    {
                        double paura = PauraDegliUomini(p, isolato, chi, p.Settimana);
                        if (paura >= 0.5) note.Add(Frasi.PauraUomini(paura));
                    }

                    return new DatiVistaTarga("", 0, string.Join(" · ", note), false, voci);
                }
                default:
                    return new DatiVistaTarga("", 0, "", false, voci);
            }
        }

        // ------------------------------------------------------------------ influenze

        /// <summary>
        /// Le frecce di una settimana: voce dei parchi, passaparola (dal conoscente piu' ascoltato: e' un'approssimazione),
        /// militanti, aiuto ai conoscenti, conoscenti del negoziante. Solo aumenti di sostegno tra isolati diversi.
        /// In ordine di partenza, arrivo e fazione.
        /// </summary>
        public static List<Freccia> Frecce(Partita p, int settimana)
        {
            var somme = new SortedDictionary<(int Da, int A, IdFazione Chi), double[]>();
            void Aggiungi(int da, int a, IdFazione chi, TipoSpinta tipo, double quanto)
            {
                if (da == a || quanto <= 0) return;
                if (!somme.TryGetValue((da, a, chi), out double[] parti))
                {
                    parti = new double[Enum.GetValues(typeof(TipoSpinta)).Length];
                    somme[(da, a, chi)] = parti;
                }

                parti[(int)tipo] += quanto;
            }

            foreach (VoceArrivata v in p.VociDelParco)
                if (v.Settimana == settimana)
                    Aggiungi(v.Parco, v.Isolato, v.Chi, TipoSpinta.Parco, v.SostegnoArrivato);

            foreach (Abitante abitante in p.Quartiere.Abitanti)
            {
                IReadOnlyList<Variazione> cause = p.Cause.Di(abitante.Id);
                for (int i = cause.Count - 1; i >= 0 && cause[i].Settimana >= settimana; i--)
                {
                    Variazione v = cause[i];
                    if (v.Settimana != settimana || v.Grandezza != Grandezza.Sostegno || v.Quantita <= 0 || !v.IdOrigine.HasValue) continue;
                    TipoSpinta? tipo = Tipo(v.Causa);
                    if (!tipo.HasValue) continue;
                    Aggiungi(p.Quartiere.Abitanti[v.IdOrigine.Value].Isolato, abitante.Isolato, v.Fazione, tipo.Value, v.Quantita);
                }
            }

            var frecce = new List<Freccia>();
            foreach (KeyValuePair<(int Da, int A, IdFazione Chi), double[]> s in somme)
            {
                var parti = new List<(TipoSpinta, double)>();
                for (int t = 0; t < s.Value.Length; t++)
                    if (s.Value[t] > 0) parti.Add(((TipoSpinta)t, s.Value[t]));
                frecce.Add(new Freccia(s.Key.Da, s.Key.A, s.Key.Chi, parti));
            }

            return frecce;
        }

        private static TipoSpinta? Tipo(Causa causa)
        {
            switch (causa)
            {
                case Causa.Contagio: return TipoSpinta.Passaparola;
                case Causa.ChiedereAUnMilitante: return TipoSpinta.Militanti;
                case Causa.Aiutare: return TipoSpinta.Aiuto;
                case Causa.PizzoAlNegoziante: return TipoSpinta.Negoziante;
                default: return null;
            }
        }

        /// <summary>La paura portata dagli uomini di una fazione in un isolato nella settimana, sommata su tutti.</summary>
        public static double PauraDegliUomini(Partita p, int isolato, IdFazione chi, int settimana)
        {
            double somma = 0;
            foreach (Abitante abitante in p.Quartiere.Isolati[isolato].Abitanti)
            {
                IReadOnlyList<Variazione> cause = p.Cause.Di(abitante.Id);
                for (int i = cause.Count - 1; i >= 0 && cause[i].Settimana >= settimana; i--)
                {
                    Variazione v = cause[i];
                    if (v.Settimana == settimana && v.Causa == Causa.Presidio && v.Grandezza == Grandezza.Paura && v.Fazione == chi)
                        somma += v.Quantita;
                }
            }

            return somma;
        }

        /// <summary>Chi ha portato la voce di un parco nell'isolato con l'ultimo scatto: gli alberelli sulla targa.</summary>
        public static List<IdFazione> VociArrivateQui(Partita p, int isolato) =>
            p.VociDelParco.Where(v => v.Settimana == p.Settimana && v.Isolato == isolato).Select(v => v.Chi).Distinct()
                .OrderBy(c => c).ToList();

        /// <summary>Il sostegno portato dalla voce del parco di un isolato, verso chi: finora e nell'ultimo scatto.</summary>
        public static (double Finora, double Settimana) DalParco(Partita p, int parco, IdFazione chi)
        {
            double finora = 0, settimana = 0;
            foreach (VoceArrivata v in p.VociDelParco)
            {
                if (v.Parco != parco || v.Chi != chi) continue;
                finora += v.SostegnoArrivato;
                if (v.Settimana == p.Settimana) settimana += v.SostegnoArrivato;
            }

            return (finora, settimana);
        }

        /// <summary>
        /// Per la cronaca, quando una fazione prende un isolato: quanta della sua spinta li' veniva dalla voce di un parco.
        /// Si conta dalla prima voce arrivata li' per quella fazione: il sostegno dalla voce diviso per tutti gli aumenti
        /// di sostegno verso la fazione tra gli abitanti. Il parco e' quello che ha portato di piu'. Null se non e' mai
        /// arrivata una voce o se nessun aumento.
        /// </summary>
        public static (double Quota, int Parco)? QuotaDelParco(Partita p, int isolato, IdFazione chi)
        {
            int? dalla = null;
            var perParco = new SortedDictionary<int, double>();
            foreach (VoceArrivata v in p.VociDelParco)
            {
                if (v.Isolato != isolato || v.Chi != chi) continue;
                if (!dalla.HasValue) dalla = v.Settimana;
                perParco[v.Parco] = (perParco.TryGetValue(v.Parco, out double s) ? s : 0) + v.SostegnoArrivato;
            }

            if (!dalla.HasValue) return null;
            double voce = 0, tutti = 0;
            foreach (Abitante abitante in p.Quartiere.Isolati[isolato].Abitanti)
                foreach (Variazione v in p.Cause.Di(abitante.Id))
                {
                    if (v.Settimana < dalla.Value || v.Fazione != chi || v.Grandezza != Grandezza.Sostegno || v.Quantita <= 0) continue;
                    tutti += v.Quantita;
                    if (v.Causa == Causa.VoceDelParco) voce += v.Quantita;
                }

            if (tutti <= 0) return null;
            int parco = perParco.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First().Key;
            return (voce / tutti, parco);
        }

        // ------------------------------------------------------------------ legami

        /// <summary>Quanti conoscenti seguono una fazione adesso: lo stesso conto del passaparola nel prossimo scatto.</summary>
        public static int ConoscentiCheSeguono(Partita p, int abitante, IdFazione chi)
        {
            int n = 0;
            foreach (int id in p.Quartiere.Rete.Conoscenti(abitante))
                if (p.PosizioneVista(p.Quartiere.Abitanti[id]).Segue(chi))
                    n++;
            return n;
        }

        /// <summary>Il cerchio: chi non ti segue ma ha gia' abbastanza conoscenti che ti seguono per il passaparola.</summary>
        public static bool PassaparolaGiaArriva(Partita p, int abitante) =>
            !p.PosizioneVista(p.Quartiere.Abitanti[abitante]).Segue(IdFazione.Giocatore)
            && ConoscentiCheSeguono(p, abitante, IdFazione.Giocatore) >= p.Parametri.ConoscentiPerContagio;

        /// <summary>
        /// Se convinci questa persona (non ti segue ancora), a quanti altri che non ti seguono il passaparola arriverebbe:
        /// i conoscenti a cui manca proprio un seguace per arrivare alla soglia.
        /// </summary>
        public static int PortaIlPassaparola(Partita p, int abitante)
        {
            if (p.PosizioneVista(p.Quartiere.Abitanti[abitante]).Segue(IdFazione.Giocatore)) return 0;
            int soglia = p.Parametri.ConoscentiPerContagio, n = 0;
            foreach (int id in p.Quartiere.Rete.Conoscenti(abitante))
            {
                if (p.PosizioneVista(p.Quartiere.Abitanti[id]).Segue(IdFazione.Giocatore)) continue;
                if (ConoscentiCheSeguono(p, id, IdFazione.Giocatore) == soglia - 1) n++;
            }

            return n;
        }

        /// <summary>
        /// La stella di un isolato non tuo: la persona che porterebbe il passaparola a piu' altri (a parita' l'id piu'
        /// basso). Null se l'isolato e' tuo o se nessuno porterebbe nessuno.
        /// </summary>
        public static (int Abitante, int Altri)? Stella(Partita p, int isolato)
        {
            Isolato b = p.Quartiere.Isolati[isolato];
            if (b.TenutoDa == IdFazione.Giocatore) return null;
            (int, int)? meglio = null;
            foreach (Abitante a in b.Abitanti.OrderBy(a => a.Id))
            {
                int altri = PortaIlPassaparola(p, a.Id);
                if (altri > 0 && (!meglio.HasValue || altri > meglio.Value.Item2)) meglio = (a.Id, altri);
            }

            return meglio;
        }

        /// <summary>Quanti conosce, quanti di loro ti seguono e con quali altri isolati fa da ponte.</summary>
        public static (int Conosce, int TiSeguono, List<int> Ponte) Legami(Partita p, int abitante)
        {
            IReadOnlyList<int> conoscenti = p.Quartiere.Rete.Conoscenti(abitante);
            int qui = p.Quartiere.Abitanti[abitante].Isolato;
            var ponte = conoscenti.Select(id => p.Quartiere.Abitanti[id].Isolato).Where(i => i != qui).Distinct().OrderBy(i => i).ToList();
            return (conoscenti.Count, ConoscentiCheSeguono(p, abitante, IdFazione.Giocatore), ponte);
        }

        // ------------------------------------------------------------------ consenso

        /// <summary>
        /// Le cause della variazione del sostegno medio verso di te in un isolato nella settimana: le righe del registro
        /// sommate per causa e divise per gli abitanti. La loro somma e' la variazione. In ordine di grandezza.
        /// </summary>
        public static List<(Causa Causa, double PerPersona)> CauseDelConsenso(Partita p, int isolato, int settimana)
        {
            IReadOnlyList<Abitante> abitanti = p.Quartiere.Isolati[isolato].Abitanti;
            var somme = new SortedDictionary<Causa, double>();
            if (abitanti.Count == 0) return new List<(Causa, double)>();
            foreach (Abitante abitante in abitanti)
            {
                IReadOnlyList<Variazione> cause = p.Cause.Di(abitante.Id);
                for (int i = cause.Count - 1; i >= 0 && cause[i].Settimana >= settimana; i--)
                {
                    Variazione v = cause[i];
                    if (v.Settimana != settimana || v.Grandezza != Grandezza.Sostegno || v.Fazione != IdFazione.Giocatore) continue;
                    somme[v.Causa] = (somme.TryGetValue(v.Causa, out double s) ? s : 0) + v.Quantita;
                }
            }

            return somme.Select(x => (x.Key, x.Value / abitanti.Count)).Where(x => x.Item2 != 0)
                .OrderByDescending(x => Math.Abs(x.Item2)).ThenBy(x => x.Key).ToList();
        }

        /// <summary>Parte 2: quante voci al massimo nel riepilogo della settimana, e da quanto in su.</summary>
        public const int VociDelRiepilogo = 3;
        public const double MinimoDelRiepilogo = 0.5;

        /// <summary>
        /// Parte 2: gli isolati con la variazione del sostegno medio verso di te piu' grande nella settimana (in valore
        /// assoluto, arrotondata a un decimale, almeno <see cref="MinimoDelRiepilogo"/>), con la causa che ha pesato di
        /// piu'. A parita' l'id piu' basso.
        /// </summary>
        public static List<(int Isolato, double Variazione, Causa Causa)> Riepilogo(Partita p, int settimana)
        {
            var voci = new List<(int, double, Causa)>();
            for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
            {
                List<(Causa Causa, double PerPersona)> cause = CauseDelConsenso(p, i, settimana);
                double variazione = Math.Round(cause.Sum(x => x.PerPersona), 1);
                if (Math.Abs(variazione) < MinimoDelRiepilogo) continue;
                voci.Add((i, variazione, cause[0].Causa));
            }

            return voci.OrderByDescending(x => Math.Abs(x.Item2)).ThenBy(x => x.Item1).Take(VociDelRiepilogo).ToList();
        }

        /// <summary>La variazione del sostegno medio verso di te nella settimana: la somma delle cause.</summary>
        public static double VariazioneDelConsenso(Partita p, int isolato, int settimana) =>
            CauseDelConsenso(p, isolato, settimana).Sum(x => x.PerPersona);

        /// <summary>
        /// Arrotonda le parti a un decimale in modo che la loro somma sia la somma arrotondata (resti piu' grandi prima):
        /// cosi' nella scheda le cause sommano esattamente la variazione mostrata.
        /// </summary>
        public static double[] ArrotondaASomma(IReadOnlyList<double> parti)
        {
            var decimi = new double[parti.Count];
            long totale = (long)Math.Round(parti.Sum() * 10, MidpointRounding.AwayFromZero);
            long somma = 0;
            for (int i = 0; i < parti.Count; i++)
            {
                decimi[i] = Math.Floor(parti[i] * 10);
                somma += (long)decimi[i];
            }

            var ordine = Enumerable.Range(0, parti.Count).OrderByDescending(i => parti[i] * 10 - decimi[i]).ThenBy(i => i).ToList();
            for (int k = 0; somma < totale && k < ordine.Count; k++, somma++) decimi[ordine[k]] += 1;
            for (int k = ordine.Count - 1; somma > totale && k >= 0; k--, somma--) decimi[ordine[k]] -= 1;
            return decimi.Select(d => d / 10).ToArray();
        }

        /// <summary>Quanti punti sopra la soglia di perdita (§2.3) segnano "vicino alla soglia".</summary>
        public const int MargineSoglia = 10;

        /// <summary>
        /// Su un tuo isolato: vicino alla soglia se chi sta con te e' sotto la soglia di perdita piu' 10 punti; altrimenti
        /// "scende" se il sostegno medio verso di te e' sceso nell'ultima settimana (di almeno un decimo).
        /// </summary>
        public static AvvisoConsenso Avviso(Partita p, int isolato)
        {
            Isolato b = p.Quartiere.Isolati[isolato];
            if (b.TenutoDa != IdFazione.Giocatore || b.Abitanti.Count == 0) return AvvisoConsenso.Nessuno;
            int conTe = b.Abitanti.Count(a => Visti.StaCon(p, a, IdFazione.Giocatore));
            if (conTe * 100 < b.Abitanti.Count * (p.Parametri.PercentualePerdita + MargineSoglia)) return AvvisoConsenso.VicinoAllaSoglia;
            return Math.Round(VariazioneDelConsenso(p, isolato, p.Settimana), 1) < 0 ? AvvisoConsenso.Scende : AvvisoConsenso.Nessuno;
        }

        // ------------------------------------------------------------------ soldi

        /// <summary>
        /// Parte 4: rende verde, in pari color sabbia, costa rosso rosato, non tuo grigio. Niente azzurro ne' arancio.
        /// In ordine di <see cref="StatoSoldi"/>.
        /// </summary>
        public static readonly int[] ColoriSoldi = { 0xBDB8B0, 0x79B36A, 0xE6DEC4, 0xC96F78 };

        /// <summary>
        /// Parte 4: entrate (quota e pizzo) e uscite (mantenimento degli edifici pagati) di un isolato alla prossima
        /// settimana, dalla previsione dei crediti. Gli stipendi non sono di un isolato e non contano qui.
        /// </summary>
        public static (int Entrate, int Uscite) SoldiDi(PrevisioneCrediti prev, int isolato)
        {
            int entrate = 0, uscite = 0;
            if (prev.PerIsolato != null)
                foreach (EntrataIsolato e in prev.PerIsolato)
                    if (e.Isolato == isolato) entrate += e.Contributo + e.Pizzo;
            if (prev.Edifici != null)
                foreach (PagamentoEdificio e in prev.Edifici)
                    if (e.Isolato == isolato && e.Pagato) uscite += e.Costo;
            // Fermento 1: attivita', negozi, pizzo alla banda, perdite e clienti dell'isolato (la rata non e' di un isolato).
            if (prev.Affari != null)
            {
                int u = 0;
                foreach (VoceAffari v in prev.Affari)
                {
                    int pagato = 0;
                    if (v.Uscita) pagato = prev.PagatiAffari != null && u < prev.PagatiAffari.Count ? prev.PagatiAffari[u++] : -v.Crediti;
                    if (v.Isolato != isolato) continue;
                    if (v.Uscita) uscite += pagato;
                    else if (v.Crediti >= 0) entrate += v.Crediti;
                    else uscite -= v.Crediti;
                }
            }

            return (entrate, uscite);
        }

        public static StatoSoldi Soldi(Partita p, PrevisioneCrediti prev, int isolato)
        {
            Isolato qui = p.Quartiere.Isolati[isolato];
            if (qui.TenutoDa != IdFazione.Giocatore && p.AttivitaDi(qui, IdFazione.Giocatore) == 0) return StatoSoldi.NonMio;
            (int entrate, int uscite) = SoldiDi(prev, isolato);
            return entrate > uscite ? StatoSoldi.Rende : entrate == uscite ? StatoSoldi.InPari : StatoSoldi.Costa;
        }

        // ------------------------------------------------------------------ paura

        /// <summary>Nella vista Paura restano a colori solo chi si piega e chi e' diviso per paura.</summary>
        public static bool PerPaura(Partita p, Abitante a)
        {
            Posizione pos = p.PosizioneVista(a);
            if (pos.Tipo == TipoPosizione.SiPiega) return true;
            if (pos.Tipo != TipoPosizione.Diviso) return false;
            foreach (IdFazione f in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                if (p.Fazione(f).InScena && a.Paura(f) >= p.Parametri.SogliaSiPiega)
                    return true;
            return false;
        }

        /// <summary>Nessuno fa paura: in tutto il quartiere la paura verso le due parti e' sotto mezzo punto per tutti.</summary>
        public static bool NessunoFaPaura(Partita p) =>
            p.Quartiere.Abitanti.All(a => a.Paura(IdFazione.Giocatore) < 0.5 && a.Paura(IdFazione.Rivale) < 0.5);
    }
}
