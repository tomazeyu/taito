using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Fermento parte 2: edifici nuovi (centro sociale, campo sportivo, mensa, covo), illuminare e ripulire, festa, volantini,
    // collaboratori, far incontrare due persone, portare via un uomo alla banda. Ogni voce ha il suo interruttore; con tutti
    // spenti niente di qui cambia la partita. Ogni sorteggio nuovo ha il suo generatore, ricavato dal seme.
    // [inventata per il gioco, dove non e' detto altro]
    public sealed partial class Partita
    {
        private const int SemeDeiLegami = 0x2B7D41A3;
        private const int SemeDelleFeste = 0x51C0FE77;
        private const int SemeDegliUomini = 0x0D93B6E5;

        private IRng _rngLegami, _rngFeste, _rngUomini;
        private int[] _ultimaFesta, _ultimiVolantini, _illuminatoFinoA;
        private readonly int[] _ultimoIncontro = new int[2];
        private readonly int[] _ultimoUomoPortatoVia = new int[2];
        private readonly List<Collaboratore> _collaboratori = new List<Collaboratore>();
        private readonly List<FattoLavori> _fattiLavori = new List<FattoLavori>();
        private readonly HashSet<int> _collaboratoriNonPagati = new HashSet<int>();

        private void PreparaLaParte2()
        {
            _rngLegami = new Rng(Impostazioni.Seme ^ SemeDeiLegami);
            _rngFeste = new Rng(Impostazioni.Seme ^ SemeDelleFeste);
            _rngUomini = new Rng(Impostazioni.Seme ^ SemeDegliUomini);
            int n = Quartiere.Isolati.Count;
            _ultimaFesta = new int[n * 2];
            _ultimiVolantini = new int[n * 2];
            _illuminatoFinoA = new int[n];
        }

        private void CopiaLaParte2(Partita o, IRng dado)
        {
            _rngLegami = _rngFeste = _rngUomini = dado;
            _ultimaFesta = (int[])o._ultimaFesta.Clone();
            _ultimiVolantini = (int[])o._ultimiVolantini.Clone();
            _illuminatoFinoA = (int[])o._illuminatoFinoA.Clone();
            Array.Copy(o._ultimoIncontro, _ultimoIncontro, 2);
            Array.Copy(o._ultimoUomoPortatoVia, _ultimoUomoPortatoVia, 2);
            foreach (Collaboratore c in o._collaboratori) _collaboratori.Add(c.Copia());
            _fattiLavori.AddRange(o._fattiLavori);
            _collaboratoriNonPagati.UnionWith(o._collaboratoriNonPagati);
        }

        // ------------------------------------------------------------------ in lettura

        /// <summary>I collaboratori di tutte e due le parti, in ordine di nomina.</summary>
        public IReadOnlyList<Collaboratore> Collaboratori => _collaboratori;

        /// <summary>I fatti della parte 2, dal primo, per la cronaca.</summary>
        public IReadOnlyList<FattoLavori> FattiLavori => _fattiLavori;

        public Collaboratore CollaboratoreDi(int abitante)
        {
            foreach (Collaboratore c in _collaboratori)
                if (c.Abitante == abitante) return c;
            return null;
        }

        public Collaboratore CollaboratoreDellIsolato(int isolato, IdFazione di)
        {
            foreach (Collaboratore c in _collaboratori)
                if (c.Isolato == isolato && c.Di == di) return c;
            return null;
        }

        public int CollaboratoriDi(IdFazione di)
        {
            int n = 0;
            foreach (Collaboratore c in _collaboratori)
                if (c.Di == di) n++;
            return n;
        }

        /// <summary>2e: al massimo 3, e non piu' di uno ogni due isolati tuoi arrotondati per eccesso (uno anche senza isolati).</summary>
        public int CollaboratoriPossibili(IdFazione di) =>
            Math.Min(Parametri.CollaboratoriMassimi, Math.Max(1, (IsolatiTenuti(di) + 1) / 2));

        /// <summary>L'ultima settimana in cui l'isolato e' illuminato (0: mai).</summary>
        public int IlluminatoFinoA(int isolato) => _illuminatoFinoA[isolato];

        public bool Illuminato(int isolato) => Parametri.IlluminarePossibile && _illuminatoFinoA[isolato] >= SettimanaInCorso;

        /// <summary>La prima settimana in cui la fazione puo' rifare la festa (o i volantini) nell'isolato; 0: subito.</summary>
        public int ProssimaFesta(int isolato, IdFazione chi) =>
            Prossima(_ultimaFesta[isolato * 2 + (int)chi], Parametri.SettimaneTraFeste);

        public int ProssimiVolantini(int isolato, IdFazione chi) =>
            Prossima(_ultimiVolantini[isolato * 2 + (int)chi], Parametri.SettimaneTraVolantini);

        public int ProssimoUomoPortatoVia(IdFazione chi) => Prossima(_ultimoUomoPortatoVia[(int)chi], Parametri.SettimaneTraPortareVia);

        private static int Prossima(int ultima, int ogni) => ultima == 0 ? 0 : ultima + ogni;

        /// <summary>Ha gia' avuto uomini: ne ha, o ne ha reclutati.</summary>
        public bool HaAvutoUomini(IdFazione chi)
        {
            if (UominiTotali(chi) > 0) return true;
            foreach (AzioneFatta a in _azioni)
                if (a.Fatta && a.Azione.Chi == chi && a.Azione.Tipo == TipoAzione.Reclutare) return true;
            return false;
        }

        /// <summary>Chi verrebbe alla festa adesso: chi ti conosce li', piu' i suoi conoscenti socievoli dei confinanti.</summary>
        public List<Abitante> InvitatiAllaFesta(Isolato isolato, IdFazione chi)
        {
            var invitati = new List<Abitante>();
            var presi = new HashSet<int>();
            foreach (Abitante a in isolato.Abitanti)
                if (a.Conosce(chi) && presi.Add(a.Id)) invitati.Add(a);
            var daFuori = new List<int>();
            foreach (Abitante a in new List<Abitante>(invitati))
                foreach (int id in Quartiere.Rete.Conoscenti(a.Id))
                {
                    Abitante c = Quartiere.Abitanti[id];
                    if (c.Isolato != isolato.Id && Rete.Confinanti(c.Isolato, isolato.Id) && c.Socievolezza >= Parametri.SocievolezzaFesta
                        && presi.Add(id))
                        daFuori.Add(id);
                }

            daFuori.Sort();
            foreach (int id in daFuori) invitati.Add(Quartiere.Abitanti[id]);
            return invitati;
        }

        /// <summary>La festa si puo' rovinare: c'e' la banda rivale con uomini li'.</summary>
        public bool FestaARischio(Isolato isolato, IdFazione chi) =>
            Altra(chi) == IdFazione.Rivale ? Rivale == TipoRivale.BandaDelMercato && isolato.Uomini(IdFazione.Rivale) > 0
                : isolato.Uomini(IdFazione.Giocatore) > 0;

        /// <summary>2e: li' c'e' un collaboratore dell'altra parte che difende: l'intimidazione fa meta' effetto.</summary>
        private double QuotaIntimidazione(int isolato, IdFazione chi)
        {
            if (!Parametri.CollaboratoriPossibili) return 1;
            Collaboratore c = CollaboratoreDellIsolato(isolato, Altra(chi));
            return c != null && c.Ordine == OrdineCollaboratore.Difendere ? Parametri.QuotaIntimidireDifeso : 1;
        }

        /// <summary>T59, sola lettura: di quanto salirebbe il sospetto di <paramref name="denunciata"/> con una denuncia adesso.</summary>
        public double SospettoDaUnaDenuncia(IdFazione denunciata) => Parametri.SospettoDenuncia + SospettoDelCovo(denunciata);

        /// <summary>2a: con un covo aperto nei suoi isolati, una denuncia contro la fazione vale di piu'.</summary>
        private double SospettoDelCovo(IdFazione denunciata)
        {
            if (!Parametri.CovoPossibile) return 0;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (Aperto(isolato, TipoEdificio.Covo) && isolato.Edificio(TipoEdificio.Covo).Di == denunciata) return Parametri.SospettoDenunciaCovo;
            return 0;
        }

        /// <summary>2a: all'assemblea, con il centro sociale aperto, punti in piu' a chi viene (il piccolo la meta').</summary>
        private double BonusAssembleaCentro(Isolato isolato)
        {
            if (!Parametri.CentroSocialePossibile || !Aperto(isolato, TipoEdificio.CentroSociale)) return 0;
            return isolato.Edificio(TipoEdificio.CentroSociale).Piccolo(SettimanaInCorso)
                ? EffettoPiccolo(Parametri.AssembleaCentro)
                : Parametri.AssembleaCentro;
        }

        /// <summary>2a: la mensa aperta aggiunge al fondo della salute (si somma all'ambulatorio).</summary>
        private double AiutoMensa(int isolato)
        {
            if (!Parametri.MensaPossibile) return 0;
            Isolato b = Quartiere.Isolati[isolato];
            if (!Aperto(b, TipoEdificio.Mensa)) return 0;
            return b.Edificio(TipoEdificio.Mensa).Piccolo(SettimanaInCorso) ? EffettoPiccolo(Parametri.SaluteMensa) : Parametri.SaluteMensa;
        }

        /// <summary>2a: la mensa aperta abbassa il fondo del rancore verso chi tiene l'isolato.</summary>
        private double RiduzioneRancoreMensa(Isolato isolato, IdFazione fazione, IdFazione?[] tenuti)
        {
            if (!Parametri.MensaPossibile || tenuti[isolato.Id] != fazione || !Aperto(isolato, TipoEdificio.Mensa)) return 0;
            return isolato.Edificio(TipoEdificio.Mensa).Piccolo(SettimanaInCorso)
                ? EffettoPiccolo(Parametri.FondoRancoreMensa)
                : Parametri.FondoRancoreMensa;
        }

        /// <summary>2b: l'ambiente in piu' mentre l'isolato e' illuminato.</summary>
        private double AmbienteIlluminato(Isolato isolato) => Illuminato(isolato.Id) ? Parametri.AmbienteIlluminare : 0;

        // ------------------------------------------------------------------ azioni

        internal static bool AzioneDeiLavori(TipoAzione tipo) =>
            tipo == TipoAzione.IlluminareERipulire || tipo == TipoAzione.FestaDiQuartiere || tipo == TipoAzione.Volantini
            || tipo == TipoAzione.NominareCollaboratore || tipo == TipoAzione.OrdineCollaboratore
            || tipo == TipoAzione.RevocareCollaboratore || tipo == TipoAzione.FarIncontrare || tipo == TipoAzione.PortareViaUnUomo;

        private (int Tempo, int Denaro) CostoLavori(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            switch (azione.Tipo)
            {
                case TipoAzione.IlluminareERipulire: return (p.TempoIlluminare, p.CostoIlluminare);
                case TipoAzione.FestaDiQuartiere: return (p.TempoFesta, p.CostoFesta);
                case TipoAzione.Volantini: return (p.TempoVolantini, p.CostoVolantini);
                case TipoAzione.NominareCollaboratore: return (p.TempoCollaboratore, 0);
                case TipoAzione.FarIncontrare: return (p.TempoAzione, 0);
                case TipoAzione.PortareViaUnUomo: return (p.TempoPortareVia, p.CostoPortareVia);
                default: return (0, 0);
            }
        }

        private MotivoRifiuto RequisitiLavori(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            IdFazione chi = azione.Chi;
            IdFazione altra = Altra(chi);
            int settimana = SettimanaInCorso;
            Isolato isolato = IsolatoValido(azione.Bersaglio);
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            switch (azione.Tipo)
            {
                case TipoAzione.IlluminareERipulire:
                    if (!p.IlluminarePossibile || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (isolato.TenutoDa != chi) return MotivoRifiuto.IsolatoNonTuo;
                    return Illuminato(isolato.Id) ? MotivoRifiuto.GiaIlluminato : MotivoRifiuto.Nessuno;

                case TipoAzione.FestaDiQuartiere:
                {
                    if (!p.FestaPossibile || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    int conTe = 0;
                    foreach (Abitante a in isolato.Abitanti)
                        if (PosizioneDi(a).StaCon(chi)) conTe++;
                    if (conTe < p.PersoneFesta) return MotivoRifiuto.PocheConTe;
                    return settimana < ProssimaFesta(isolato.Id, chi) ? MotivoRifiuto.TroppoPresto : MotivoRifiuto.Nessuno;
                }

                case TipoAzione.Volantini:
                    if (!p.VolantiniPossibili || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    return settimana < ProssimiVolantini(isolato.Id, chi) ? MotivoRifiuto.TroppoPresto : MotivoRifiuto.Nessuno;

                case TipoAzione.NominareCollaboratore:
                {
                    if (!p.CollaboratoriPossibili || abitante == null || azione.Quanti < 0 || azione.Quanti > (int)OrdineCollaboratore.Aiutare)
                        return MotivoRifiuto.BersaglioNonValido;
                    if (Quartiere.Isolati[abitante.Isolato].TenutoDa != chi) return MotivoRifiuto.IsolatoNonTuo;
                    if (!EMilitante(abitante, chi) && abitante.LavoraPer != chi) return MotivoRifiuto.NonPuoCollaborare;
                    if (CollaboratoreDi(abitante.Id) != null || CollaboratoreDellIsolato(abitante.Isolato, chi) != null)
                        return MotivoRifiuto.GiaCollaboratore;
                    return CollaboratoriDi(chi) >= CollaboratoriPossibili(chi) ? MotivoRifiuto.TroppiCollaboratori : MotivoRifiuto.Nessuno;
                }

                case TipoAzione.OrdineCollaboratore:
                case TipoAzione.RevocareCollaboratore:
                {
                    if (!p.CollaboratoriPossibili || abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    Collaboratore c = CollaboratoreDi(abitante.Id);
                    if (c == null || c.Di != chi) return MotivoRifiuto.NonECollaboratore;
                    if (azione.Tipo == TipoAzione.RevocareCollaboratore) return MotivoRifiuto.Nessuno;
                    if (azione.Quanti < 0 || azione.Quanti > (int)OrdineCollaboratore.Aiutare) return MotivoRifiuto.BersaglioNonValido;
                    return (int)c.Ordine == azione.Quanti ? MotivoRifiuto.OrdineGiaDato : MotivoRifiuto.Nessuno;
                }

                case TipoAzione.FarIncontrare:
                {
                    Abitante altro = AbitanteValido(azione.Da);
                    if (!p.FarIncontrarePossibile || abitante == null || altro == null || abitante.Id == altro.Id)
                        return MotivoRifiuto.BersaglioNonValido;
                    if (_ultimoIncontro[(int)chi] == settimana) return MotivoRifiuto.GiaFattoIncontrare;
                    if (!abitante.Conosce(chi) || !altro.Conosce(chi)) return MotivoRifiuto.NonTiConoscono;
                    if (!PosizioneDi(abitante).StaCon(chi) && !PosizioneDi(altro).StaCon(chi)) return MotivoRifiuto.NessunaStaConTe;
                    if (abitante.Isolato != altro.Isolato && !Rete.Confinanti(abitante.Isolato, altro.Isolato)) return MotivoRifiuto.TroppoLontani;
                    if (Quartiere.Rete.SiConoscono(abitante.Id, altro.Id)) return MotivoRifiuto.SiConosconoGia;
                    bool pieni = Quartiere.Rete.Conoscenti(abitante.Id).Count >= p.ConoscentiMassimiNuovi
                                 || Quartiere.Rete.Conoscenti(altro.Id).Count >= p.ConoscentiMassimiNuovi;
                    return pieni ? MotivoRifiuto.TroppiConoscenti : MotivoRifiuto.Nessuno;
                }

                case TipoAzione.PortareViaUnUomo:
                {
                    if (!p.PortareViaUnUomoPossibile || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    bool controLaBanda = altra == IdFazione.Rivale ? Rivale == TipoRivale.BandaDelMercato : true;
                    if (!controLaBanda) return MotivoRifiuto.SoloControLaBanda;
                    if (isolato.Uomini(altra) == 0) return MotivoRifiuto.NessunUomoDelRivale;
                    bool segue = false;
                    foreach (Abitante a in isolato.Abitanti) segue |= PosizioneDi(a).Segue(chi);
                    if (!segue) return MotivoRifiuto.NessunoTiSegue;
                    return settimana < ProssimoUomoPortatoVia(chi) ? MotivoRifiuto.TroppoPresto : MotivoRifiuto.Nessuno;
                }

                default:
                    return MotivoRifiuto.BersaglioNonValido;
            }
        }

        /// <summary>Le azioni della parte 2; falso se l'azione non e' sua.</summary>
        private bool ApplicaLavori(Azione azione, EsitoAzione esito)
        {
            if (!AzioneDeiLavori(azione.Tipo)) return false;
            IdFazione chi = azione.Chi;
            Isolato isolato = IsolatoValido(azione.Bersaglio);
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            switch (azione.Tipo)
            {
                case TipoAzione.IlluminareERipulire: Illumina(isolato, chi); break;
                case TipoAzione.FestaDiQuartiere: FaiLaFesta(isolato, chi, esito); break;
                case TipoAzione.Volantini: Volantina(isolato, chi, esito); break;
                case TipoAzione.NominareCollaboratore:
                    _collaboratori.Add(new Collaboratore(chi, abitante.Id, abitante.Isolato, (OrdineCollaboratore)azione.Quanti, SettimanaInCorso));
                    esito.ListaCoinvolti.Add(abitante.Id);
                    break;
                case TipoAzione.OrdineCollaboratore: CollaboratoreDi(abitante.Id).Ordine = (OrdineCollaboratore)azione.Quanti; break;
                case TipoAzione.RevocareCollaboratore: _collaboratori.Remove(CollaboratoreDi(abitante.Id)); break;
                case TipoAzione.FarIncontrare:
                {
                    Abitante altro = AbitanteValido(azione.Da);
                    _ultimoIncontro[(int)chi] = SettimanaInCorso;
                    if (Quartiere.Rete.Collega(abitante.Id, altro.Id, Parametri.ConoscentiMassimiNuovi))
                        _fattiLavori.Add(new FattoLavori(SettimanaInCorso, TipoFattoLavori.Incontro, chi, abitante.Isolato, abitante.Id, altro.Id));
                    esito.ListaCoinvolti.Add(abitante.Id);
                    esito.ListaCoinvolti.Add(altro.Id);
                    break;
                }

                case TipoAzione.PortareViaUnUomo: PortaViaUnUomo(isolato, chi, esito); break;
            }

            return true;
        }

        /// <summary>2b: ambiente in piu' per 6 settimane, via le macerie, meno paura di tutte e due le parti.</summary>
        private void Illumina(Isolato isolato, IdFazione chi)
        {
            _illuminatoFinoA[isolato.Id] = SettimanaInCorso + Parametri.SettimaneIlluminare - 1;
            SgomberaMacerie(isolato);
            AggiornaAmbienti();
            foreach (Fazione fazione in _fazioni)
                foreach (Abitante a in isolato.Abitanti)
                    Varia(a, fazione.Id, Grandezza.Paura, -Parametri.PauraIlluminare, Causa.Illuminare);
        }

        /// <summary>2c: la festa. Con la banda rivale li', meta' delle volte la rovina: meta' effetto e paura.</summary>
        private void FaiLaFesta(Isolato isolato, IdFazione chi, EsitoAzione esito)
        {
            ParametriSimulazione p = Parametri;
            IdFazione altra = Altra(chi);
            _ultimaFesta[isolato.Id * 2 + (int)chi] = SettimanaInCorso;
            List<Abitante> invitati = InvitatiAllaFesta(isolato, chi);
            bool rovinata = false;
            if (FestaARischio(isolato, chi))
            {
                rovinata = _rngFeste.ProssimoDouble() < p.ProbabilitaFestaRovinata;
                esito.Tiro = new Tiro(TipoTiro.FestaRovinata, p.ProbabilitaFestaRovinata, isolato.Id);
            }

            double quota = rovinata ? 0.5 : 1;
            bool attivistaRivale = Rivale == TipoRivale.AttivistaRivale && Fazione(altra).InScena;
            foreach (Abitante a in invitati)
            {
                Convince(a, chi, p.SostegnoFesta * quota * QuotaCampagna * QuotaRiunioniDelQuartiere * FattoreRiunioni(a), Causa.Festa); // 3a, 4: elezioni; T62
                if (attivistaRivale) Varia(a, altra, Grandezza.Sostegno, p.SostegnoFestaAttivistaRivale, Causa.Festa);
                if (rovinata) Varia(a, altra, Grandezza.Paura, p.PauraFestaRovinata, Causa.Festa);
                esito.ListaCoinvolti.Add(a.Id);
            }

            isolato.Coesione = Math.Min(100, isolato.Coesione + p.CoesioneFesta * quota);
            int legami = rovinata ? p.LegamiFesta / 2 : p.LegamiFesta;
            for (int i = 0; i < legami; i++)
            {
                (int a, int b) = CoppiaACaso(invitati, invitati);
                if (a < 0) break;
                Quartiere.Rete.Collega(a, b, p.ConoscentiMassimiNuovi);
                _fattiLavori.Add(new FattoLavori(SettimanaInCorso, TipoFattoLavori.LegameDallaFesta, chi, isolato.Id, a, b));
            }

            _fattiLavori.Add(new FattoLavori(SettimanaInCorso, TipoFattoLavori.Festa, chi, isolato.Id, Quanti: invitati.Count, Rovinata: rovinata));
        }

        /// <summary>2d: un po' di sostegno a chi non sta con il rivale, mai oltre il limite; i socievoli da allora ti conoscono.</summary>
        private void Volantina(Isolato isolato, IdFazione chi, EsitoAzione esito)
        {
            ParametriSimulazione p = Parametri;
            IdFazione altra = Altra(chi);
            _ultimiVolantini[isolato.Id * 2 + (int)chi] = SettimanaInCorso;
            foreach (Abitante a in isolato.Abitanti)
            {
                if (Fazione(altra).InScena && PosizioneDi(a).StaCon(altra)) continue;
                double quanto = Math.Min(p.SostegnoVolantini * QuotaCampagna * FattoreTestardaggine(a) * FattoreRiunioni(a), // 3a, 4: elezioni
                    p.LimiteVolantini - a.Sostegno(chi));
                if (quanto > 0)
                {
                    Spinge(a, chi, quanto, Causa.Volantini);
                    esito.ListaCoinvolti.Add(a.Id);
                }

                if (a.Socievolezza >= p.SocievolezzaVolantini) a.Incontra(chi);
            }
        }

        /// <summary>2g: 60% la banda perde l'uomo (passa con te se hai gia' avuto uomini); se no l'imboscata.</summary>
        private void PortaViaUnUomo(Isolato isolato, IdFazione chi, EsitoAzione esito)
        {
            ParametriSimulazione p = Parametri;
            IdFazione altra = Altra(chi);
            _ultimoUomoPortatoVia[(int)chi] = SettimanaInCorso;
            esito.Tiro = new Tiro(TipoTiro.PortareViaUnUomo, p.ProbabilitaPortareVia, isolato.Id);
            if (_rngUomini.ProssimoDouble() < p.ProbabilitaPortareVia)
            {
                isolato.ImpostaUomini(altra, isolato.Uomini(altra) - 1);
                bool passa = HaAvutoUomini(chi);
                if (passa) Fazione(chi).UominiNonAssegnati++;
                _fattiLavori.Add(new FattoLavori(SettimanaInCorso, TipoFattoLavori.UomoPortatoVia, chi, isolato.Id, Quanti: passa ? 1 : 0));
                return;
            }

            if (isolato.Uomini(chi) > 0)
            {
                isolato.ImpostaUomini(chi, isolato.Uomini(chi) - 1);
                _fattiLavori.Add(new FattoLavori(SettimanaInCorso, TipoFattoLavori.Imboscata, chi, isolato.Id, Quanti: 1));
                return;
            }

            foreach (Abitante a in isolato.Abitanti)
                if (PosizioneDi(a).Segue(chi))
                {
                    Varia(a, altra, Grandezza.Paura, p.PauraImboscata, Causa.PortareVia);
                    esito.ListaCoinvolti.Add(a.Id);
                }

            _fattiLavori.Add(new FattoLavori(SettimanaInCorso, TipoFattoLavori.Imboscata, chi, isolato.Id));
        }

        /// <summary>Una coppia a caso (in ordine di id) tra chi non si conosce e ha posto per un conoscente; (-1, -1) se non c'e'.</summary>
        private (int A, int B) CoppiaACaso(IReadOnlyList<Abitante> da, IReadOnlyList<Abitante> verso)
        {
            int massimo = Parametri.ConoscentiMassimiNuovi;
            var coppie = new List<(int, int)>();
            var viste = new HashSet<long>();
            foreach (Abitante a in da)
            {
                if (Quartiere.Rete.Conoscenti(a.Id).Count >= massimo) continue;
                foreach (Abitante b in verso)
                {
                    if (a.Id == b.Id || Quartiere.Rete.Conoscenti(b.Id).Count >= massimo || Quartiere.Rete.SiConoscono(a.Id, b.Id)) continue;
                    int x = Math.Min(a.Id, b.Id), y = Math.Max(a.Id, b.Id);
                    if (viste.Add((long)x * 100000 + y)) coppie.Add((x, y));
                }
            }

            if (coppie.Count == 0) return (-1, -1);
            coppie.Sort();
            return coppie[_rngLegami.ProssimoIntero(coppie.Count)];
        }

        // ------------------------------------------------------------------ scatto

        /// <summary>
        /// Durante lo scatto, dopo le attivita': il centro sociale fa un legame ogni 2 settimane, il campo da' sostegno ai
        /// socievoli, il covo fa paura ai confinanti e sospetto; le luci che si spengono.
        /// </summary>
        private void LavoriNelloScatto(IdFazione?[] tenuti)
        {
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                Edificio centro = p.CentroSocialePossibile ? isolato.Edificio(TipoEdificio.CentroSociale) : null;
                if (centro != null && centro.Aperto(settimana))
                {
                    bool piccolo = centro.Piccolo(settimana);
                    int ogni = piccolo ? p.SettimaneLegameCentroPiccolo : p.SettimaneLegameCentro;
                    int massimo = piccolo ? p.LegamiCentroPiccolo : p.LegamiCentro;
                    if (centro.LegamiFatti < massimo && (settimana - centro.ProntoDa + 1) % ogni == 0)
                    {
                        var vicini = new List<Abitante>();
                        foreach (Isolato v in Quartiere.Isolati)
                            if (v.Id == isolato.Id || Rete.Confinanti(isolato.Id, v.Id))
                                vicini.AddRange(v.Abitanti);
                        (int a, int b) = CoppiaACaso(isolato.Abitanti, vicini);
                        if (a >= 0 && Quartiere.Rete.Collega(a, b, p.ConoscentiMassimiNuovi))
                        {
                            centro.LegamiFatti++;
                            _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.LegameDalCentro, tenuti[isolato.Id] ?? centro.Di,
                                isolato.Id, a, b));
                        }
                    }
                }

                Edificio campo = p.CampoSportivoPossibile ? isolato.Edificio(TipoEdificio.CampoSportivo) : null;
                if (campo != null && campo.Aperto(settimana) && tenuti[isolato.Id].HasValue)
                {
                    double piu = campo.Piccolo(settimana) ? EffettoPiccolo(p.SostegnoCampo) : p.SostegnoCampo;
                    foreach (Abitante a in isolato.Abitanti)
                        if (a.Socievolezza >= p.SocievolezzaCampo)
                            AumentaSostegno(a, tenuti[isolato.Id].Value, piu, Causa.Edifici);
                }

                if (p.CovoPossibile && Aperto(isolato, TipoEdificio.Covo))
                {
                    IdFazione di = isolato.Edificio(TipoEdificio.Covo).Di;
                    foreach (Isolato vicino in Quartiere.Isolati)
                        if (Rete.Confinanti(isolato.Id, vicino.Id) && vicino.TenutoDa != di)
                            foreach (Abitante a in vicino.Abitanti)
                                Varia(a, di, Grandezza.Paura, p.PauraCovo, Causa.Edifici);
                    AggiungiSospetto(Fazione(di), p.SospettoCovo);
                }

                if (p.IlluminarePossibile && _illuminatoFinoA[isolato.Id] == settimana)
                    _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.LuciSpente, tenuti[isolato.Id] ?? IdFazione.Giocatore, isolato.Id));
            }
        }

        /// <summary>Dopo lo scatto: il campo appena aperto fa nascere un legame con ogni confinante (il piccolo con 2).</summary>
        private void InauguraIlCampo()
        {
            if (!Parametri.CampoSportivoPossibile) return;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                Edificio campo = isolato.Edificio(TipoEdificio.CampoSportivo);
                if (campo == null || campo.HaAperto || !campo.Aperto(settimana)) continue;
                campo.HaAperto = true;
                int quanti = campo.Piccolo(settimana) ? Parametri.IsolatiCampoPiccolo : int.MaxValue;
                foreach (Isolato vicino in Quartiere.Isolati)
                {
                    if (quanti <= 0) break;
                    if (!Rete.Confinanti(isolato.Id, vicino.Id)) continue;
                    quanti--;
                    (int a, int b) = CoppiaACaso(isolato.Abitanti, vicino.Abitanti);
                    if (a < 0 || !Quartiere.Rete.Collega(a, b, Parametri.ConoscentiMassimiNuovi)) continue;
                    campo.LegamiFatti++;
                    _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.LegameDalCampo, isolato.TenutoDa ?? campo.Di, isolato.Id, a, b));
                }
            }
        }

        /// <summary>
        /// Dopo i pagamenti: i collaboratori pagati fanno il loro lavoro; chi non sta piu' con te lascia l'incarico.
        /// </summary>
        private void CollaboratoriAlLavoro()
        {
            if (!Parametri.CollaboratoriPossibili) return;
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            foreach (Collaboratore c in new List<Collaboratore>(_collaboratori))
            {
                Abitante lui = Quartiere.Abitanti[c.Abitante];
                Isolato isolato = Quartiere.Isolati[c.Isolato];
                IdFazione altra = Altra(c.Di);
                if (!PosizioneDi(lui).StaCon(c.Di))
                {
                    _collaboratori.Remove(c);
                    _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.CollaboratoreLascia, c.Di, c.Isolato, c.Abitante));
                    continue;
                }

                if (_collaboratoriNonPagati.Contains(c.Abitante))
                {
                    _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.CollaboratoreNonPagato, c.Di, c.Isolato, c.Abitante));
                    continue;
                }

                double resa = FattoreCollaboratore(Quartiere.Abitanti[c.Abitante]); // 3a: l'ambizioso rende la meta' in piu'
                switch (c.Ordine)
                {
                    case OrdineCollaboratore.Convincere:
                        foreach (Abitante a in PiuViciniASeguire(isolato, c, p.PersoneConvinceCollaboratore))
                        {
                            a.Incontra(c.Di);
                            Convince(a, c.Di, p.SostegnoParlare * p.QuotaConvinceCollaboratore * FattoreParlare(a) * resa, Causa.Collaboratore, c.Abitante);
                            _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.CollaboratoreHaParlato, c.Di, c.Isolato, c.Abitante, a.Id));
                        }

                        break;
                    case OrdineCollaboratore.Difendere:
                    {
                        int quanti = 0;
                        foreach (Abitante a in isolato.Abitanti)
                            if (Varia(a, altra, Grandezza.Paura, -p.PauraDifendereCollaboratore * resa, Causa.Collaboratore, c.Abitante) < 0) quanti++;
                        if (quanti > 0)
                            _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.CollaboratoreHaDifeso, c.Di, c.Isolato, c.Abitante, Quanti: quanti));
                        break;
                    }

                    case OrdineCollaboratore.Aiutare:
                    {
                        Fazione fazione = Fazione(c.Di);
                        if (c.UltimoAiuto != 0 && settimana < c.UltimoAiuto + p.SettimaneAiutoCollaboratore) break;
                        if (fazione.Denaro - p.CostoAiuto < p.CreditiRestantiAiutoCollaboratore) break;
                        List<Abitante> chi = PiuViciniASeguire(isolato, c, 1);
                        if (chi.Count == 0) break;
                        fazione.Denaro -= p.CostoAiuto;
                        fazione.Spende(VoceSpesa.Persone, p.CostoAiuto); // rivale vivo 6
                        Aiuta(chi[0], c.Di, resa);
                        c.UltimoAiuto = settimana;
                        _fattiLavori.Add(new FattoLavori(settimana, TipoFattoLavori.CollaboratoreHaAiutato, c.Di, c.Isolato, c.Abitante, chi[0].Id));
                        break;
                    }
                }
            }

            _collaboratoriNonPagati.Clear();
        }

        /// <summary>Nell'isolato, chi non ti segue ancora, dal sostegno piu' alto (a parita' l'id piu' basso), senza il collaboratore.</summary>
        private List<Abitante> PiuViciniASeguire(Isolato isolato, Collaboratore c, int quanti)
        {
            var candidati = new List<Abitante>();
            foreach (Abitante a in isolato.Abitanti)
                if (a.Id != c.Abitante && !PosizioneDi(a).Segue(c.Di)) candidati.Add(a);
            candidati.Sort((x, y) =>
            {
                int s = y.Sostegno(c.Di).CompareTo(x.Sostegno(c.Di));
                return s != 0 ? s : x.Id.CompareTo(y.Id);
            });
            if (candidati.Count > quanti) candidati.RemoveRange(quanti, candidati.Count - quanti);
            return candidati;
        }

        /// <summary>Le voci dei collaboratori nel conto degli affari (uscite).</summary>
        private void VociDeiCollaboratori(IdFazione chi, List<VoceAffari> uscite)
        {
            if (!Parametri.CollaboratoriPossibili) return;
            foreach (Collaboratore c in _collaboratori)
                if (c.Di == chi)
                    uscite.Add(new VoceAffari(TipoVoceAffari.Collaboratore, c.Isolato, c.Abitante, -Parametri.CreditiCollaboratore));
        }

        /// <summary>Paga un collaboratore; se i crediti non bastano, questa settimana non lavora.</summary>
        private bool PagaIlCollaboratore(Fazione fazione, VoceAffari v)
        {
            int dovuto = -v.Crediti;
            if (fazione.Denaro >= dovuto)
            {
                fazione.Denaro -= dovuto;
                fazione.Spende(VoceSpesa.Persone, dovuto); // rivale vivo 6
                return true;
            }

            _collaboratoriNonPagati.Add(v.Attivita);
            return false;
        }
    }
}
