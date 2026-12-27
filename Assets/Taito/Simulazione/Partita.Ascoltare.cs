using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Rivale vivo 3: un informatore, dalla settimana Da alla settimana FinoA comprese.</summary>
    public sealed record Informatore(int Abitante, int Da, int FinoA);

    /// <summary>
    /// Un rivale vivo, parte 3 (docs/PASSO_RIVALE_VIVO.md): Ascoltare. Una persona che ti segue o lavora per te, vicino al
    /// rivale, ti fa da informatore per qualche settimana; ogni settimana puo' essere scoperta. Il rivale non spia: sa gia'
    /// tutto quello che e' pubblico. Tutto [inventata per il gioco].
    /// </summary>
    public sealed partial class Partita
    {
        private const int SemeDellAscolto = 0x0A5C01;

        private IRng _rngAscolto;
        private readonly List<Informatore> _informatori = new List<Informatore>();
        private readonly Dictionary<int, int> _bruciatiFinoA = new Dictionary<int, int>();
        private bool _pianoScoperto;

        private void PreparaLAscolto() => _rngAscolto = new Rng(Impostazioni.Seme ^ SemeDellAscolto);

        private void CopiaLAscolto(Partita o, IRng dado)
        {
            _rngAscolto = dado;
            _informatori.AddRange(o._informatori);
            foreach (KeyValuePair<int, int> kv in o._bruciatiFinoA) _bruciatiFinoA[kv.Key] = kv.Value;
            _pianoScoperto = o._pianoScoperto;
        }

        /// <summary>3: gli informatori di adesso, in ordine di arrivo.</summary>
        public IReadOnlyList<Informatore> Informatori => _informatori;

        /// <summary>3: finche' c'e' almeno un informatore sai il piano esatto, il temperamento, i crediti del rivale.</summary>
        public bool HaUnInformatore => _informatori.Count > 0;

        /// <summary>3: e' un tuo informatore adesso.</summary>
        public bool EInformatore(int abitante) => _informatori.Exists(i => i.Abitante == abitante);

        /// <summary>3: fino a quale settimana la persona, scoperta, non si puo' riusare (0: mai scoperta).</summary>
        public int BruciatoFinoA(int abitante) => _bruciatiFinoA.TryGetValue(abitante, out int fino) ? fino : 0;

        /// <summary>3: quanti informatori puoi avere: uno, due se tieni almeno 3 isolati.</summary>
        public int LimiteInformatori(IdFazione chi)
        {
            int tenuti = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == chi) tenuti++;
            return tenuti >= Parametri.IsolatiPerDueInformatori ? 2 : 1;
        }

        /// <summary>3: la probabilita' a settimana che l'informatore sia scoperto (dipende dal carattere).</summary>
        public double ProbabilitaScoperto(Abitante abitante)
        {
            ParametriSimulazione p = Parametri;
            switch (abitante.Carattere)
            {
                case Carattere.Riservato: return p.ProbabilitaInformatoreScopertoRiservato;
                case Carattere.Festaiolo: return p.ProbabilitaInformatoreScopertoFestaiolo;
                default: return p.ProbabilitaInformatoreScoperto;
            }
        }

        /// <summary>3: il rivale deve cambiare piano (un informatore e' stato scoperto); lo spegne il piano nuovo.</summary>
        internal bool PianoScoperto => _pianoScoperto;

        private MotivoRifiuto RequisitiAscoltare(Azione azione)
        {
            if (!Parametri.Ascoltare || azione.Chi != IdFazione.Giocatore) return MotivoRifiuto.BersaglioNonValido;
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            if (abitante == null) return MotivoRifiuto.BersaglioNonValido;
            IdFazione chi = azione.Chi, altra = Altra(chi);
            if (EInformatore(abitante.Id)) return MotivoRifiuto.GiaInformatore;
            if (SettimanaInCorso <= BruciatoFinoA(abitante.Id)) return MotivoRifiuto.InformatoreBruciato;
            if (!PosizioneDi(abitante).Segue(chi) && abitante.LavoraPer != chi) return MotivoRifiuto.NeTiSegueNeLavora;
            Isolato dove = Quartiere.Isolati[abitante.Isolato];
            bool vicino = dove.TenutoDa == altra || dove.Uomini(altra) > 0;
            foreach (Isolato b in Quartiere.Isolati)
                vicino |= b.TenutoDa == altra && Rete.Confinanti(b.Id, dove.Id);
            if (!vicino) return MotivoRifiuto.LontanoDalRivale;
            return _informatori.Count >= LimiteInformatori(chi) ? MotivoRifiuto.TroppiInformatori : MotivoRifiuto.Nessuno;
        }

        private void Ascolta(Abitante abitante) =>
            _informatori.Add(new Informatore(abitante.Id, SettimanaInCorso, SettimanaInCorso + Parametri.SettimaneInformatore - 1));

        /// <summary>
        /// 3, nello scatto: per ogni informatore, in ordine di arrivo, il tiro della settimana. Se e' scoperto: sostegno per te
        /// -8 a chi abita nel suo isolato, con la banda paura di lei +15 all'informatore, non si riusa per 8 settimane, e il
        /// rivale cambia piano. Alla fine della sua ultima settimana smette.
        /// </summary>
        private void GliInformatori()
        {
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            for (int i = 0; i < _informatori.Count; i++)
            {
                Informatore inf = _informatori[i];
                Abitante abitante = Quartiere.Abitanti[inf.Abitante];
                if (_rngAscolto.ProssimoDouble() < ProbabilitaScoperto(abitante))
                {
                    foreach (Abitante a in Quartiere.Isolati[abitante.Isolato].Abitanti)
                        Varia(a, IdFazione.Giocatore, Grandezza.Sostegno, -p.CaloSostegnoInformatoreScoperto, Causa.Informatore);
                    if (Rivale == TipoRivale.BandaDelMercato)
                        Varia(abitante, IdFazione.Rivale, Grandezza.Paura, p.PauraInformatoreScoperto, Causa.Informatore);
                    _bruciatiFinoA[abitante.Id] = settimana + p.SettimaneInformatoreBruciato;
                    _pianoScoperto = PianoDelRivale != null;
                    _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.InformatoreScoperto, IdFazione.Giocatore,
                        abitante.Isolato, abitante.Id));
                    _informatori.RemoveAt(i--);
                }
                else if (settimana >= inf.FinoA)
                {
                    _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.InformatoreFinito, IdFazione.Giocatore,
                        abitante.Isolato, abitante.Id));
                    _informatori.RemoveAt(i--);
                }
            }
        }
    }
}
