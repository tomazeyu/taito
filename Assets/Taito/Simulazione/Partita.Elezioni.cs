using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Fermento 4: com'e' andato il voto, isolato per isolato.</summary>
    public sealed class RisultatoElezioni
    {
        internal RisultatoElezioni(int settimana, int[] tu, int[] rivale, int[] astenuti)
        {
            Settimana = settimana;
            _tu = tu;
            _rivale = rivale;
            _astenuti = astenuti;
            foreach (int n in tu) TotaleTu += n;
            foreach (int n in rivale) TotaleRivale += n;
            foreach (int n in astenuti) TotaleAstenuti += n;
            Vincitore = TotaleTu > TotaleRivale ? IdFazione.Giocatore : TotaleRivale > TotaleTu ? IdFazione.Rivale : (IdFazione?)null;
        }

        private readonly int[] _tu, _rivale, _astenuti;

        /// <summary>La settimana del voto.</summary>
        public int Settimana { get; }
        public int TotaleTu { get; }
        public int TotaleRivale { get; }
        public int TotaleAstenuti { get; }

        /// <summary>Chi ha vinto; null a pari voti.</summary>
        public IdFazione? Vincitore { get; }

        public int Voti(int isolato, IdFazione chi) => chi == IdFazione.Giocatore ? _tu[isolato] : _rivale[isolato];
        public int Astenuti(int isolato) => _astenuti[isolato];
    }

    // Fermento parte 4: le elezioni di quartiere a meta' partita. Tutte le regole [inventata per il gioco].
    public sealed partial class Partita
    {
        private RisultatoElezioni _elezioni;

        /// <summary>Il risultato del voto (null prima, o senza elezioni).</summary>
        public RisultatoElezioni Elezioni => _elezioni;

        /// <summary>
        /// La settimana del voto: a meta' partita. Senza scadenza (T71) la prima, poi una ogni
        /// <see cref="ParametriSimulazione.SettimaneTraElezioni"/>: e' sempre quella del prossimo voto (o l'unica, con la regola spenta).
        /// </summary>
        public int SettimanaDelVoto => SiRivota && _elezioni != null ? _elezioni.Settimana + Parametri.SettimaneTraElezioni : SettimanaDiMeta;

        /// <summary>T71: senza scadenza si vota di nuovo.</summary>
        private bool SiRivota => Impostazioni.SenzaScadenza && Parametri.ElezioniRicorrenti;

        /// <summary>Le elezioni sono annunciate (le 4 settimane prima del voto): campagna, conto sulla mappa.</summary>
        public bool CampagnaElettorale =>
            Parametri.ElezioniPossibili && (_elezioni == null || SiRivota)
            && SettimanaInCorso >= SettimanaDelVoto - Parametri.SettimaneCampagna && SettimanaInCorso < SettimanaDelVoto;

        /// <summary>In campagna feste, assemblee e volantini valgono meta' in piu', per tutte e due le parti.</summary>
        internal double QuotaCampagna => CampagnaElettorale ? Parametri.QuotaCampagna : 1;

        /// <summary>La prima settimana senza il premio: 8 dopo il voto; senza scadenza (T71) quella del voto dopo.</summary>
        public int FineDelPremio => _elezioni == null ? 0 : SiRivota ? SettimanaDelVoto : _elezioni.Settimana + Parametri.SettimaneEdificiAMeta;

        /// <summary>Chi ha vinto le elezioni paga la meta' i suoi edifici, per 8 settimane dal voto.</summary>
        public bool EdificiAMeta(IdFazione chi) =>
            _elezioni != null && _elezioni.Vincitore == chi && SettimanaInCorso < FineDelPremio;

        /// <summary>
        /// Per chi voterebbe adesso: chi segue, lavora o si piega vota per quella parte (chi si piega dove c'e' un posto di
        /// polizia che funziona contro chi lo piega vota libero); gli altri per chi sostengono di piu', se arriva a 30,
        /// altrimenti si astengono (null).
        /// </summary>
        public IdFazione? Voto(Abitante a)
        {
            Posizione posizione = PosizioneDi(a);
            foreach (Fazione f in _fazioni)
            {
                if (posizione.Segue(f.Id) || posizione.LavoraPer(f.Id)) return f.Id;
                if (posizione.SiPiega(f.Id) && !VotaLibero(a, f.Id)) return f.Id;
            }

            double tu = a.Sostegno(IdFazione.Giocatore), rivale = a.Sostegno(IdFazione.Rivale);
            if (Math.Max(tu, rivale) < Parametri.SostegnoVotoLibero || tu == rivale) return null;
            return tu > rivale ? IdFazione.Giocatore : IdFazione.Rivale;
        }

        private bool VotaLibero(Abitante a, IdFazione chiLoPiega) =>
            Aperto(Quartiere.Isolati[a.Isolato], TipoEdificio.Polizia) && PoliziaControDi(chiLoPiega);

        /// <summary>
        /// La stima prima del voto, senza svelare chi e' incerto: i voti sicuri e quanti sono incerti (in tutto il
        /// quartiere con isolato -1).
        /// </summary>
        public (int Tu, int Rivale, int Incerti, int Astenuti) StimaDelVoto(int isolato = -1)
        {
            int tu = 0, rivale = 0, incerti = 0, astenuti = 0;
            IEnumerable<Abitante> chi = isolato < 0 ? Quartiere.Abitanti : Quartiere.Isolati[isolato].Abitanti;
            foreach (Abitante a in chi)
            {
                if (Incerto(a))
                {
                    incerti++;
                    continue;
                }

                IdFazione? voto = Voto(a);
                if (voto == IdFazione.Giocatore) tu++;
                else if (voto == IdFazione.Rivale) rivale++;
                else astenuti++;
            }

            return (tu, rivale, incerti, astenuti);
        }

        /// <summary>All'inizio della settimana del voto: si vota, e chi vince prende il premio.</summary>
        private void Vota()
        {
            if (!Parametri.ElezioniPossibili || (_elezioni != null && !SiRivota) || SettimanaInCorso != SettimanaDelVoto) return;
            int n = Quartiere.Isolati.Count;
            int[] tu = new int[n], rivale = new int[n], astenuti = new int[n];
            foreach (Abitante a in Quartiere.Abitanti)
            {
                IdFazione? voto = Voto(a);
                if (voto == IdFazione.Giocatore) tu[a.Isolato]++;
                else if (voto == IdFazione.Rivale) rivale[a.Isolato]++;
                else astenuti[a.Isolato]++;
            }

            _elezioni = new RisultatoElezioni(SettimanaInCorso, tu, rivale, astenuti);
            if (_elezioni.Vincitore.HasValue) Fazione(_elezioni.Vincitore.Value).Denaro += Parametri.PremioElezioni;
            _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.Elezioni,
                _elezioni.Vincitore ?? IdFazione.Giocatore, Quanti: _elezioni.Vincitore.HasValue ? 0 : 1));
        }

        /// <summary>Le azioni che costruiscono (edifici e parco, anche ampliati): a meta' prezzo per chi ha vinto.</summary>
        private static bool CostruisceQualcosa(TipoAzione tipo) =>
            Costruisce(tipo) || tipo == TipoAzione.ParcoConIVicini || tipo == TipoAzione.ParcoAPagamento || tipo == TipoAzione.Ampliare;
    }
}
