using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Quartieri diversi, parte 1 (T61): affidare un isolato a un militante. Tutto [inventata per il gioco].
    // Con Affidare spento non si puo' fare e la partita non cambia.
    public sealed partial class Partita
    {
        private readonly List<Incarico> _incarichi = new List<Incarico>();
        private readonly List<FattoIncarico> _fattiIncarichi = new List<FattoIncarico>();

        /// <summary>I militanti che questa settimana non sono stati pagati: non parlano.</summary>
        private readonly HashSet<int> _incarichiNonPagati = new HashSet<int>();

        /// <summary>Gli incarichi in corso, dal piu' vecchio.</summary>
        public IReadOnlyList<Incarico> Incarichi => _incarichi;

        /// <summary>I fatti degli incarichi, dal piu' vecchio.</summary>
        public IReadOnlyList<FattoIncarico> FattiIncarichi => _fattiIncarichi;

        private void CopiaGliIncarichi(Partita o)
        {
            foreach (Incarico i in o._incarichi) _incarichi.Add(i.Copia());
            _fattiIncarichi.AddRange(o._fattiIncarichi);
            _incarichiNonPagati.UnionWith(o._incarichiNonPagati);
        }

        internal static bool AzioneDegliIncarichi(TipoAzione tipo) => tipo == TipoAzione.Affidare || tipo == TipoAzione.RevocareIncarico;

        private (int Tempo, int Denaro) CostoIncarichi(Azione azione) =>
            azione.Tipo == TipoAzione.Affidare ? (Parametri.TempoAffidare, 0) : (0, 0);

        /// <summary>L'incarico del militante, o null.</summary>
        public Incarico IncaricoDi(int militante)
        {
            foreach (Incarico i in _incarichi)
                if (i.Militante == militante) return i;
            return null;
        }

        public int IncarichiDi(IdFazione chi)
        {
            int n = 0;
            foreach (Incarico i in _incarichi)
                if (i.Di == chi) n++;
            return n;
        }

        /// <summary>
        /// Quanti incarichi puo' avere la fazione: 1, 2 con <see cref="ParametriSimulazione.IsolatiPerSecondoIncarico"/> isolati
        /// tenuti, 3 con <see cref="ParametriSimulazione.IsolatiPerTerzoIncarico"/>. Il rivale uno alla volta; la banda nessuno.
        /// </summary>
        public int IncarichiPossibili(IdFazione chi)
        {
            if (!Parametri.Affidare) return 0;
            if (chi == IdFazione.Rivale) return Rivale == TipoRivale.BandaDelMercato ? 0 : 1;
            int tenuti = IsolatiTenuti(chi);
            return tenuti >= Parametri.IsolatiPerTerzoIncarico ? 3 : tenuti >= Parametri.IsolatiPerSecondoIncarico ? 2 : 1;
        }

        /// <summary>Gli isolati che si possono affidare al militante: il suo e quelli confinanti, per id.</summary>
        public List<int> IsolatiDaAffidare(int militante)
        {
            var dove = new List<int>();
            if (militante < 0 || militante >= Quartiere.Abitanti.Count) return dove;
            int suo = Quartiere.Abitanti[militante].Isolato;
            foreach (Isolato b in Quartiere.Isolati)
                if (b.Id == suo || Rete.Confinanti(suo, b.Id)) dove.Add(b.Id);
            return dove;
        }

        /// <summary>Affidare: Bersaglio il militante, Da l'isolato. Revocare: Bersaglio il militante.</summary>
        private MotivoRifiuto RequisitiIncarichi(Azione azione)
        {
            if (!Parametri.Affidare) return MotivoRifiuto.BersaglioNonValido;
            IdFazione chi = azione.Chi;
            Abitante militante = AbitanteValido(azione.Bersaglio);
            if (militante == null) return MotivoRifiuto.BersaglioNonValido;
            Incarico gia = IncaricoDi(militante.Id);
            if (azione.Tipo == TipoAzione.RevocareIncarico)
                return gia != null && gia.Di == chi ? MotivoRifiuto.Nessuno : MotivoRifiuto.NessunIncarico;

            if (IncarichiPossibili(chi) == 0) return MotivoRifiuto.BersaglioNonValido;
            if (!EMilitante(militante, chi)) return MotivoRifiuto.NonEUnMilitante;
            if (gia != null) return MotivoRifiuto.GiaIncaricato;
            if (IsolatoValido(azione.Da) == null) return MotivoRifiuto.BersaglioNonValido;
            if (!IsolatiDaAffidare(militante.Id).Contains(azione.Da)) return MotivoRifiuto.IsolatoLontano;
            return IncarichiDi(chi) >= IncarichiPossibili(chi) ? MotivoRifiuto.TroppiIncarichi : MotivoRifiuto.Nessuno;
        }

        private bool ApplicaIncarichi(Azione azione)
        {
            if (!AzioneDegliIncarichi(azione.Tipo)) return false;
            if (azione.Tipo == TipoAzione.Affidare)
            {
                _incarichi.Add(new Incarico(azione.Chi, azione.Bersaglio, azione.Da, SettimanaInCorso));
                return true;
            }

            Incarico i = IncaricoDi(azione.Bersaglio);
            Finisce(i, TipoFattoIncarico.Revocato);
            return true;
        }

        private void Finisce(Incarico i, TipoFattoIncarico perche)
        {
            if (i == null) return;
            _incarichi.Remove(i);
            _fattiIncarichi.Add(new FattoIncarico(SettimanaInCorso, perche, i.Di, i.Militante, i.Isolato));
        }

        /// <summary>Le voci degli incarichi nel conto degli affari (uscite): Attivita e' il militante.</summary>
        private void VociDegliIncarichi(IdFazione chi, List<VoceAffari> uscite)
        {
            if (!Parametri.Affidare) return;
            foreach (Incarico i in _incarichi)
                if (i.Di == chi)
                    uscite.Add(new VoceAffari(TipoVoceAffari.Incarico, i.Isolato, i.Militante, -Parametri.CostoIncarico));
        }

        /// <summary>Paga un incarico; se i crediti non bastano questa settimana non parla (non conta come conto non pagato).</summary>
        private void PagaLIncarico(Fazione fazione, VoceAffari v)
        {
            int dovuto = -v.Crediti;
            if (fazione.Denaro >= dovuto)
            {
                fazione.Denaro -= dovuto;
                fazione.Spende(VoceSpesa.Persone, dovuto);
                return;
            }

            _incarichiNonPagati.Add(v.Attivita);
        }

        /// <summary>
        /// A ogni scatto, dopo i pagamenti, in ordine di incarico: smette chi ha sostegno sotto la soglia, si piega al rivale o
        /// lavora per lui; senza crediti non parla; dove il rivale ha uomini prende paura; poi parla con le persone dell'isolato
        /// piu' vicine a seguire che ancora non seguono. Se seguono tutti, l'incarico finisce.
        /// </summary>
        private void IncarichiAlLavoro()
        {
            if (!Parametri.Affidare) return;
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            foreach (Incarico i in new List<Incarico>(_incarichi))
            {
                Abitante lui = Quartiere.Abitanti[i.Militante];
                IdFazione altra = Altra(i.Di);
                Isolato isolato = Quartiere.Isolati[i.Isolato];
                if (FineDellIncarico(lui, i) is TipoFattoIncarico prima)
                {
                    Finisce(i, prima);
                    continue;
                }

                if (_incarichiNonPagati.Contains(i.Militante))
                {
                    _fattiIncarichi.Add(new FattoIncarico(settimana, TipoFattoIncarico.SenzaCrediti, i.Di, i.Militante, i.Isolato));
                    continue;
                }

                if (Fazione(altra).InScena && isolato.Uomini(altra) > 0)
                {
                    Varia(lui, altra, Grandezza.Paura, p.PauraIncarico, Causa.Incarico, lui.Id);
                    if (PosizioneDi(lui).SiPiega(altra))
                    {
                        Finisce(i, TipoFattoIncarico.SiPiega);
                        continue;
                    }
                }

                if (InTregua && isolato.TenutoDa == altra) continue; // rivale vivo 4: in tregua non si entra nei suoi isolati

                var ascoltati = new List<int>();
                double dato = 0;
                foreach (Abitante a in DaConvincere(isolato, i.Di, lui.Id, PersoneDellIncarico))
                {
                    a.Incontra(i.Di);
                    dato += Convince(a, i.Di, SostegnoDiUnaParlata(a, i.Di, p.SostegnoIncarico), Causa.Incarico, lui.Id);
                    ascoltati.Add(a.Id);
                }

                if (ascoltati.Count == 0)
                {
                    Finisce(i, TipoFattoIncarico.TuttiSeguono);
                    continue;
                }

                _fattiIncarichi.Add(new FattoIncarico(settimana, TipoFattoIncarico.HaParlato, i.Di, i.Militante, i.Isolato, ascoltati, dato));
            }

            _incarichiNonPagati.Clear();
        }

        /// <summary>Perche' l'incarico finisce prima di parlare, o null.</summary>
        private TipoFattoIncarico? FineDellIncarico(Abitante lui, Incarico i)
        {
            IdFazione altra = Altra(i.Di);
            if (lui.Sostegno(i.Di) < Parametri.SostegnoMinimoIncarico) return TipoFattoIncarico.SostegnoBasso;
            Posizione pos = PosizioneDi(lui);
            if (pos.SiPiega(altra)) return TipoFattoIncarico.SiPiega;
            if (pos.LavoraPer(altra)) return TipoFattoIncarico.LavoraPerIlRivale;
            return null;
        }

        /// <summary>Le persone dell'isolato che non seguono la fazione, quelle con piu' sostegno per lei prima, poi per id.</summary>
        private List<Abitante> DaConvincere(Isolato isolato, IdFazione di, int escluso, int quanti)
        {
            var candidati = new List<Abitante>();
            foreach (Abitante a in isolato.Abitanti)
                if (a.Id != escluso && !PosizioneDi(a).Segue(di)) candidati.Add(a);
            candidati.Sort((x, y) =>
            {
                int s = y.Sostegno(di).CompareTo(x.Sostegno(di));
                return s != 0 ? s : x.Id.CompareTo(y.Id);
            });
            if (candidati.Count > quanti) candidati.RemoveRange(quanti, candidati.Count - quanti);
            return candidati;
        }

        /// <summary>T69: con Parlare ripetuto acceso, <paramref name="chi"/> ha parlato ad <paramref name="a"/> da poco (una nuova Parlare renderebbe meno).</summary>
        internal bool SentitaDaPoco(Abitante a, IdFazione chi) => DaPoco(a.SettimanaParlato(chi));

        private bool DaPoco(int ultima) =>
            Parametri.ParlareRipetuto && ultima > 0 && SettimanaInCorso - ultima <= Parametri.SettimaneParlareRipetuto;

        /// <summary>T61, T69: Parlare di nuovo con la stessa persona entro poche settimane rende meno.</summary>
        private double QuotaParlareRipetuto(int ultima) => DaPoco(ultima) ? Parametri.QuotaParlareRipetuto : 1;

        /// <summary>
        /// Il sostegno di una parlata come per Parlare: un terzo con chi e' schierato con l'altro (V23), il carattere (3a).
        /// La testardaggine la conta <see cref="Convince"/>.
        /// </summary>
        private double SostegnoDiUnaParlata(Abitante a, IdFazione chi, double base_)
        {
            IdFazione altra = Altra(chi);
            bool schierato = Fazione(altra).InScena
                             && (a.Sostegno(altra) >= Parametri.SogliaSchierato || a.Paura(altra) >= Parametri.SogliaSchierato);
            return base_ * (schierato ? Parametri.QuotaSuGliSchierati : 1) * FattoreParlare(a);
        }
    }
}
