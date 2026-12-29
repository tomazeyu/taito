using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Gli isolati tenuti alla fine di una settimana (0: la partenza).</summary>
    public readonly struct IsolatiDellaSettimana
    {
        public readonly int Settimana, Tuoi, DelRivale;

        public IsolatiDellaSettimana(int settimana, int tuoi, int delRivale)
        {
            Settimana = settimana;
            Tuoi = tuoi;
            DelRivale = delRivale;
        }
    }

    /// <summary>
    /// Un isolato che passa di mano. <see cref="Dopo"/> e' quanti isolati ha chi lo prende (o lo perde) subito dopo;
    /// <see cref="ParteIlConto"/> se con questo arriva a <c>IsolatiPerVittoria</c>, <see cref="FermaIlConto"/> se ne scende
    /// sotto. <see cref="VoceDalla"/> e' la settimana della prima voce su questo isolato da quando era passato di mano.
    /// </summary>
    /// <param name="Perche">Fermento 6c: la causa che ha spostato di piu' le persone verso <paramref name="Chi"/> in quell'isolato
    /// (in su se lo prende, in giu' se lo perde) nella settimana del passaggio e in quella prima; T59: il sostegno per chi lo
    /// segue e la paura per chi gli si piega (perdendolo, per chi non lo segue e non gli si piega piu'); null se nessuna.</param>
    public sealed record PassaggioDiMano(
        int Settimana, int Isolato, IdFazione Chi, bool Preso, int Dopo, bool ParteIlConto, bool FermaIlConto, int? VoceDalla,
        Causa? Perche = null);

    /// <summary>
    /// Fermento 6c: una settimana chiusa per i grafici, tua [0] e del rivale [1]: crediti, sostegno medio verso ciascuno su
    /// tutto il quartiere, persone con ciascuno (come le vedi: gli incerti non contano).
    /// </summary>
    public sealed record MisureDellaSettimana(int Settimana, int[] Crediti, double[] Sostegno, int[] ConLui);

    /// <summary>Fermento 6c: un fatto grosso da segnare sui grafici (evento, momento di una storia, elezioni).</summary>
    public sealed record SegnoSulGrafico(int Settimana, string Nome);

    /// <summary>
    /// Parte 2: un isolato alla fine di una settimana (0: la partenza): qualita' intera (null con la regola spenta),
    /// sostegno medio verso di te, chi lo tiene, se il parco e' pronto.
    /// </summary>
    /// <param name="Edifici">Parte 4: gli edifici pronti, un bit per <see cref="TipoEdificio"/> (la clinica al posto dell'ambulatorio).</param>
    public sealed record IsolatoNellaSettimana(int Settimana, int? Qualita, double Consenso, IdFazione? TenutoDa, bool ParcoPronto, int Edifici = 0)
    {
        public bool Ha(TipoEdificio tipo) => (Edifici & (1 << (int)tipo)) != 0;
    }

    /// <summary>
    /// T59: una mossa contro il rivale che avresti potuto fare: dalla settimana <see cref="Da"/> (la prima in cui il nucleo la
    /// accettava, a inizio settimana), quante volte l'hai fatta da allora. <see cref="Isolato"/> per l'assemblea nell'isolato decisivo.
    /// T60: per Denunciare, <see cref="Sospetto"/> e' il sospetto del rivale nella settimana <see cref="Da"/>, la prima in cui una
    /// denuncia lo portava alla soglia (nascondersi per la banda, arresto per gli altri).
    /// </summary>
    public sealed record MossaPotuta(TipoAzione Tipo, int Da, int Volte, int? Isolato = null, double? Sospetto = null);

    /// <summary>Quanto ha reso un tipo di azione: volte, mezze giornate spese, sostegno verso di te guadagnato.</summary>
    public sealed class Resa
    {
        public TipoAzione Tipo { get; }
        public int Volte { get; internal set; }
        public int MezzeGiornate { get; internal set; }
        public double Sostegno { get; internal set; }

        public double PerMezzaGiornata => MezzeGiornate > 0 ? Sostegno / MezzeGiornate : 0;

        internal Resa(TipoAzione tipo) => Tipo = tipo;
    }

    /// <summary>
    /// La storia della partita (passo D, T27), per la finestra di fine partita: gli isolati tenuti settimana per
    /// settimana, chi li ha presi e persi, e quanto hanno reso le azioni che convincono. C# puro, come
    /// <see cref="Cronaca"/>: si chiama <see cref="Osserva"/> dopo ogni mossa e ogni scatto, e <see cref="Azione"/> dopo ogni
    /// azione del giocatore. Funziona anche a registro spento. Solo fatti veri della partita. [inventata per il gioco]
    /// </summary>
    public sealed class StoriaDellaPartita
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        /// <summary>Le azioni di cui si misura la resa: Parlare, Assemblea, Aiutare, Passaparola.</summary>
        public static readonly TipoAzione[] AzioniCheConvincono =
            { TipoAzione.Parlare, TipoAzione.Assemblea, TipoAzione.Aiutare, TipoAzione.ChiedereAUnMilitante };

        private readonly List<IsolatiDellaSettimana> _settimane = new List<IsolatiDellaSettimana>();
        private readonly List<PassaggioDiMano> _passaggi = new List<PassaggioDiMano>();
        private readonly Dictionary<TipoAzione, Resa> _rese = new Dictionary<TipoAzione, Resa>();
        private List<IsolatoNellaSettimana>[] _isolati;
        private IdFazione?[] _tenuti;
        private int[] _ultimoPassaggio;
        private int _settimana = -1;
        private readonly List<MisureDellaSettimana> _misure = new List<MisureDellaSettimana>();
        private readonly List<SegnoSulGrafico> _segni = new List<SegnoSulGrafico>();
        private Evento _ultimoEvento;
        private RisultatoElezioni _elezioniSegnate; // T71: senza scadenza si rivota
        private int _fattiSegnati;

        /// <summary>T59: la prima settimana in cui si potevano fare Denunciare e Ascoltare, e l'Assemblea in ogni isolato (0: mai).</summary>
        private int _denunciaDa, _ascoltoDa;

        /// <summary>T60: il sospetto del rivale nella settimana <see cref="_denunciaDa"/>.</summary>
        private double _sospettoDenuncia;
        private int[] _assembleaDa;

        /// <summary>T59: le settimane prima del passaggio (questa compresa) in cui si contano le tue azioni nell'isolato decisivo.</summary>
        public const int SettimaneDecisive = 6;

        /// <summary>Le volte che si conta come "poche": una mossa possibile fatta al massimo cosi' e' una mossa mancata.</summary>
        public const int VoltePoche = 1;

        public IReadOnlyList<IsolatiDellaSettimana> Settimane => _settimane;

        /// <summary>Fermento 6c: le misure per i grafici, una per settimana chiusa (0: la partenza).</summary>
        public IReadOnlyList<MisureDellaSettimana> Misure => _misure;

        /// <summary>Fermento 6c: eventi, storie ed elezioni, nella settimana in cui sono arrivati.</summary>
        public IReadOnlyList<SegnoSulGrafico> Segni => _segni;
        public IReadOnlyList<PassaggioDiMano> Passaggi => _passaggi;

        /// <summary>Parte 2: la storia di un isolato, una riga per settimana chiusa (vuota prima della prima osservazione).</summary>
        private static int EdificiPronti(Isolato b, int settimana)
        {
            int bit = 0;
            foreach (Edificio e in b.Edifici)
                if (e.Pronto(settimana)) bit |= 1 << (int)e.Tipo(settimana);
            return bit;
        }

        public IReadOnlyList<IsolatoNellaSettimana> DellIsolato(int isolato) =>
            _isolati == null ? (IReadOnlyList<IsolatoNellaSettimana>)Array.Empty<IsolatoNellaSettimana>() : _isolati[isolato];

        private void Fotografa(Partita p, int settimana)
        {
            var sostegno = new double[2];
            var conLui = new int[2];
            foreach (Abitante a in p.Quartiere.Abitanti)
                for (int f = 0; f < 2; f++)
                {
                    sostegno[f] += a.Sostegno((IdFazione)f);
                    if (Visti.StaCon(p, a, (IdFazione)f)) conLui[f]++;
                }

            int n = System.Math.Max(1, p.Quartiere.Abitanti.Count);
            _misure.Add(new MisureDellaSettimana(settimana, new[] { p.Fazione(Tu).Denaro, p.Fazione(Lui).Denaro },
                new[] { sostegno[0] / n, sostegno[1] / n }, conLui));

            for (int i = 0; i < _isolati.Length; i++)
            {
                Isolato b = p.Quartiere.Isolati[i];
                _isolati[i].Add(new IsolatoNellaSettimana(settimana, p.Parametri.QualitaEMerito ? Frasi.QualitaIntera(b.Qualita) : (int?)null,
                    DatiViste.Media(p, i, Tu, Grandezza.Sostegno), b.TenutoDa, b.Parco(p.SettimanaInCorso) == StatoParco.Pronto,
                    EdificiPronti(b, p.SettimanaInCorso)));
            }
        }

        /// <summary>Le rese delle azioni fatte almeno una volta, nell'ordine di <see cref="AzioniCheConvincono"/>.</summary>
        public List<Resa> Rese()
        {
            var rese = new List<Resa>();
            foreach (TipoAzione tipo in AzioniCheConvincono)
                if (_rese.TryGetValue(tipo, out Resa r) && r.Volte > 0) rese.Add(r);
            return rese;
        }

        public void Osserva(Partita p)
        {
            Segna(p);
            int isolati = p.Quartiere.Isolati.Count;
            if (_tenuti == null)
            {
                _tenuti = new IdFazione?[isolati];
                _ultimoPassaggio = new int[isolati];
                for (int i = 0; i < isolati; i++) _tenuti[i] = p.Quartiere.Isolati[i].TenutoDa;
                _settimana = p.SettimanaInCorso;
                _settimane.Add(new IsolatiDellaSettimana(p.SettimanaInCorso - 1, p.IsolatiTenuti(Tu), p.IsolatiTenuti(Lui)));
                _isolati = new List<IsolatoNellaSettimana>[isolati];
                for (int i = 0; i < isolati; i++) _isolati[i] = new List<IsolatoNellaSettimana>();
                Fotografa(p, p.SettimanaInCorso - 1);
                _assembleaDa = new int[isolati];
                Possibili(p);
                return;
            }

            // Allo scatto i fatti appartengono alla settimana appena chiusa (come nella cronaca); fuori dallo scatto
            // (un arresto dopo un'azione) alla settimana in corso.
            bool scatto = p.SettimanaInCorso != _settimana;
            int chiusa = scatto ? p.SettimanaInCorso - 1 : p.SettimanaInCorso;
            _settimana = p.SettimanaInCorso;
            int soglia = p.IsolatiDaTenere;

            var prima = new int[2];
            foreach (IdFazione? t in _tenuti)
                if (t.HasValue) prima[(int)t.Value]++;
            var dopo = new[] { p.IsolatiTenuti(Tu), p.IsolatiTenuti(Lui) };

            for (int i = 0; i < isolati; i++)
            {
                IdFazione? era = _tenuti[i], ora = p.Quartiere.Isolati[i].TenutoDa;
                if (era == ora) continue;
                if (era.HasValue)
                {
                    int d = dopo[(int)era.Value];
                    _passaggi.Add(new PassaggioDiMano(chiusa, i, era.Value, false, d, false,
                        prima[(int)era.Value] >= soglia && d < soglia, null, Perche(p, i, era.Value, false, chiusa)));
                }

                if (ora.HasValue)
                {
                    int d = dopo[(int)ora.Value];
                    _passaggi.Add(new PassaggioDiMano(chiusa, i, ora.Value, true, d,
                        prima[(int)ora.Value] < soglia && d >= soglia, false, Voce(p, ora.Value, i, chiusa), Perche(p, i, ora.Value, true, chiusa)));
                }

                _tenuti[i] = ora;
                _ultimoPassaggio[i] = chiusa;
            }

            if (scatto)
            {
                _settimane.Add(new IsolatiDellaSettimana(chiusa, dopo[0], dopo[1]));
                Fotografa(p, chiusa);
                Possibili(p);
            }
        }

        /// <summary>T59, a inizio settimana: da quando il nucleo accetta Denunciare, Ascoltare e l'Assemblea in ogni isolato.</summary>
        private void Possibili(Partita p)
        {
            if (p.Esito != EsitoPartita.InCorso || !p.Fazione(Lui).InScena) return;
            int settimana = p.SettimanaInCorso;
            if (_denunciaDa == 0 && DenunciaServe(p) && QualcunoPer(p, TipoAzione.Denunciare))
            {
                _denunciaDa = settimana;
                _sospettoDenuncia = p.Fazione(Lui).Sospetto;
            }
            if (_ascoltoDa == 0 && !p.HaUnInformatore && QualcunoPer(p, TipoAzione.Ascoltare)) _ascoltoDa = settimana;
            for (int i = 0; i < _assembleaDa.Length; i++)
                if (_assembleaDa[i] == 0 && p.PuoFare(new Azione(Tu, TipoAzione.Assemblea, i)) == MotivoRifiuto.Nessuno) _assembleaDa[i] = settimana;
        }

        /// <summary>
        /// T60: la soglia che una denuncia deve far raggiungere al sospetto del rivale perche' serva davvero: la banda si
        /// nasconde (<see cref="ParametriSimulazione.SogliaNascondersi"/>), l'attivista e l'imprenditore vengono arrestati.
        /// </summary>
        public static double SogliaDenunciaUtile(Partita p) =>
            p.Rivale == TipoRivale.BandaDelMercato ? p.Parametri.SogliaNascondersi : p.Parametri.SospettoArresto;

        /// <summary>T60: una denuncia adesso porterebbe il sospetto del rivale alla soglia.</summary>
        public static bool DenunciaServe(Partita p) =>
            p.Fazione(Lui).Sospetto + p.SospettoDaUnaDenuncia(Lui) >= SogliaDenunciaUtile(p);

        private static bool QualcunoPer(Partita p, TipoAzione tipo)
        {
            foreach (Abitante a in p.Quartiere.Abitanti)
                if (p.PuoFare(new Azione(Tu, tipo, a.Id)) == MotivoRifiuto.Nessuno) return true;
            return false;
        }

        /// <summary>
        /// T59: l'isolato che ha deciso la partita: quello con cui chi ha vinto ha fatto partire l'ultimo conto (vittoria per
        /// controllo) o, altrimenti, l'ultimo che ha preso. Null se la partita non ha un vincitore o nessuno ha preso isolati.
        /// </summary>
        public PassaggioDiMano IsolatoDecisivo(Partita p)
        {
            IdFazione? vincitore = Vincitore(p);
            if (!vincitore.HasValue) return null;
            PassaggioDiMano ultimo = null;
            for (int i = _passaggi.Count - 1; i >= 0; i--)
            {
                PassaggioDiMano m = _passaggi[i];
                if (m.Chi != vincitore || !m.Preso) continue;
                if (m.ParteIlConto) return m;
                ultimo ??= m;
            }

            return ultimo;
        }

        /// <summary>
        /// Chi ha vinto, se la partita si e' decisa con gli isolati: tu (per controllo o alla fine) o il rivale (con i suoi
        /// isolati o alla fine). Null a partita in corso e per arresto, rivolta, abbandono o bancarotta.
        /// </summary>
        public static IdFazione? Vincitore(Partita p)
        {
            switch (p.Esito)
            {
                case EsitoPartita.QuartiereConquistato: // T71
                case EsitoPartita.VittoriaPerControllo:
                case EsitoPartita.VittoriaAllaFine: return Tu;
                case EsitoPartita.BattutoDalRivale:
                case EsitoPartita.SconfittaAllaFine: return Lui;
                default: return null;
            }
        }

        /// <summary>T59: le tue azioni nell'isolato decisivo nelle <see cref="SettimaneDecisive"/> settimane fino al passaggio.</summary>
        public static int AzioniPrima(Partita p, PassaggioDiMano m) =>
            DoveSiDecide.AzioniTueNellIsolato(p, m.Isolato, m.Settimana - SettimaneDecisive + 1, m.Settimana);

        /// <summary>
        /// T59: la mossa da ricordare a fine partita, solo se e' un fatto. Persa: una che potevi fare (Denunciare, Ascoltare,
        /// l'Assemblea nell'isolato decisivo) e hai fatto al massimo <see cref="VoltePoche"/> volta, la possibile da prima.
        /// Vinta: quella che hai fatto piu' volte da quando si poteva. Null se nessuna.
        /// </summary>
        public MossaPotuta MossaDaRicordare(Partita p)
        {
            IdFazione? vincitore = Vincitore(p);
            if (!vincitore.HasValue || _assembleaDa == null) return null;
            var mosse = new List<MossaPotuta>();
            if (_denunciaDa > 0)
                mosse.Add(new MossaPotuta(TipoAzione.Denunciare, _denunciaDa, Volte(p, TipoAzione.Denunciare, _denunciaDa, null), null, _sospettoDenuncia));
            if (_ascoltoDa > 0) mosse.Add(new MossaPotuta(TipoAzione.Ascoltare, _ascoltoDa, Volte(p, TipoAzione.Ascoltare, _ascoltoDa, null)));
            if (IsolatoDecisivo(p) is PassaggioDiMano decisivo && _assembleaDa[decisivo.Isolato] > 0 && _assembleaDa[decisivo.Isolato] <= decisivo.Settimana)
            {
                int da = _assembleaDa[decisivo.Isolato];
                mosse.Add(new MossaPotuta(TipoAzione.Assemblea, da, Volte(p, TipoAzione.Assemblea, da, decisivo.Isolato), decisivo.Isolato));
            }

            MossaPotuta scelta = null;
            foreach (MossaPotuta m in mosse)
            {
                if (vincitore == Tu)
                {
                    if (m.Volte > 0 && (scelta == null || m.Volte > scelta.Volte)) scelta = m;
                }
                else if (m.Volte <= VoltePoche && (scelta == null || m.Da < scelta.Da)) scelta = m;
            }

            return scelta;
        }

        private static int Volte(Partita p, TipoAzione tipo, int da, int? isolato)
        {
            int n = 0;
            foreach (AzioneFatta f in p.Azioni)
                if (f.Fatta && f.Azione.Chi == Tu && f.Azione.Tipo == tipo && f.Settimana >= da
                    && (!isolato.HasValue || Cronaca.IsolatoDi(p, f.Azione) == isolato)) n++;
            return n;
        }

        /// <summary>Fermento 6c: un evento nuovo (o il momento di una storia) e le elezioni, una volta sola ciascuno.</summary>
        private void Segna(Partita p)
        {
            Evento e = p.EventoInAttesa;
            // T71: senza scadenza gli eventi sarebbero decine: sul grafico solo voti, traguardi e il rivale che se ne va.
            if (p.Impostazioni.SenzaScadenza)
            {
                for (; _fattiSegnati < p.FattiSituazioni.Count; _fattiSegnati++)
                {
                    FattoSituazione f = p.FattiSituazioni[_fattiSegnati];
                    if (f.Tipo == TipoFattoSituazione.Traguardo) _segni.Add(new SegnoSulGrafico(f.Settimana, Frasi.TraguardoSulGrafico(f.Quanti)));
                    else if (f.Tipo == TipoFattoSituazione.RivaleLasciaIlQuartiere) _segni.Add(new SegnoSulGrafico(f.Settimana, Frasi.RivaleViaSulGrafico));
                }
            }
            else if (e != null && e != _ultimoEvento)
            {
                _ultimoEvento = e;
                _segni.Add(new SegnoSulGrafico(p.SettimanaInCorso, Frasi.TitoloEvento(e.Tipo)));
            }

            if (p.Elezioni != null && !ReferenceEquals(p.Elezioni, _elezioniSegnate))
            {
                _elezioniSegnate = p.Elezioni;
                _segni.Add(new SegnoSulGrafico(p.Elezioni.Settimana, Frasi.TitoloElezioniSulGrafico));
            }
        }

        /// <summary>
        /// Fermento 6c: la causa che ha spostato di piu' il sostegno verso <paramref name="chi"/> tra chi abita nell'isolato,
        /// nella settimana del passaggio e in quella prima: in su se lo prende, in giu' se lo perde.
        /// </summary>
        internal static Causa? Perche(Partita p, int isolato, IdFazione chi, bool preso, int settimana)
        {
            var somme = new Dictionary<Causa, double>();
            foreach (Abitante a in p.Quartiere.Isolati[isolato].Abitanti)
            {
                // T59: la banda prende gli isolati anche con la paura. Il sostegno conta per chi segue (o non segue piu'),
                // la paura per chi si piega (o non si piega piu'): ciascuno per chi sta con lui grazie a quello.
                Posizione pos = p.PosizioneDi(a);
                bool sostegno = preso ? pos.Segue(chi) : !pos.Segue(chi);
                bool paura = preso ? pos.SiPiega(chi) : !pos.SiPiega(chi);
                foreach (Variazione v in p.Cause.Di(a.Id))
                {
                    if (v.Fazione != chi || v.Settimana < settimana - 1 || v.Settimana > settimana + 1) continue;
                    if (!(v.Grandezza == Grandezza.Sostegno && sostegno) && !(v.Grandezza == Grandezza.Paura && paura)) continue;
                    somme.TryGetValue(v.Causa, out double s);
                    somme[v.Causa] = s + v.Quantita;
                }
            }

            Causa? migliore = null;
            double valore = 0;
            foreach (KeyValuePair<Causa, double> c in somme)
            {
                double verso = preso ? c.Value : -c.Value;
                if (verso > valore || (verso == valore && migliore.HasValue && c.Key < migliore.Value))
                {
                    valore = verso;
                    migliore = c.Key;
                }
            }

            return migliore;
        }

        /// <summary>La prima voce su questo isolato da parte di chi lo prende, da quando era passato di mano l'ultima volta.</summary>
        private int? Voce(Partita p, IdFazione chi, int isolato, int settimana)
        {
            int? prima = null;
            foreach (Voce v in p.Voci)
            {
                if (v.Fazione != chi || !v.Nomina(isolato)) continue;
                if (v.Settimana > settimana || v.Settimana <= _ultimoPassaggio[isolato]) continue;
                if (!prima.HasValue || v.Settimana < prima.Value) prima = v.Settimana;
            }

            return prima;
        }

        /// <summary>Un'azione del giocatore appena fatta: per la resa contano solo le variazioni vere di sostegno verso di te.</summary>
        public void Azione(Partita p, Azione azione, EsitoAzione esito)
        {
            if (azione.Chi != Tu || !esito.Fatta || Array.IndexOf(AzioniCheConvincono, azione.Tipo) < 0) return;
            if (!_rese.TryGetValue(azione.Tipo, out Resa r)) _rese.Add(azione.Tipo, r = new Resa(azione.Tipo));
            r.Volte++;
            r.MezzeGiornate += p.CostoDi(azione.Tipo).Tempo;
            foreach (Variazione v in esito.Variazioni)
                if (v.Fazione == Tu && v.Grandezza == Grandezza.Sostegno) r.Sostegno += v.Quantita;
        }

        /// <summary>
        /// Al massimo <paramref name="quanti"/> momenti decisivi, in ordine di settimana: solo isolati presi o persi.
        /// Prima quello che ha fatto partire l'ultimo conto di chi ha vinto (se la partita e' finita per controllo),
        /// poi i passaggi piu' vicini alla fine.
        /// </summary>
        public List<PassaggioDiMano> MomentiDecisivi(Partita p, int quanti = 3)
        {
            var scelti = new List<PassaggioDiMano>();
            IdFazione? vincitore = p.Esito == EsitoPartita.BattutoDalRivale ? Lui
                : p.Esito == EsitoPartita.VittoriaPerControllo || p.QuartiereConquistato ? Tu : (IdFazione?)null;
            if (vincitore.HasValue)
            {
                for (int i = _passaggi.Count - 1; i >= 0; i--)
                {
                    if (_passaggi[i].Chi != vincitore || !_passaggi[i].ParteIlConto) continue;
                    scelti.Add(_passaggi[i]);
                    break;
                }
            }

            for (int i = _passaggi.Count - 1; i >= 0 && scelti.Count < quanti; i--)
                if (!scelti.Contains(_passaggi[i])) scelti.Add(_passaggi[i]);

            scelti.Sort((a, b) => a.Settimana != b.Settimana ? a.Settimana.CompareTo(b.Settimana) : a.Isolato.CompareTo(b.Isolato));
            return scelti;
        }
    }
}
