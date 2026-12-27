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
    /// <param name="Perche">Fermento 6c: la causa che ha spostato di piu' il sostegno verso <paramref name="Chi"/> in quell'isolato
    /// (in su se lo prende, in giu' se lo perde) nella settimana del passaggio e in quella prima; null se nessuna.</param>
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
        private bool _elezioniSegnate;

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
                return;
            }

            // Allo scatto i fatti appartengono alla settimana appena chiusa (come nella cronaca); fuori dallo scatto
            // (un arresto dopo un'azione) alla settimana in corso.
            bool scatto = p.SettimanaInCorso != _settimana;
            int chiusa = scatto ? p.SettimanaInCorso - 1 : p.SettimanaInCorso;
            _settimana = p.SettimanaInCorso;
            int soglia = p.Parametri.IsolatiPerVittoria;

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
            }
        }

        /// <summary>Fermento 6c: un evento nuovo (o il momento di una storia) e le elezioni, una volta sola ciascuno.</summary>
        private void Segna(Partita p)
        {
            Evento e = p.EventoInAttesa;
            if (e != null && e != _ultimoEvento)
            {
                _ultimoEvento = e;
                _segni.Add(new SegnoSulGrafico(p.SettimanaInCorso, Frasi.TitoloEvento(e.Tipo)));
            }

            if (!_elezioniSegnate && p.Elezioni != null)
            {
                _elezioniSegnate = true;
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
                foreach (Variazione v in p.Cause.Di(a.Id))
                {
                    if (v.Fazione != chi || v.Grandezza != Grandezza.Sostegno || v.Settimana < settimana - 1 || v.Settimana > settimana + 1) continue;
                    somme.TryGetValue(v.Causa, out double s);
                    somme[v.Causa] = s + v.Quantita;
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
                if (v.Fazione != chi || v.Isolato != isolato) continue;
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
                : p.Esito == EsitoPartita.VittoriaPerControllo ? Tu : (IdFazione?)null;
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
