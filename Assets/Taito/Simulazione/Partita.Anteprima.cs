using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    public enum TipoTiro
    {
        /// <summary>A6: il rivale scopre il testimone. La probabilita' e' quella che succeda.</summary>
        DenunciaScoperta,

        /// <summary>§3.4: scontro tra uomini. La probabilita' e' quella che vinca chi agisce.</summary>
        Scontro,

        /// <summary>Fermento 2c: la banda rovina la festa. La probabilita' e' quella che succeda.</summary>
        FestaRovinata,

        /// <summary>Fermento 2g: l'uomo lascia la banda. La probabilita' e' quella che riesca.</summary>
        PortareViaUnUomo,

        /// <summary>Rivale vivo 4b: il rivale accetta la proposta. La probabilita' e' quella che accetti.</summary>
        Trattativa
    }

    /// <summary>Una parte dell'azione che dipende da un tiro: che cosa e con che probabilita', mai come andra'.</summary>
    public sealed record Tiro(TipoTiro Tipo, double Probabilita, int? Isolato);

    /// <summary>Un isolato che sarebbe difeso (A5) fino alla settimana <see cref="FinoA"/>.</summary>
    public sealed record DifesaNuova(int Isolato, IdFazione Fazione, int FinoA);

    /// <summary>Chi cambierebbe posizione con l'azione.</summary>
    public sealed record CambioDiPosizione(int IdAbitante, Posizione Prima, Posizione Dopo);

    /// <summary>
    /// Che cosa farebbe un'azione (passo D, parte 4, T29): le stesse <see cref="Variazioni"/> e gli stessi
    /// <see cref="Coinvolti"/> che darebbe <see cref="Partita.Esegui"/> adesso. Se l'azione dipende da un tiro,
    /// solo la parte che succede comunque, piu' il <see cref="Tiro"/> con la sua probabilita'.
    /// </summary>
    public sealed class Anteprima
    {
        internal Anteprima(MotivoRifiuto motivo, int tempo, int denaro, List<Variazione> variazioni, List<int> coinvolti,
            List<CambioDiPosizione> cambi, List<DifesaNuova> difese, Tiro tiro, EsitoDifesa difesa = null)
        {
            Difesa = difesa;
            Difese = difese;
            Motivo = motivo;
            Tempo = tempo;
            Denaro = denaro;
            Variazioni = variazioni;
            Coinvolti = coinvolti;
            Cambi = cambi;
            Tiro = tiro;
        }

        public MotivoRifiuto Motivo { get; }

        public bool Possibile => Motivo == MotivoRifiuto.Nessuno;

        /// <summary>Mezze giornate e crediti che costerebbe.</summary>
        public int Tempo { get; }

        public int Denaro { get; }

        /// <summary>Le variazioni certe, nell'ordine di <see cref="Partita.Esegui"/>.</summary>
        public IReadOnlyList<Variazione> Variazioni { get; }

        public IReadOnlyList<int> Coinvolti { get; }

        /// <summary>Chi cambierebbe posizione, per certo, in ordine di id.</summary>
        public IReadOnlyList<CambioDiPosizione> Cambi { get; }

        /// <summary>Gli isolati che sarebbero difesi, per certo.</summary>
        public IReadOnlyList<DifesaNuova> Difese { get; }

        /// <summary>Null se l'azione non dipende dal caso.</summary>
        public Tiro Tiro { get; }

        /// <summary>T32: per la Difesa, se verrebbe respinta e con quali numeri; lo stesso <see cref="EsitoAzione.Difesa"/>.</summary>
        public EsitoDifesa Difesa { get; }
    }

    // Sola lettura (T29). L'anteprima e' la stessa Esegui fatta su una copia della partita: le formule sono quelle,
    // non una copia. La copia ha un dado finto e fisso, quindi il generatore vero non si muove; la partita vera non
    // cambia (stato, Azioni, Cause). Se l'azione tira il dado, si prova due volte, con il dado al minimo e al massimo:
    // resta certo solo cio' che succede in tutti e due i casi.
    public sealed partial class Partita
    {
        /// <summary>Che cosa farebbe l'azione adesso, senza farla e senza cambiare niente.</summary>
        public Anteprima Anteprima(Azione azione)
        {
            MotivoRifiuto motivo = PuoFare(azione ?? throw new ArgumentNullException(nameof(azione)));
            (int tempo, int denaro) = Costo(azione);
            if (motivo != MotivoRifiuto.Nessuno)
                return new Anteprima(motivo, tempo, denaro, new List<Variazione>(), new List<int>(), new List<CambioDiPosizione>(),
                    new List<DifesaNuova>(), null);

            var basso = new DadoDellAnteprima(0.0);
            (Partita copiaBassa, EsitoAzione esitoBasso) = Prova(azione, basso);
            List<CambioDiPosizione> cambiBassi = Cambi(copiaBassa);
            if (basso.Tiri == 0)
                return new Anteprima(motivo, tempo, denaro, new List<Variazione>(esitoBasso.Variazioni),
                    new List<int>(esitoBasso.Coinvolti), cambiBassi, Difese(copiaBassa), null, esitoBasso.Difesa);

            var alto = new DadoDellAnteprima(DadoDellAnteprima.QuasiUno);
            (Partita copiaAlta, EsitoAzione esitoAlto) = Prova(azione, alto);
            List<CambioDiPosizione> cambiAlti = Cambi(copiaAlta);

            var variazioni = Comuni(esitoBasso.Variazioni, esitoAlto.Variazioni, (a, b) => a == b);
            var coinvolti = Comuni(esitoBasso.Coinvolti, esitoAlto.Coinvolti, (a, b) => a == b);
            var cambi = Comuni(cambiBassi, cambiAlti, (a, b) => a == b);
            var difese = Comuni(Difese(copiaBassa), Difese(copiaAlta), (a, b) => a == b);

            Tiro tiro;
            EsitoScontro scontro = esitoBasso.Scontro ?? esitoAlto.Scontro;
            if (scontro != null)
            {
                int miei = scontro.Vincitore == azione.Chi ? scontro.UominiVincitore : scontro.UominiPerdente;
                int suoi = scontro.Vincitore == azione.Chi ? scontro.UominiPerdente : scontro.UominiVincitore;
                tiro = new Tiro(TipoTiro.Scontro, ProbabilitaDiVincereLoScontro(miei, suoi), scontro.Isolato);
            }
            else if ((esitoBasso.Tiro ?? esitoAlto.Tiro) != null)
            {
                tiro = esitoBasso.Tiro ?? esitoAlto.Tiro; // fermento 2c, 2g
            }
            else if (azione.Tipo == TipoAzione.FestaDiQuartiere)
            {
                tiro = null; // fermento 2c: a caso solo chi fa conoscenza, non come va la festa
            }
            else
            {
                tiro = new Tiro(TipoTiro.DenunciaScoperta, Parametri.ProbabilitaDenunciaScoperta, null);
            }

            EsitoDifesa difesa = esitoBasso.Difesa == esitoAlto.Difesa ? esitoBasso.Difesa : null;
            return new Anteprima(motivo, tempo, denaro, variazioni, coinvolti, cambi, difese, tiro, difesa);
        }

        /// <summary>§3.4, V37: la probabilita' che vinca chi attacca, con la stessa soglia di <see cref="VinceChiAttacca"/>.</summary>
        public double ProbabilitaDiVincereLoScontro(int uominiAttaccante, int uominiDifensore) =>
            uominiAttaccante == uominiDifensore ? Parametri.ProbabilitaParita
            : uominiAttaccante > uominiDifensore ? 1 - Parametri.ProbabilitaSfavorito
            : Parametri.ProbabilitaSfavorito;

        private (Partita Copia, EsitoAzione Esito) Prova(Azione azione, IRng dado)
        {
            var copia = new Partita(this, dado);
            return (copia, copia.Esegui(azione));
        }

        /// <summary>Chi sta in una posizione diversa nella copia rispetto a questa partita.</summary>
        private List<CambioDiPosizione> Cambi(Partita copia)
        {
            var cambi = new List<CambioDiPosizione>();
            for (int id = 0; id < Quartiere.Abitanti.Count; id++)
            {
                Posizione prima = PosizioneDi(Quartiere.Abitanti[id]);
                Posizione dopo = copia.PosizioneDi(copia.Quartiere.Abitanti[id]);
                if (!prima.Equals(dopo)) cambi.Add(new CambioDiPosizione(id, prima, dopo));
            }

            return cambi;
        }

        /// <summary>Gli isolati con una difesa diversa nella copia rispetto a questa partita.</summary>
        private List<DifesaNuova> Difese(Partita copia)
        {
            var difese = new List<DifesaNuova>();
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Fazione fazione in _fazioni)
                {
                    int fino = copia.Quartiere.Isolati[isolato.Id].DifesoFinoA(fazione.Id);
                    if (fino != isolato.DifesoFinoA(fazione.Id)) difese.Add(new DifesaNuova(isolato.Id, fazione.Id, fino));
                }

            return difese;
        }

        /// <summary>Gli elementi di <paramref name="a"/> che hanno un uguale in <paramref name="b"/>, ognuno usato una volta.</summary>
        private static List<T> Comuni<T>(IReadOnlyList<T> a, IReadOnlyList<T> b, Func<T, T, bool> uguali)
        {
            var usati = new bool[b.Count];
            var comuni = new List<T>();
            foreach (T x in a)
                for (int j = 0; j < b.Count; j++)
                {
                    if (usati[j] || !uguali(x, b[j])) continue;
                    usati[j] = true;
                    comuni.Add(x);
                    break;
                }

            return comuni;
        }

        /// <summary>Copia completa e indipendente, con un altro generatore. Il rivale della copia non agisce.</summary>
        private Partita(Partita o, IRng dado)
        {
            Impostazioni = o.Impostazioni;
            Parametri = o.Parametri;
            Rivale = o.Rivale;
            TipoDiQuartiere = o.TipoDiQuartiere; // T62
            TipoDiPartenza = o.TipoDiPartenza; // T63
            _rng = dado;

            var abitanti = new Abitante[o.Quartiere.Abitanti.Count];
            for (int i = 0; i < abitanti.Length; i++) abitanti[i] = o.Quartiere.Abitanti[i].Copia();
            var isolati = new Isolato[o.Quartiere.Isolati.Count];
            for (int i = 0; i < isolati.Length; i++)
            {
                IReadOnlyList<Abitante> vecchi = o.Quartiere.Isolati[i].Abitanti;
                var nuovi = new Abitante[vecchi.Count];
                for (int j = 0; j < nuovi.Length; j++) nuovi[j] = abitanti[vecchi[j].Id];
                isolati[i] = o.Quartiere.Isolati[i].Copia(nuovi);
            }

            // Fermento 2: la rete puo' cambiare (legami nuovi): con le regole della parte 2 la copia ha la sua.
            Quartiere = new Quartiere(isolati, abitanti, o.Parametri.Lavori || o.Parametri.StoriePossibili ? o.Quartiere.Rete.Copia() : o.Quartiere.Rete);
            _fazioni = new Fazione[o._fazioni.Length];
            for (int i = 0; i < _fazioni.Length; i++) _fazioni[i] = o._fazioni[i].Copia();
            Cause = o.Cause.Copia();
            _assemblee.AddRange(o._assemblee);
            _azioni.AddRange(o._azioni);
            _voci.AddRange(o._voci);
            _piani.AddRange(o._piani); // rivale vivo 1a
            PianoDelRivale = o.PianoDelRivale;
            TemperamentoRivale = o.TemperamentoRivale; // 1b
            _vociDelParco.AddRange(o._vociDelParco);
            CopiaLaParte3(o);
            CopiaIlFermento(o, dado);
            CopiaLaParte2(o, dado);
            CopiaLaParte4(o, dado);
            CopiaLaParte5(o);
            CopiaLeMosseNuove(o); // rivale vivo 2
            CopiaLAscolto(o, dado); // rivale vivo 3
            CopiaLaTrattativa(o, dado); // rivale vivo 4
            CopiaGliIncarichi(o); // T61
            CopiaIQuartieri(o); // T62
            CopiaSenzaScadenza(o); // T71
            IncertiNascosti = o.IncertiNascosti; // fermento 3c: solo quello che vede il giocatore
            _turnoDelRivale = o._turnoDelRivale;
            Settimana = o.Settimana;
            Esito = o.Esito;
            Comportamento = null;

            _prossimoEvento = o._prossimoEvento;
            _ultimoEvento = o._ultimoEvento;
            _fabbriche = o._fabbriche;
            _retataPronta = o._retataPronta;
            _settimanaUltimoEvento = o._settimanaUltimoEvento;
            _assembleaDelRivale = o._assembleaDelRivale;
            EventoInAttesa = o.EventoInAttesa;
        }

        /// <summary>Il dado della copia: sempre lo stesso numero; conta quante volte e' stato tirato.</summary>
        private sealed class DadoDellAnteprima : IRng
        {
            /// <summary>Il double piu' grande sotto 1: con 0 e con questo ogni soglia "tiro &lt; p" va in tutti e due i modi.</summary>
            public const double QuasiUno = 1 - 1.0 / (1L << 53);

            private readonly double _valore;

            public DadoDellAnteprima(double valore) => _valore = valore;

            public int Tiri { get; private set; }

            public double ProssimoDouble()
            {
                Tiri++;
                return _valore;
            }

            public int ProssimoIntero(int max)
            {
                Tiri++;
                return (int)(_valore * max);
            }

            public double ProssimaGaussiana()
            {
                Tiri++;
                return 0;
            }
        }
    }
}
