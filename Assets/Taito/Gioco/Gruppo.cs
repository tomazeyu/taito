using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>T66: come e' stato scelto il gruppo a cui si da' un ordine (per il registro).</summary>
    public enum ComeScelto
    {
        UnoPerUno,
        Lazo,
        Isolato,
        Ricordato,
        Misto
    }

    /// <summary>
    /// T66 «Prima chi, poi che cosa»: il gruppo scelto e le regole dell'interfaccia per dargli un ordine solo. C# puro: legge
    /// soltanto la partita (PuoFare, Anteprima, CostoDi) e quello che il giocatore vede (<see cref="Visti"/>), non cambia
    /// regole. Gli incerti (fermento 3c) non si contano mai con chi si vede: niente valori, niente motivi, niente filtri.
    /// </summary>
    public static class Gruppo
    {
        /// <summary>Chi renderebbe meno di cosi' ha il numero spento sulla mappa (valore da provare).</summary>
        public const double PuntiMinimi = 4;

        /// <summary>«Vicini a seguirmi»: chi vedi e non ti segue, con il sostegno al massimo cosi' sotto la soglia (da provare).</summary>
        public const double PuntiVicini = 15;

        /// <summary>Al massimo tanti gruppi ricordati.</summary>
        public const int MassimoRicordati = 5;

        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Le azioni su una persona sola che si possono dare a un gruppo (se non tirano i dadi per quella persona).</summary>
        public static readonly TipoAzione[] PerIlGruppo =
        {
            TipoAzione.Parlare, TipoAzione.Aiutare, TipoAzione.ChiedereAUnMilitante, TipoAzione.Denunciare,
            TipoAzione.Intimidire, TipoAzione.PunizioneEsemplare, TipoAzione.FareUnFavore,
            TipoAzione.Assumere, TipoAzione.PrendereCliente, TipoAzione.Licenziare,
            TipoAzione.NominareCollaboratore, TipoAzione.Ascoltare
        };

        /// <summary>Le azioni del gruppo con la regola accesa, nell'ordine del pannello.</summary>
        public static List<TipoAzione> Azioni(ParametriSimulazione par) => PerIlGruppo.Where(t => ElencoAzioni.Accesa(par, t)).ToList();

        public static bool Segue(Partita p, Abitante a) => Visti.StaCon(p, a, Tu);

        /// <summary>Quanto manca a chi vedi per seguirti (sostegno verso di te contro la soglia); 0 se ti segue gia'.</summary>
        public static double Manca(Partita p, Abitante a) => Math.Max(0, p.Parametri.SogliaSegue - a.Sostegno(Tu));

        public static bool Vicino(Partita p, Abitante a) =>
            !p.Incerto(a) && !Segue(p, a) && Manca(p, a) <= PuntiVicini;

        /// <summary>
        /// L'ordine di precedenza: prima chi vedi e non ti segue, dal piu' vicino a seguirti; poi gli incerti per id; per ultimi
        /// i tuoi. A parita', per id. Gli incerti non sono messi in fila con il valore vero.
        /// </summary>
        public static List<int> Precedenza(Partita p, IEnumerable<int> ids)
        {
            int Fascia(Abitante a) => p.Incerto(a) ? 1 : Segue(p, a) ? 2 : 0;
            return ids.Distinct()
                .Select(id => p.Quartiere.Abitanti[id])
                .OrderBy(Fascia)
                .ThenBy(a => Fascia(a) == 0 ? Manca(p, a) : 0)
                .ThenBy(a => a.Id)
                .Select(a => a.Id)
                .ToList();
        }

        /// <summary>Il titolo: «8 persone, isolati 1 e 3».</summary>
        public static List<int> Isolati(Partita p, IEnumerable<int> ids) =>
            ids.Select(id => p.Quartiere.Abitanti[id].Isolato).Distinct().OrderBy(i => i).ToList();

        // ------------------------------------------------------------------ filtri

        public enum Filtro
        {
            Vicini,
            NonTiSeguono,
            Militanti,
            SenzaPaura,
            NonSentiti
        }

        public static readonly Filtro[] Filtri = { Filtro.Vicini, Filtro.NonTiSeguono, Filtro.Militanti, Filtro.SenzaPaura, Filtro.NonSentiti };

        /// <summary>Chi resta con il filtro. Gli incerti restano solo dove il filtro non chiede che cosa pensano.</summary>
        public static bool Passa(Partita p, Abitante a, Filtro f)
        {
            switch (f)
            {
                case Filtro.Vicini: return Vicino(p, a);
                case Filtro.NonTiSeguono: return !Segue(p, a); // un incerto lo vedi "non con te"
                case Filtro.Militanti: return !p.Incerto(a) && p.EMilitante(a, Tu);
                case Filtro.SenzaPaura: return a.Paura(IdFazione.Rivale) < p.Parametri.SogliaSiPiega; // la paura si vede
                default: return !a.HaParlatoCon(Tu, p.SettimanaInCorso);
            }
        }

        /// <summary>I filtri che cambiano qualcosa (non tolgono tutti e non lasciano tutti), con quanti restano.</summary>
        public static List<(Filtro Filtro, int Restano)> FiltriUtili(Partita p, IReadOnlyCollection<int> ids)
        {
            var utili = new List<(Filtro, int)>();
            foreach (Filtro f in Filtri)
            {
                if (f == Filtro.SenzaPaura && !p.Fazione(IdFazione.Rivale).InScena) continue;
                int restano = ids.Count(id => Passa(p, p.Quartiere.Abitanti[id], f));
                if (restano > 0 && restano < ids.Count) utili.Add((f, restano));
            }

            return utili;
        }

        public static List<int> Filtra(Partita p, IEnumerable<int> ids, Filtro f) =>
            ids.Where(id => Passa(p, p.Quartiere.Abitanti[id], f)).ToList();

        // ------------------------------------------------------------------ l'azione per tutti

        /// <summary>Che cosa farebbe un'azione su ognuno (si calcola una volta per partita e gruppo).</summary>
        public sealed class Calcolo
        {
            public TipoAzione Tipo { get; }

            /// <summary>Chi la puo' ricevere, in ordine di precedenza, con la sua anteprima (gia' senza chi tirerebbe i dadi).</summary>
            public List<(int Id, Anteprima Anteprima)> Possibili { get; } = new List<(int, Anteprima)>();

            /// <summary>Chi tirerebbe i dadi (resta fuori dal gruppo).</summary>
            public int ConDadi { get; internal set; }

            /// <summary>I motivi di chi vedi e non la puo' ricevere, con quanti (mai gli incerti).</summary>
            public Dictionary<MotivoRifiuto, int> Motivi { get; } = new Dictionary<MotivoRifiuto, int>();

            /// <summary>Gli incerti che non la possono ricevere: si dice solo quanti incerti sono fuori, mai perche'.</summary>
            public int IncertiFuori { get; internal set; }

            public Calcolo(TipoAzione tipo) => Tipo = tipo;
        }

        /// <summary>Tirano sempre i dadi: con piu' di una persona non si danno al gruppo (solo dalla scheda della persona).</summary>
        public static readonly TipoAzione[] SempreConIDadi = { TipoAzione.Denunciare };

        /// <summary>
        /// I motivi che dipendono da che cosa pensa la persona (se ti segue, se e' militante): per un incerto non si dicono e
        /// non lo tolgono dal conto.
        /// </summary>
        public static bool DipendeDaCheCosaPensa(MotivoRifiuto m) =>
            m == MotivoRifiuto.NonEUnMilitante || m == MotivoRifiuto.TestimoneNonValido || m == MotivoRifiuto.NonTiSegue
            || m == MotivoRifiuto.NeTiSegueNeLavora || m == MotivoRifiuto.NonPuoCollaborare || m == MotivoRifiuto.NessunoACuiParlare;

        /// <summary>Per ogni persona del gruppo, PuoFare e (se si puo') l'anteprima. Le persone in ordine di precedenza.</summary>
        public static Calcolo Calcola(Partita p, IReadOnlyList<int> inOrdine, TipoAzione tipo)
        {
            var c = new Calcolo(tipo);
            if (inOrdine.Count > 1 && Array.IndexOf(SempreConIDadi, tipo) >= 0)
            {
                c.ConDadi = inOrdine.Count;
                return c;
            }

            foreach (int id in inOrdine)
            {
                Abitante a = p.Quartiere.Abitanti[id];
                Azione azione = ElencoAzioni.AzioneSu(p, tipo, id);
                MotivoRifiuto m = p.PuoFare(azione);
                if (m != MotivoRifiuto.Nessuno && p.Incerto(a) && DipendeDaCheCosaPensa(m))
                {
                    // Un incerto a cui l'ordine non si puo' dare per quello che pensa resta nel gruppo: il conto non lo
                    // deve far capire. Al momento dell'ordine PuoFare lo salta in silenzio.
                    c.Possibili.Add((id, p.Anteprima(azione)));
                    continue;
                }

                if (m != MotivoRifiuto.Nessuno)
                {
                    if (p.Incerto(a)) c.IncertiFuori++;
                    else
                    {
                        c.Motivi.TryGetValue(m, out int n);
                        c.Motivi[m] = n + 1;
                    }

                    continue;
                }

                Anteprima anteprima = p.Anteprima(azione);
                if (anteprima.Tiro != null && inOrdine.Count > 1)
                {
                    c.ConDadi++;
                    continue;
                }

                c.Possibili.Add((id, anteprima));
            }

            return c;
        }

        /// <summary>Il conto per il pulsante: a quante (con − e +), costo, effetto, «circa», numeri sulla mappa.</summary>
        public sealed class Conto
        {
            public TipoAzione Tipo { get; init; }

            /// <summary>Chi ricevera' l'ordine, in ordine di precedenza.</summary>
            public List<int> Destinatari { get; init; } = new List<int>();

            /// <summary>Quanti la possono ricevere (tempo e crediti a parte), divisi tra chi vedi e gli incerti.</summary>
            public int PossibiliVisti { get; init; }

            public int PossibiliIncerti { get; init; }

            /// <summary>Quanti la possono ricevere con il tempo e i crediti che hai.</summary>
            public int MassimoConLeRisorse { get; init; }

            /// <summary>Il gruppo intero (chi vedi e gli incerti).</summary>
            public int Gruppo { get; init; }

            public int GruppoVisti { get; init; }

            public int Tempo { get; init; }

            public int Denaro { get; init; }

            /// <summary>Le variazioni certe su chi vedi, sommate per grandezza e fazione.</summary>
            public Dictionary<(Grandezza, IdFazione), double> Somme { get; init; } = new Dictionary<(Grandezza, IdFazione), double>();

            /// <summary>Chi vedi che comincerebbe a seguirti.</summary>
            public int NuoviSeguaci { get; init; }

            /// <summary>Gli incerti tra i destinatari.</summary>
            public int IncertiDestinatari { get; init; }

            public int VistiDestinatari => Destinatari.Count - IncertiDestinatari;

            /// <summary>Un ordine tocca un'altra persona del gruppo: i totali sono «circa».</summary>
            public bool Circa { get; init; }

            /// <summary>Il numero da mostrare sopra chi vedi (la grandezza che cambia di piu'), per persona.</summary>
            public Dictionary<int, (Grandezza Grandezza, double Quanto)> Numeri { get; init; } = new Dictionary<int, (Grandezza, double)>();

            /// <summary>Gli incerti toccati: sopra di loro solo «?».</summary>
            public List<int> Incerti { get; init; } = new List<int>();

            public bool Possibile => Destinatari.Count > 0;

            /// <summary>Tempo o crediti non bastano per tutti quelli che la possono ricevere.</summary>
            public bool Limitato => MassimoConLeRisorse < PossibiliVisti + PossibiliIncerti;
        }

        /// <summary>
        /// Il conto per <paramref name="quante"/> persone (null: quante ne bastano tempo e crediti), in ordine di precedenza.
        /// Si sommano costi ed effetti delle anteprime di ognuno; se un ordine tocca un altro destinatario il totale e' «circa».
        /// </summary>
        public static Conto Conta(Partita p, Calcolo c, int gruppo, int gruppoVisti, int? quante = null)
        {
            Fazione tu = p.Fazione(Tu);
            int tempo = 0, denaro = 0, massimo = 0;
            foreach ((int _, Anteprima a) in c.Possibili)
            {
                if (tempo + a.Tempo > tu.Tempo || denaro + a.Denaro > tu.Denaro) break;
                tempo += a.Tempo;
                denaro += a.Denaro;
                massimo++;
            }

            int n = Math.Max(0, Math.Min(massimo, quante ?? massimo));
            var scelti = c.Possibili.Take(n).ToList();
            var ids = new HashSet<int>(scelti.Select(s => s.Id));
            var somme = new Dictionary<(Grandezza, IdFazione), double>();
            var perPersona = new Dictionary<int, Dictionary<(Grandezza, IdFazione), double>>();
            var incerti = new SortedSet<int>();
            bool circa = false;
            int nuovi = 0;
            tempo = denaro = 0;
            foreach ((int id, Anteprima a) in scelti)
            {
                tempo += a.Tempo;
                denaro += a.Denaro;
                foreach (Variazione v in a.Variazioni)
                {
                    if (v.IdAbitante != id && ids.Contains(v.IdAbitante)) circa = true;
                    if (p.Incerto(p.Quartiere.Abitanti[v.IdAbitante]))
                    {
                        incerti.Add(v.IdAbitante);
                        continue;
                    }

                    var chiave = (v.Grandezza, v.Fazione);
                    somme.TryGetValue(chiave, out double s);
                    somme[chiave] = s + v.Quantita;
                    if (!perPersona.TryGetValue(v.IdAbitante, out var sue)) perPersona[v.IdAbitante] = sue = new Dictionary<(Grandezza, IdFazione), double>();
                    sue.TryGetValue(chiave, out double t);
                    sue[chiave] = t + v.Quantita;
                }

                foreach (CambioDiPosizione cambio in a.Cambi)
                {
                    if (cambio.IdAbitante != id && ids.Contains(cambio.IdAbitante)) circa = true;
                    if (p.Incerto(p.Quartiere.Abitanti[cambio.IdAbitante])) continue;
                    if (!cambio.Prima.StaCon(Tu) && cambio.Dopo.StaCon(Tu)) nuovi++;
                }

                if (p.Incerto(p.Quartiere.Abitanti[id])) incerti.Add(id);
            }

            var numeri = new Dictionary<int, (Grandezza, double)>();
            foreach (KeyValuePair<int, Dictionary<(Grandezza, IdFazione), double>> coppia in perPersona)
            {
                (Grandezza g, double q) scelta = (Grandezza.Sostegno, 0);
                foreach (KeyValuePair<(Grandezza, IdFazione), double> s in coppia.Value)
                    if (Math.Abs(s.Value) > Math.Abs(scelta.q)) scelta = (s.Key.Item1, s.Value);
                numeri[coppia.Key] = scelta;
            }

            int possibiliIncerti = c.Possibili.Count(x => p.Incerto(p.Quartiere.Abitanti[x.Id]));
            return new Conto
            {
                Tipo = c.Tipo,
                Destinatari = scelti.Select(s => s.Id).ToList(),
                PossibiliVisti = c.Possibili.Count - possibiliIncerti,
                PossibiliIncerti = possibiliIncerti,
                MassimoConLeRisorse = massimo,
                Gruppo = gruppo,
                GruppoVisti = gruppoVisti,
                Tempo = tempo,
                Denaro = denaro,
                Somme = somme,
                NuoviSeguaci = nuovi,
                IncertiDestinatari = scelti.Count(s => p.Incerto(p.Quartiere.Abitanti[s.Id])),
                Circa = circa,
                Numeri = numeri,
                Incerti = incerti.Where(i => !numeri.ContainsKey(i)).ToList()
            };
        }

        /// <summary>
        /// T66: i numeri sulla mappa di un'azione sola (sull'isolato, con il tasto da premere di nuovo): chi vedi con il suo
        /// numero, gli incerti con «?». Nessun destinatario: il conto serve solo per la mappa.
        /// </summary>
        public static Conto ContoDiUnaAnteprima(Partita p, TipoAzione tipo, Anteprima a)
        {
            var perPersona = new Dictionary<int, Dictionary<(Grandezza, IdFazione), double>>();
            var incerti = new SortedSet<int>();
            foreach (Variazione v in a.Variazioni)
            {
                if (p.Incerto(p.Quartiere.Abitanti[v.IdAbitante]))
                {
                    incerti.Add(v.IdAbitante);
                    continue;
                }

                if (!perPersona.TryGetValue(v.IdAbitante, out var sue)) perPersona[v.IdAbitante] = sue = new Dictionary<(Grandezza, IdFazione), double>();
                sue.TryGetValue((v.Grandezza, v.Fazione), out double t);
                sue[(v.Grandezza, v.Fazione)] = t + v.Quantita;
            }

            var numeri = new Dictionary<int, (Grandezza, double)>();
            foreach (KeyValuePair<int, Dictionary<(Grandezza, IdFazione), double>> coppia in perPersona)
            {
                (Grandezza g, double q) scelta = (Grandezza.Sostegno, 0);
                foreach (KeyValuePair<(Grandezza, IdFazione), double> s in coppia.Value)
                    if (Math.Abs(s.Value) > Math.Abs(scelta.q)) scelta = (s.Key.Item1, s.Value);
                numeri[coppia.Key] = scelta;
            }

            return new Conto { Tipo = tipo, Tempo = a.Tempo, Denaro = a.Denaro, Numeri = numeri, Incerti = incerti.ToList() };
        }

        /// <summary>Il motivo da dire per «Non ora»: il piu' frequente tra chi vedi; null se non c'e' (allora: solo incerti o dadi).</summary>
        public static MotivoRifiuto? MotivoNonOra(Calcolo c) =>
            c.Motivi.Count == 0 ? (MotivoRifiuto?)null : c.Motivi.OrderByDescending(m => m.Value).ThenBy(m => m.Key).First().Key;

        // ------------------------------------------------------------------ l'ordine

        /// <summary>Com'e' andato un ordine al gruppo.</summary>
        public sealed class Esito
        {
            public TipoAzione Tipo { get; init; }

            /// <summary>A quanti e' stato dato l'ordine (chi vedi e gli incerti).</summary>
            public int Dati { get; init; }

            public int DatiIncerti { get; init; }

            /// <summary>Fatte, tra chi vedi.</summary>
            public int FatteViste { get; init; }

            /// <summary>Fatte in tutto (per il registro).</summary>
            public int Fatte { get; init; }

            /// <summary>Chi vedi e non si poteva piu' (in ordine).</summary>
            public List<int> NonPiu { get; init; } = new List<int>();

            /// <summary>Si e' aperto un evento: quanti restano fuori (0 se no).</summary>
            public int FuoriPerEvento { get; init; }

            public bool Evento { get; init; }
        }

        /// <summary>
        /// L'ordine: una persona alla volta, ognuna con <paramref name="esegui"/> (Avvio.Esegui, cosi' registro e salvataggio
        /// restano come oggi). Prima di ognuna ricontrolla PuoFare; chi non si puo' piu' si salta; con un evento ci si ferma.
        /// </summary>
        public static Esito Ordina(Partita p, TipoAzione tipo, IReadOnlyList<int> destinatari, Func<Azione, EsitoAzione> esegui)
        {
            int fatte = 0, fatteViste = 0, incerti = 0, fuori = 0;
            var nonPiu = new List<int>();
            bool evento = false;
            for (int i = 0; i < destinatari.Count; i++)
            {
                int id = destinatari[i];
                bool incerto = p.Incerto(p.Quartiere.Abitanti[id]); // prima dell'ordine: Parlare lo rende visibile
                if (incerto) incerti++;
                if (p.EventoInAttesa != null || p.Esito != EsitoPartita.InCorso)
                {
                    evento = p.EventoInAttesa != null;
                    fuori = destinatari.Count - i;
                    if (incerto) incerti--;
                    break;
                }

                Azione azione = ElencoAzioni.AzioneSu(p, tipo, id);
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno)
                {
                    if (!incerto) nonPiu.Add(id);
                    continue;
                }

                EsitoAzione esito = esegui(azione);
                if (!esito.Fatta)
                {
                    if (!incerto) nonPiu.Add(id);
                    continue;
                }

                fatte++;
                if (!incerto) fatteViste++;
            }

            return new Esito
            {
                Tipo = tipo,
                Dati = destinatari.Count - fuori,
                DatiIncerti = incerti,
                Fatte = fatte,
                FatteViste = fatteViste,
                NonPiu = nonPiu,
                FuoriPerEvento = fuori,
                Evento = evento
            };
        }
    }

    /// <summary>T66: i gruppi ricordati della partita in corso, fino a <see cref="Gruppo.MassimoRicordati"/>; ognuno si toglie.</summary>
    public sealed class GruppiRicordati
    {
        private readonly List<List<int>> _gruppi = new List<List<int>>();

        public IReadOnlyList<IReadOnlyList<int>> Tutti => _gruppi;

        public int Quanti => _gruppi.Count;

        public bool Pieno => _gruppi.Count >= Gruppo.MassimoRicordati;

        /// <summary>Cresce a ogni cambio (per salvare e ridisegnare).</summary>
        public int Versione { get; private set; }

        /// <summary>Ricorda il gruppo; falso se sono gia' 5 (non si butta via niente) o se e' vuoto o gia' ricordato.</summary>
        public bool Ricorda(IEnumerable<int> ids)
        {
            List<int> gruppo = ids.Distinct().OrderBy(i => i).ToList();
            if (gruppo.Count == 0 || Pieno || _gruppi.Any(g => g.SequenceEqual(gruppo))) return false;
            _gruppi.Add(gruppo);
            Versione++;
            return true;
        }

        public bool GiaRicordato(IEnumerable<int> ids)
        {
            List<int> gruppo = ids.Distinct().OrderBy(i => i).ToList();
            return _gruppi.Any(g => g.SequenceEqual(gruppo));
        }

        public void Togli(int indice)
        {
            if (indice < 0 || indice >= _gruppi.Count) return;
            _gruppi.RemoveAt(indice);
            Versione++;
        }

        /// <summary>Dal salvataggio: al posto di quelli di adesso (al massimo 5, gli id fuori dal quartiere si scartano).</summary>
        public void Carica(IEnumerable<IReadOnlyList<int>> gruppi, int abitanti)
        {
            _gruppi.Clear();
            foreach (IReadOnlyList<int> g in gruppi)
            {
                if (_gruppi.Count >= Gruppo.MassimoRicordati) break;
                List<int> buoni = g.Where(i => i >= 0 && i < abitanti).Distinct().OrderBy(i => i).ToList();
                if (buoni.Count > 0) _gruppi.Add(buoni);
            }

            Versione++;
        }
    }

    /// <summary>T66: i clic veri di una settimana, per il registro: sulla mappa, sull'interfaccia, i tasti.</summary>
    public sealed class ClicDellaSettimana
    {
        public int Mappa { get; private set; }
        public int Interfaccia { get; private set; }
        public int Tasti { get; private set; }

        public bool Vuoto => Mappa + Interfaccia + Tasti == 0;

        public void SullaMappa() => Mappa++;
        public void SullInterfaccia() => Interfaccia++;
        public void Tasto() => Tasti++;

        public void Azzera() => Mappa = Interfaccia = Tasti = 0;
    }
}
