using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Parte 3: perche' un edificio resta chiuso una settimana.</summary>
    public enum MotivoChiuso
    {
        /// <summary>Pagato: aperto.</summary>
        Aperto,

        /// <summary>Chiuso da chi tiene l'isolato.</summary>
        ChiusoDaChiTiene,

        /// <summary>I crediti non bastano (si pagano prima i piu' vecchi).</summary>
        CreditiInsufficienti,

        /// <summary>L'isolato non e' di nessuno: nessuno paga.</summary>
        IsolatoDiNessuno,

        /// <summary>La banda rivale non paga i servizi che conquista.</summary>
        BandaRivale,

        /// <summary>Fermento 4: bruciato, finche' non si ripara.</summary>
        Incendiato,

        /// <summary>Fermento 4: blackout.</summary>
        AlBuio,

        /// <summary>Rivale vivo 2.1: sabotato, finche' non si ripara.</summary>
        Sabotato
    }

    /// <summary>
    /// Parte 3: il mantenimento di un edificio allo scatto, per la settimana dopo: chi paga, quanto, se resta aperto.
    /// <see cref="Chi"/> e' null se l'isolato non e' di nessuno.
    /// </summary>
    public sealed record PagamentoEdificio(int Isolato, int Edificio, TipoEdificio Tipo, IdFazione? Chi, int Costo, MotivoChiuso Motivo)
    {
        public bool Pagato => Motivo == MotivoChiuso.Aperto;
    }

    // Parte 3: lotti ed edifici, mantenimento, quota per la cassa comune, limite del sostegno, richieste degli abitanti.
    // Con AmbulatorioPossibile, ClinicaPossibile, ScuolaPossibile, PoliziaPossibile, QuotaPossibile e RichiestePossibili
    // spenti niente di qui cambia la partita. [inventata per il gioco, dove ParametriSimulazione non dice altro]
    public sealed partial class Partita
    {
        private readonly List<Richiesta> _richieste = new List<Richiesta>();
        private readonly int[] _ultimaRichiestaChiusa = new int[2];
        private int _prossimoEdificio = 1;

        /// <summary>Tutte le richieste degli abitanti, dalla piu' vecchia.</summary>
        public IReadOnlyList<Richiesta> Richieste => _richieste;

        /// <summary>La richiesta della fazione a cui si puo' ancora rispondere; null se non ce n'e'.</summary>
        public Richiesta RichiestaAperta(IdFazione fazione)
        {
            for (int i = _richieste.Count - 1; i >= 0; i--)
                if (_richieste[i].Fazione == fazione && _richieste[i].Esito == EsitoRichiesta.InAttesa) return _richieste[i];
            return null;
        }

        /// <summary>La settimana in cui si e' chiusa l'ultima richiesta della fazione (0: mai).</summary>
        public int UltimaRichiestaChiusa(IdFazione fazione) => _ultimaRichiestaChiusa[(int)fazione];

        /// <summary>Le caselle (spento CaselleEPiccoli, i lotti) libere nell'isolato.</summary>
        public int LottiLiberi(Isolato isolato) => CaselleLibere(isolato);

        /// <summary>La casella (lotto) e' occupata da un parco, un edificio, un'attivita' o un cantiere.</summary>
        public bool LottoOccupato(Isolato isolato, int lotto) => CasellaOccupata(isolato, lotto);

        /// <summary>La prima casella (lotto) libera, da 0; -1 se sono tutte occupate.</summary>
        public int PrimoLottoLibero(Isolato isolato)
        {
            bool[] o = Occupate(isolato);
            for (int c = 0; c < o.Length; c++)
                if (!o[c]) return c;
            return -1;
        }

        /// <summary>La casella chiesta dall'azione (Quanti = casella + 1, 0 la prima adatta): valida e libera.</summary>
        private MotivoRifiuto LottoChiesto(Azione azione, Isolato isolato) =>
            azione.Quanti <= 0 ? MotivoRifiuto.Nessuno : CasellaChiesta(azione.Quanti, isolato, LarghezzaAzione(azione));

        /// <summary>Dove va il parco o l'edificio dell'azione: la casella chiesta (la sua meta' per un intero) o la prima adatta.</summary>
        private int LottoDi(Azione azione, Isolato isolato) => CasellaDi(azione.Quanti, isolato, LarghezzaAzione(azione));

        /// <summary>Il posto di polizia del quartiere (anche in cantiere); null se non c'e'.</summary>
        public Edificio PostoDiPolizia(out int isolato)
        {
            foreach (Isolato b in Quartiere.Isolati)
            {
                Edificio e = b.Edificio(TipoEdificio.Polizia);
                if (e == null) continue;
                isolato = b.Id;
                return e;
            }

            isolato = -1;
            return null;
        }

        /// <summary>L'edificio di quel tipo e' aperto in questa settimana.</summary>
        public bool Aperto(Isolato isolato, TipoEdificio tipo)
        {
            Edificio e = isolato.Edificio(tipo);
            if (e == null || !e.Aperto(SettimanaInCorso)) return false;
            return tipo != TipoEdificio.Clinica || e.Tipo(SettimanaInCorso) == TipoEdificio.Clinica;
        }

        /// <summary>
        /// Il mantenimento a settimana dell'edificio in quella settimana (la clinica in tutto, non in piu'). Fermento 1.0:
        /// il piccolo la meta', per eccesso.
        /// </summary>
        public int Mantenimento(Edificio edificio, int settimana)
        {
            int costo;
            switch (edificio.Tipo(settimana))
            {
                case TipoEdificio.Ambulatorio: costo = Parametri.MantenimentoAmbulatorio; break;
                case TipoEdificio.Clinica: costo = Parametri.MantenimentoClinica; break;
                case TipoEdificio.Scuola: costo = Parametri.MantenimentoScuola; break;
                case TipoEdificio.CentroSociale: costo = Parametri.MantenimentoCentro; break;
                case TipoEdificio.CampoSportivo: costo = Parametri.MantenimentoCampo; break;
                case TipoEdificio.Mensa: costo = Parametri.MantenimentoMensa; break;
                case TipoEdificio.Covo: costo = Parametri.MantenimentoCovo; break;
                case TipoEdificio.Piazza:
                case TipoEdificio.Poliambulatorio:
                case TipoEdificio.MercatoCoperto: costo = Parametri.MantenimentoOpera; break; // rivale vivo 6
                default: costo = Parametri.MantenimentoPolizia; break;
            }

            return edificio.Piccolo(settimana) ? Dimezza(costo) : costo;
        }

        // ------------------------------------------------------------------ azioni

        internal static bool Costruisce(TipoAzione tipo) =>
            tipo == TipoAzione.AmbulatorioConIVicini || tipo == TipoAzione.AmbulatorioAPagamento
            || tipo == TipoAzione.ClinicaConIVicini || tipo == TipoAzione.ClinicaAPagamento
            || tipo == TipoAzione.ScuolaConIVicini || tipo == TipoAzione.ScuolaAPagamento || tipo == TipoAzione.PostoDiPolizia
            || tipo == TipoAzione.CentroSocialeConIVicini || tipo == TipoAzione.CentroSocialeAPagamento
            || tipo == TipoAzione.CampoSportivoConIVicini || tipo == TipoAzione.CampoSportivoAPagamento
            || tipo == TipoAzione.MensaConIVicini || tipo == TipoAzione.MensaAPagamento || tipo == TipoAzione.Covo
            || AzioneDellOpera(tipo); // rivale vivo 6

        /// <summary>Fermento 2a: l'ultimo tipo di edificio (per i controlli di Quanti).</summary>
        internal const TipoEdificio UltimoEdificio = TipoEdificio.MercatoCoperto; // rivale vivo 6

        /// <summary>Che cosa costruisce l'azione.</summary>
        public static TipoEdificio EdificioDi(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.AmbulatorioAPagamento: return TipoEdificio.Ambulatorio;
                case TipoAzione.ClinicaConIVicini:
                case TipoAzione.ClinicaAPagamento: return TipoEdificio.Clinica;
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ScuolaAPagamento: return TipoEdificio.Scuola;
                case TipoAzione.PostoDiPolizia: return TipoEdificio.Polizia;
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento: return TipoEdificio.CentroSociale;
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento: return TipoEdificio.CampoSportivo;
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento: return TipoEdificio.Mensa;
                case TipoAzione.Covo: return TipoEdificio.Covo;
                case TipoAzione.OperaPiazza: return TipoEdificio.Piazza; // rivale vivo 6
                case TipoAzione.OperaPoliambulatorio: return TipoEdificio.Poliambulatorio;
                case TipoAzione.OperaMercatoCoperto: return TipoEdificio.MercatoCoperto;
                default: return TipoEdificio.Parco;
            }
        }

        public static bool ConIVicini(TipoAzione tipo) =>
            tipo == TipoAzione.AmbulatorioConIVicini || tipo == TipoAzione.ClinicaConIVicini || tipo == TipoAzione.ScuolaConIVicini
            || tipo == TipoAzione.ParcoConIVicini || tipo == TipoAzione.CentroSocialeConIVicini || tipo == TipoAzione.CampoSportivoConIVicini
            || tipo == TipoAzione.MensaConIVicini;

        /// <summary>La regola dell'edificio e' accesa.</summary>
        public bool Possibile(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Parco: return Parametri.ParcoPossibile;
                case TipoEdificio.Ambulatorio: return Parametri.AmbulatorioPossibile;
                case TipoEdificio.Clinica: return Parametri.AmbulatorioPossibile && Parametri.ClinicaPossibile;
                case TipoEdificio.Scuola: return Parametri.ScuolaPossibile;
                case TipoEdificio.CentroSociale: return Parametri.CentroSocialePossibile;
                case TipoEdificio.CampoSportivo: return Parametri.CampoSportivoPossibile;
                case TipoEdificio.Mensa: return Parametri.MensaPossibile;
                case TipoEdificio.Covo: return Parametri.CovoPossibile;
                case TipoEdificio.Piazza:
                case TipoEdificio.Poliambulatorio:
                case TipoEdificio.MercatoCoperto: return Parametri.OperaDelQuartiere; // rivale vivo 6
                default: return Parametri.PoliziaPossibile;
            }
        }

        /// <summary>Il costo dell'azione di costruire o gestire: fermento 1.0, il piccolo la meta' per eccesso; 1.0b, demolire costa.</summary>
        private (int Tempo, int Denaro) CostoEdificio(Azione azione)
        {
            (int tempo, int denaro) = CostoEdificioSenzaElezioni(azione);
            // Fermento 4: chi ha vinto le elezioni costruisce a meta' prezzo per 8 settimane.
            if (CostruisceQualcosa(azione.Tipo) && EdificiAMeta(azione.Chi)) denaro = (int)Math.Round(denaro * Parametri.QuotaEdificiElezioni, MidpointRounding.AwayFromZero);
            return (tempo, denaro);
        }

        private (int Tempo, int Denaro) CostoEdificioSenzaElezioni(Azione azione)
        {
            if (azione.Tipo == TipoAzione.Ampliare) return CostoAmpliare(azione);
            (int tempo, int denaro) = CostoIntero(azione.Tipo);
            if (azione.EPiccolo && Parametri.CaselleEPiccoli) return (Dimezza(tempo), Dimezza(denaro));
            if (azione.Tipo == TipoAzione.Demolire && Parametri.DemolireConMacerie)
            {
                bool piccolo = EdificioDaDemolirePiccolo(azione);
                return (tempo, piccolo ? Dimezza(Parametri.CostoDemolire) : Parametri.CostoDemolire);
            }

            return (tempo, denaro);
        }

        /// <summary>L'edificio (o il parco) che l'azione demolirebbe e' piccolo adesso.</summary>
        private bool EdificioDaDemolirePiccolo(Azione azione)
        {
            Isolato isolato = IsolatoValido(azione.Bersaglio);
            if (isolato == null || azione.Quanti < 0 || azione.Quanti > (int)UltimoEdificio) return false;
            var tipo = (TipoEdificio)azione.Quanti;
            if (tipo == TipoEdificio.Parco) return isolato.ParcoProntoDa != 0 && isolato.ParcoPiccolo(SettimanaInCorso);
            Edificio e = isolato.Edificio(tipo);
            return e != null && e.Piccolo(SettimanaInCorso);
        }

        /// <summary>Il costo dell'edificio intero (o della gestione), senza le regole del fermento.</summary>
        private (int Tempo, int Denaro) CostoIntero(TipoAzione tipo)
        {
            ParametriSimulazione p = Parametri;
            switch (tipo)
            {
                case TipoAzione.AmbulatorioConIVicini: return (p.TempoAmbulatorioVicini, p.CostoAmbulatorioVicini);
                case TipoAzione.AmbulatorioAPagamento: return (p.TempoAmbulatorioPagato, p.CostoAmbulatorioPagato);
                case TipoAzione.ClinicaConIVicini: return (p.TempoClinicaVicini, p.CostoClinicaVicini);
                case TipoAzione.ClinicaAPagamento: return (p.TempoClinicaPagata, p.CostoClinicaPagata);
                case TipoAzione.ScuolaConIVicini: return (p.TempoScuolaVicini, p.CostoScuolaVicini);
                case TipoAzione.ScuolaAPagamento: return (p.TempoScuolaPagata, p.CostoScuolaPagata);
                case TipoAzione.PostoDiPolizia: return (p.TempoPolizia, p.CostoPolizia);
                case TipoAzione.Demolire: return (p.TempoDemolire, 0);
                case TipoAzione.ParcoConIVicini: return (p.TempoParcoVicini, p.CostoParcoVicini);
                case TipoAzione.ParcoAPagamento: return (p.TempoParcoPagato, p.CostoParcoPagato);
                case TipoAzione.CentroSocialeConIVicini: return (p.TempoCentroVicini, p.CostoCentroVicini);
                case TipoAzione.CentroSocialeAPagamento: return (p.TempoCentroPagato, p.CostoCentroPagato);
                case TipoAzione.CampoSportivoConIVicini: return (p.TempoCampoVicini, p.CostoCampoVicini);
                case TipoAzione.CampoSportivoAPagamento: return (p.TempoCampoPagato, p.CostoCampoPagato);
                case TipoAzione.MensaConIVicini: return (p.TempoMensaVicini, p.CostoMensaVicini);
                case TipoAzione.MensaAPagamento: return (p.TempoMensaPagata, p.CostoMensaPagata);
                case TipoAzione.Covo: return (p.TempoCovo, p.CostoCovo);
                case TipoAzione.OperaPiazza:
                case TipoAzione.OperaPoliambulatorio:
                case TipoAzione.OperaMercatoCoperto: return (p.TempoOpera, p.CostoOpera); // rivale vivo 6
                default: return (0, 0);
            }
        }

        private int SettimaneDi(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Ambulatorio: return Parametri.SettimaneAmbulatorio;
                case TipoEdificio.Clinica: return Parametri.SettimaneClinica;
                case TipoEdificio.Scuola: return Parametri.SettimaneScuola;
                case TipoEdificio.CentroSociale: return Parametri.SettimaneCentro;
                case TipoEdificio.CampoSportivo: return Parametri.SettimaneCampo;
                case TipoEdificio.Mensa: return Parametri.SettimaneMensa;
                case TipoEdificio.Covo: return Parametri.SettimaneCovo;
                case TipoEdificio.Piazza:
                case TipoEdificio.Poliambulatorio:
                case TipoEdificio.MercatoCoperto: return Parametri.SettimaneOpera; // rivale vivo 6
                default: return Parametri.SettimanePolizia;
            }
        }

        private MotivoRifiuto RequisitiEdificio(Azione azione, Isolato isolato)
        {
            TipoEdificio tipo = EdificioDi(azione.Tipo);
            if (!Possibile(tipo) || isolato == null) return MotivoRifiuto.BersaglioNonValido;
            if (isolato.TenutoDa != azione.Chi) return MotivoRifiuto.IsolatoNonTuo;
            MotivoRifiuto opera = RequisitiOpera(azione); // rivale vivo 6
            if (opera != MotivoRifiuto.Nessuno) return opera;
            if (azione.EPiccolo && (!Parametri.CaselleEPiccoli || !HaVersionePiccola(tipo))) return MotivoRifiuto.SenzaVersionePiccola;
            int settimana = SettimanaInCorso;

            if (tipo == TipoEdificio.Clinica)
            {
                Edificio ambulatorio = isolato.Edificio(TipoEdificio.Ambulatorio);
                if (ambulatorio == null || !ambulatorio.Pronto(settimana)) return MotivoRifiuto.AmbulatorioMancante;
                if (ambulatorio.ClinicaProntaDa != 0) return MotivoRifiuto.EdificioGiaPresente;
                if (ambulatorio.Piccolo(settimana) || ambulatorio.AmpliamentoInCantiere(settimana)) return MotivoRifiuto.AmbulatorioPiccolo;
                if (ambulatorio.SettimaneAperto < Parametri.SettimaneAmbulatorioPerClinica) return MotivoRifiuto.AmbulatorioTroppoGiovane;
            }
            else
            {
                if (isolato.Edificio(tipo) != null) return MotivoRifiuto.EdificioGiaPresente;
                if (tipo == TipoEdificio.Polizia && PostoDiPolizia(out _) != null) return MotivoRifiuto.PoliziaGiaPresente;
                // Fermento 2a: la mensa dove si e' poveri; il covo con 2 uomini li' e mai con la polizia.
                if (tipo == TipoEdificio.Mensa && isolato.Ricchezza >= Parametri.RicchezzaMensa) return MotivoRifiuto.IsolatoTroppoRicco;
                if (tipo == TipoEdificio.Covo && isolato.Uomini(azione.Chi) < Parametri.UominiCovo) return MotivoRifiuto.UominiPerIlCovo;
                if ((tipo == TipoEdificio.Covo && isolato.Edificio(TipoEdificio.Polizia) != null)
                    || (tipo == TipoEdificio.Polizia && Parametri.CovoPossibile && isolato.Edificio(TipoEdificio.Covo) != null))
                    return MotivoRifiuto.CovoEPolizia;
                if (!CePosto(isolato, LarghezzaAzione(azione))) return MotivoRifiuto.LottiPieni;
                MotivoRifiuto lotto = LottoChiesto(azione, isolato);
                if (lotto != MotivoRifiuto.Nessuno) return lotto;
            }

            if (ConIVicini(azione.Tipo) && SeguaciNellIsolato(isolato, azione.Chi) < Parametri.SeguaciEdificioVicini)
                return MotivoRifiuto.SeguaciInsufficienti;
            return MotivoRifiuto.Nessuno;
        }

        /// <summary>Chiudere, riaprire, demolire: <see cref="Azione.Quanti"/> e' il <see cref="TipoEdificio"/>.</summary>
        private MotivoRifiuto RequisitiGestione(Azione azione, Isolato isolato)
        {
            if (!Parametri.Costruire || isolato == null || azione.Quanti < 0 || azione.Quanti > (int)UltimoEdificio)
                return MotivoRifiuto.BersaglioNonValido;
            if (isolato.TenutoDa != azione.Chi) return MotivoRifiuto.IsolatoNonTuo;
            var tipo = (TipoEdificio)azione.Quanti;
            int settimana = SettimanaInCorso;

            if (tipo == TipoEdificio.Parco)
            {
                if (azione.Tipo != TipoAzione.Demolire) return MotivoRifiuto.BersaglioNonValido;
                return isolato.ParcoProntoDa == 0 ? MotivoRifiuto.NessunEdificio : MotivoRifiuto.Nessuno;
            }

            Edificio e = isolato.Edificio(tipo);
            if (e == null) return MotivoRifiuto.NessunEdificio;
            switch (azione.Tipo)
            {
                case TipoAzione.ChiudereEdificio:
                    if (!e.Pronto(settimana)) return MotivoRifiuto.EdificioInCantiere;
                    return e.ChiusoDaChiTiene ? MotivoRifiuto.EdificioGiaChiuso : MotivoRifiuto.Nessuno;
                case TipoAzione.RiaprireEdificio:
                    return e.ChiusoDaChiTiene ? MotivoRifiuto.Nessuno : MotivoRifiuto.EdificioGiaAperto;
                default:
                    return MotivoRifiuto.Nessuno;
            }
        }

        /// <summary>Quota: <see cref="Azione.Quanti"/> e' la <see cref="Quota"/> nuova.</summary>
        private MotivoRifiuto RequisitiQuota(Azione azione, Isolato isolato)
        {
            if (!Parametri.QuotaPossibile || isolato == null || azione.Quanti < 0 || azione.Quanti > (int)Quota.Alta)
                return MotivoRifiuto.BersaglioNonValido;
            if (isolato.TenutoDa != azione.Chi) return MotivoRifiuto.IsolatoNonTuo;
            if ((Quota)azione.Quanti == isolato.QuotaScelta) return MotivoRifiuto.QuotaGiaScelta;
            if ((Quota)azione.Quanti == Quota.Alta && isolato.QuotaAltaBloccataFinoA >= SettimanaInCorso) return MotivoRifiuto.QuotaAltaBloccata;
            return QuotaFermaFinoA(isolato) >= SettimanaInCorso ? MotivoRifiuto.QuotaFerma : MotivoRifiuto.Nessuno;
        }

        /// <summary>L'ultima settimana in cui la quota dell'isolato non si puo' cambiare (0: si puo').</summary>
        public int QuotaFermaFinoA(Isolato isolato) =>
            isolato.QuotaCambiataIn == 0 ? 0 : isolato.QuotaCambiataIn + Parametri.SettimaneQuotaFerma - 1;

        private MotivoRifiuto RequisitiPromessa(Azione azione)
        {
            if (!Parametri.RichiestePossibili) return MotivoRifiuto.BersaglioNonValido;
            Richiesta r = RichiestaAperta(azione.Chi);
            if (r == null || r.Isolato != azione.Bersaglio) return MotivoRifiuto.NessunaRichiesta;
            return r.Promessa ? MotivoRifiuto.GiaPromesso : MotivoRifiuto.Nessuno;
        }

        /// <summary>Apre il cantiere di un edificio, o dell'ingrandimento in clinica.</summary>
        private void Costruisci(Isolato isolato, Azione azione)
        {
            TipoAzione tipo = azione.Tipo;
            IdFazione chi = azione.Chi;
            TipoEdificio edificio = EdificioDi(tipo);
            int settimana = SettimanaInCorso;
            if (edificio == TipoEdificio.Clinica)
            {
                Edificio ambulatorio = isolato.Edificio(TipoEdificio.Ambulatorio);
                ambulatorio.ClinicaProntaDa = settimana + Parametri.SettimaneClinica;
                ambulatorio.ClinicaDi = chi;
                Esaudisci(chi, isolato, VoceRichiesta.Clinica, ambulatorio.Id);
                return;
            }

            bool piccolo = azione.EPiccolo && Parametri.CaselleEPiccoli;
            int settimane = piccolo ? Dimezza(SettimaneDi(edificio)) : SettimaneDi(edificio);
            var nuovo = new Edificio(_prossimoEdificio++, edificio, chi, settimana, settimana + settimane)
            {
                Lotto = LottoDi(azione, isolato),
                NatoPiccolo = piccolo
            };
            isolato.Aggiungi(nuovo);
            if (EOpera(edificio)) Fazione(chi).OperaFatta = true; // rivale vivo 6
            SgomberaSotto(isolato);
            VoceRichiesta? voce = VoceDi(edificio);
            if (voce.HasValue) Esaudisci(chi, isolato, voce.Value, nuovo.Id, piccolo);
        }

        /// <summary>La richiesta che l'edificio esaudisce; null per gli edifici del fermento 2a, che nessuno chiede.</summary>
        private static VoceRichiesta? VoceDi(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Parco: return VoceRichiesta.Parco;
                case TipoEdificio.Ambulatorio: return VoceRichiesta.Ambulatorio;
                case TipoEdificio.Clinica: return VoceRichiesta.Clinica;
                case TipoEdificio.Scuola: return VoceRichiesta.Scuola;
                case TipoEdificio.Polizia: return VoceRichiesta.Polizia;
                default: return null;
            }
        }

        private void Gestisci(Azione azione, Isolato isolato)
        {
            var tipo = (TipoEdificio)azione.Quanti;
            switch (azione.Tipo)
            {
                case TipoAzione.ChiudereEdificio: isolato.Edificio(tipo).ChiusoDaChiTiene = true; break;
                case TipoAzione.RiaprireEdificio: isolato.Edificio(tipo).ChiusoDaChiTiene = false; break;
                case TipoAzione.Demolire: Demolisci(isolato, tipo, azione.Chi); break;
            }
        }

        /// <summary>Libera il lotto subito, senza rimborso; sostegno in meno a tutti nell'isolato verso chi demolisce.</summary>
        private void Demolisci(Isolato isolato, TipoEdificio tipo, IdFazione chi)
        {
            int settimana = SettimanaInCorso;
            bool finito;
            int cantiere, da, quante;
            if (tipo == TipoEdificio.Parco)
            {
                finito = isolato.Parco(settimana) == StatoParco.Pronto;
                cantiere = -1;
                da = isolato.LottoParco;
                quante = LarghezzaParco(isolato);
                isolato.ParcoProntoDa = 0;
                isolato.ParcoDi = null;
                isolato.ParcoNatoPiccolo = false;
                isolato.ParcoAmpliatoDa = 0;
                AggiornaAmbienti();
            }
            else
            {
                Edificio e = isolato.Edificio(tipo);
                finito = e.Pronto(settimana) && !e.ClinicaInCantiere(settimana);
                cantiere = e.Id;
                da = e.Lotto;
                quante = Larghezza(e);
                isolato.Togli(e);
            }

            LasciaMacerie(isolato, da, quante); // fermento 1.0b

            foreach (Abitante abitante in isolato.Abitanti)
                Varia(abitante, chi, Grandezza.Sostegno, -Parametri.CaloSostegnoDemolire, Causa.Demolire);

            // Una richiesta esaudita con questo cantiere, demolito prima della fine, vale come ignorata.
            if (finito) return;
            foreach (Richiesta r in _richieste)
                if (r.Fazione == chi && r.Isolato == isolato.Id && r.Esito == EsitoRichiesta.Esaudita && r.Cantiere == cantiere)
                {
                    r.Cantiere = null;
                    NonEsaudita(r);
                }
        }

        private void CambiaQuota(Isolato isolato, Quota quota, IdFazione chi)
        {
            Quota prima = isolato.QuotaScelta;
            isolato.QuotaScelta = quota;
            isolato.QuotaCambiataIn = SettimanaInCorso;
            if (quota >= prima) return;
            Richiesta r = Parametri.RichiestePossibili ? RichiestaAperta(chi) : null;
            if (Parametri.QuotaSuRichiestaSenzaPremio && r != null && r.Isolato == isolato.Id && r.Voce == VoceRichiesta.QuotaPiuBassa)
            {
                // Fermento 0.1: si evita la penalita', niente sostegno; poi la quota alta resta bloccata.
                Chiudi(r, EsitoRichiesta.Esaudita);
                isolato.QuotaAltaBloccataFinoA = SettimanaInCorso + Parametri.SettimaneQuotaAltaBloccata - 1;
                return;
            }

            Esaudisci(chi, isolato, VoceRichiesta.QuotaPiuBassa, null);
        }

        private void Promette(IdFazione chi)
        {
            Richiesta r = RichiestaAperta(chi);
            r.Promessa = true;
            r.Scadenza += Parametri.SettimanePromessa;
        }

        // ------------------------------------------------------------------ effetti durante la settimana

        /// <summary>
        /// Il limite del sostegno verso la fazione nell'isolato adesso: con la quota alta di chi lo tiene, o dopo una
        /// richiesta ignorata; con merito almeno <see cref="ParametriSimulazione.MeritoPerLimiteAlto"/> il limite e' piu'
        /// alto. I limiti non si sommano. Null: nessun limite.
        /// </summary>
        public double? LimiteSostegno(int isolato, IdFazione fazione)
        {
            if (!Parametri.QuotaPossibile && !Parametri.RichiestePossibili) return null;
            Isolato b = Quartiere.Isolati[isolato];
            bool alta = Parametri.QuotaPossibile && b.TenutoDa == fazione && b.Quota == Quota.Alta;
            bool richiesta = Parametri.RichiestePossibili && b.LimiteFinoA(fazione) >= SettimanaInCorso;
            if (!alta && !richiesta) return null;
            bool merito = Parametri.QualitaEMerito && b.TenutoDa == fazione && b.Merito >= Parametri.MeritoPerLimiteAlto;
            double limite = merito ? Parametri.LimiteSostegnoConMerito : Parametri.LimiteSostegno;
            if (!alta) return limite;
            // Fermento 0.1: la quota alta puo' avere un limite suo; i limiti non si sommano, vale il piu' basso.
            double limiteQuota = merito ? Parametri.LimiteSostegnoQuotaAltaConMerito : Parametri.LimiteSostegnoQuotaAlta;
            return richiesta ? Math.Min(limite, limiteQuota) : limiteQuota;
        }

        /// <summary>Con la scuola aperta all'assemblea viene anche chi e' un po' meno socievole (fermento 1.0: la piccola, meno).</summary>
        internal int SocievolezzaPerAssemblea(int isolato)
        {
            Isolato b = Quartiere.Isolati[isolato];
            if (!Parametri.ScuolaPossibile || !Aperto(b, TipoEdificio.Scuola)) return Parametri.SocievolezzaAlta;
            int soglia = b.Edificio(TipoEdificio.Scuola).Piccolo(SettimanaInCorso)
                ? Parametri.SocievolezzaAssembleaScuolaPiccola
                : Parametri.SocievolezzaAssembleaScuola;
            return Math.Min(Parametri.SocievolezzaAlta, soglia);
        }

        /// <summary>Con la polizia aperta nell'isolato, le azioni violente valgono come un pallino di notorieta' in piu'.</summary>
        private int PalliniInPiu(int isolato, IdFazione fazione) =>
            Parametri.PoliziaPossibile && Aperto(Quartiere.Isolati[isolato], TipoEdificio.Polizia) && PoliziaControDi(fazione) // fermento 4
                ? Parametri.PalliniPolizia : 0;

        /// <summary>L'aiuto dei servizi al fondo della salute: ambulatorio o clinica li' o accanto, conta il piu' alto.</summary>
        public double AiutoSalute(int isolato)
        {
            if (!Parametri.AmbulatorioPossibile) return 0;
            int settimana = SettimanaInCorso;
            double aiuto = 0;
            foreach (Isolato b in Quartiere.Isolati)
            {
                bool qui = b.Id == isolato;
                if (!qui && !Rete.Confinanti(isolato, b.Id)) continue;
                Edificio e = b.Edificio(TipoEdificio.Ambulatorio);
                if (e == null || !e.Aperto(settimana)) continue;
                bool clinica = e.Tipo(settimana) == TipoEdificio.Clinica;
                double questo = qui
                    ? clinica ? Parametri.SaluteClinica : Parametri.SaluteAmbulatorio
                    : clinica ? Parametri.SaluteClinicaVicino : Parametri.SaluteAmbulatorioVicino;
                if (e.Piccolo(settimana)) questo = EffettoPiccolo(questo); // fermento 1.0
                aiuto = Math.Max(aiuto, questo);
            }

            return aiuto + AiutoMensa(isolato); // fermento 2a: la mensa si somma
        }

        /// <summary>I crediti a settimana di un isolato che contribuisce, con quella quota.</summary>
        public int CreditiDellaQuota(Quota quota) =>
            !Parametri.QuotaPossibile ? Parametri.CreditiContributo
            : quota == Quota.Alta ? Parametri.CreditiQuotaAlta
            : quota == Quota.Normale ? Parametri.CreditiContributo
            : 0;

        // ------------------------------------------------------------------ scatto

        /// <summary>Inizio scatto: la quota scelta entra in vigore.</summary>
        private void QuoteInVigore()
        {
            if (!Parametri.QuotaPossibile) return;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.Quota == isolato.QuotaScelta) continue;
                isolato.Quota = isolato.QuotaScelta;
                isolato.QuotaAltaDa = isolato.Quota == Quota.Alta ? SettimanaInCorso : 0;
            }
        }

        /// <summary>Con la polizia aperta la paura cala di piu', per tutti e verso tutte e due le parti, anche dove ci sono uomini.</summary>
        private void PauraDellaPolizia()
        {
            if (!Parametri.PoliziaPossibile) return;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (!Aperto(isolato, TipoEdificio.Polizia)) continue;
                foreach (Fazione fazione in _fazioni)
                {
                    if (!PoliziaControDi(fazione.Id)) continue; // fermento 4: corrotto, non fa effetto contro chi l'ha corrotto
                    foreach (Abitante abitante in isolato.Abitanti)
                        Varia(abitante, fazione.Id, Grandezza.Paura, -Parametri.CaloPauraPolizia, Causa.Polizia);
                }
            }
        }

        /// <summary>
        /// Quota nessuna: sostegno a tutti verso chi teneva l'isolato a inizio scatto (gli aumenti seguono le idee in
        /// concorrenza). Poi chi sta sopra il limite scende verso il limite (paga solo chi tiene l'isolato). Poi la scuola.
        /// </summary>
        private void QuoteLimitiEScuola(IdFazione?[] tenuti)
        {
            if (Parametri.QuotaPossibile)
                foreach (Isolato isolato in Quartiere.Isolati)
                {
                    if (tenuti[isolato.Id] == null || isolato.Quota != Quota.Nessuna) continue;
                    foreach (Abitante abitante in isolato.Abitanti)
                        AumentaSostegno(abitante, tenuti[isolato.Id].Value, Parametri.SostegnoQuotaNessuna, Causa.Quota);
                }

            if (Parametri.QuotaPossibile || Parametri.RichiestePossibili)
                foreach (Isolato isolato in Quartiere.Isolati)
                    foreach (Fazione fazione in _fazioni)
                    {
                        double? limite = LimiteSostegno(isolato.Id, fazione.Id);
                        if (!limite.HasValue) continue;
                        Causa causa = Parametri.QuotaPossibile && isolato.TenutoDa == fazione.Id && isolato.Quota == Quota.Alta
                            ? Causa.Quota
                            : Causa.Richiesta;
                        foreach (Abitante abitante in isolato.Abitanti)
                        {
                            double sopra = abitante.Sostegno(fazione.Id) - limite.Value;
                            if (sopra > 0)
                                Varia(abitante, fazione.Id, Grandezza.Sostegno, -Math.Min(Parametri.CaloSopraIlLimite, sopra), causa);
                        }
                    }

            if (!Parametri.ScuolaPossibile) return;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (Aperto(isolato, TipoEdificio.Scuola) && isolato.Coesione < Parametri.CoesioneScuolaMassima)
                {
                    double piu = isolato.Edificio(TipoEdificio.Scuola).Piccolo(SettimanaInCorso)
                        ? EffettoPiccolo(Parametri.CoesioneScuola)
                        : Parametri.CoesioneScuola;
                    isolato.Coesione = Math.Min(Parametri.CoesioneScuolaMassima, isolato.Coesione + piu);
                }
        }

        /// <summary>Il fondo del rancore in piu' verso chi teneva l'isolato con la quota alta.</summary>
        private double FondoRancoreDellaQuota(Isolato isolato, IdFazione fazione, IdFazione?[] tenuti) =>
            Parametri.QuotaPossibile && tenuti[isolato.Id] == fazione && isolato.Quota == Quota.Alta ? Parametri.FondoRancoreQuotaAlta : 0;

        /// <summary>Fine scatto: le settimane aperte dell'ambulatorio (per la clinica).</summary>
        private void ContaLeSettimaneAperte()
        {
            if (!Parametri.AmbulatorioPossibile) return;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Edificio e in isolato.Edifici)
                    if (e.Sanitario && e.Aperto(settimana) && e.Tipo(settimana) == TipoEdificio.Ambulatorio)
                        e.SettimaneAperto++;
        }

        /// <summary>
        /// Il mantenimento, dopo gli stipendi, per la settimana dopo: paga chi tiene l'isolato, prima gli edifici piu'
        /// vecchi; dal primo che non si puo' pagare restano chiusi (chiude per primo l'ultimo costruito).
        /// </summary>
        /// <returns>Fermento 1e: le fazioni con un edificio rimasto chiuso perche' i crediti non bastavano.</returns>
        private bool[] Mantenimento()
        {
            var nonPagati = new bool[2];
            if (!Parametri.Costruire) return nonPagati;
            int prossima = SettimanaInCorso + 1;
            foreach (Fazione fazione in _fazioni)
                foreach (PagamentoEdificio pagamento in Pagamenti(fazione.Id, fazione.Denaro, prossima))
                {
                    if (pagamento.Motivo == MotivoChiuso.CreditiInsufficienti) nonPagati[(int)fazione.Id] = true;
                    if (!pagamento.Pagato) continue;
                    fazione.Denaro -= pagamento.Costo;
                    fazione.Spende(EOpera(pagamento.Tipo) ? VoceSpesa.Opera : VoceSpesa.Edifici, pagamento.Costo); // rivale vivo 6
                    EdificioConId(pagamento.Edificio).PagatoPer = prossima;
                }

            return nonPagati;
        }

        private Edificio EdificioConId(int id)
        {
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Edificio e in isolato.Edifici)
                    if (e.Id == id) return e;
            return null;
        }

        /// <summary>
        /// I pagamenti del mantenimento della fazione per la settimana data, con i crediti dati: gli edifici pronti in quella
        /// settimana nei suoi isolati, in ordine di costruzione. Solo lettura.
        /// </summary>
        public List<PagamentoEdificio> Pagamenti(IdFazione chi, int denaro, int settimana)
        {
            var pagamenti = new List<PagamentoEdificio>();
            var edifici = new List<(Isolato Isolato, Edificio Edificio)>();
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == chi)
                    foreach (Edificio e in isolato.Edifici)
                        if (e.Pronto(settimana)) edifici.Add((isolato, e));
            edifici.Sort((a, b) => a.Edificio.Id.CompareTo(b.Edificio.Id));

            bool bloccato = false;
            bool bandaRivale = chi == IdFazione.Rivale && Rivale == TipoRivale.BandaDelMercato;
            foreach ((Isolato isolato, Edificio e) in edifici)
            {
                int costo = Mantenimento(e, settimana);
                MotivoChiuso motivo;
                if (bandaRivale && !CovoDellaBanda(e, chi)) motivo = MotivoChiuso.BandaRivale;
                else if (e.ChiusoDaChiTiene) motivo = MotivoChiuso.ChiusoDaChiTiene;
                else if (e.Incendiato) motivo = MotivoChiuso.Incendiato; // fermento 4
                else if (e.Sabotato) motivo = MotivoChiuso.Sabotato; // rivale vivo 2.1
                else if (settimana <= e.SpentoFinoA) motivo = MotivoChiuso.AlBuio;
                else if (bloccato || denaro < costo)
                {
                    bloccato = true;
                    motivo = MotivoChiuso.CreditiInsufficienti;
                }
                else
                {
                    denaro -= costo;
                    motivo = MotivoChiuso.Aperto;
                }

                pagamenti.Add(new PagamentoEdificio(isolato.Id, e.Id, e.Tipo(settimana), chi, costo, motivo));
            }

            return pagamenti;
        }

        /// <summary>T58: il covo che la banda rivale si e' costruita, l'unico edificio che paga e apre nei suoi isolati.</summary>
        internal bool CovoDellaBanda(Edificio e, IdFazione chi) =>
            Parametri.CovoDellaBandaRivale && e.Base == TipoEdificio.Covo && e.Di == chi;

        /// <summary>Gli edifici pronti in isolati di nessuno: restano chiusi (per il bilancio e la mappa).</summary>
        public List<PagamentoEdificio> EdificiDiNessuno(int settimana)
        {
            var chiusi = new List<PagamentoEdificio>();
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == null)
                    foreach (Edificio e in isolato.Edifici)
                        if (e.Pronto(settimana))
                            chiusi.Add(new PagamentoEdificio(isolato.Id, e.Id, e.Tipo(settimana), null, Mantenimento(e, settimana),
                                MotivoChiuso.IsolatoDiNessuno));
            return chiusi;
        }

        /// <summary>Dopo lo scatto: l'ambulatorio appena aperto fa conoscere chi lo tiene agli abitanti dei confinanti.</summary>
        private void Inaugurazioni()
        {
            if (!Parametri.AmbulatorioPossibile) return;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Edificio e in isolato.Edifici)
                {
                    if (!e.Sanitario || e.HaAperto || !e.Aperto(settimana) || isolato.TenutoDa == null) continue;
                    e.HaAperto = true;
                    foreach (Isolato vicino in Quartiere.Isolati)
                        if (Rete.Confinanti(isolato.Id, vicino.Id))
                            foreach (Abitante abitante in vicino.Abitanti)
                                abitante.Incontra(isolato.TenutoDa.Value);
                }
        }

        // ------------------------------------------------------------------ richieste

        /// <summary>Fine scatto: le richieste cadute o scadute, poi le nuove (una alla volta per fazione).</summary>
        private void AggiornaLeRichieste()
        {
            if (!Parametri.RichiestePossibili) return;
            int settimana = SettimanaInCorso;
            foreach (Fazione fazione in _fazioni)
            {
                IdFazione f = fazione.Id;
                if (f == IdFazione.Rivale && Rivale != TipoRivale.AttivistaRivale) continue;
                Richiesta aperta = RichiestaAperta(f);
                if (aperta != null)
                {
                    if (Quartiere.Isolati[aperta.Isolato].TenutoDa != f)
                        Chiudi(aperta, EsitoRichiesta.Caduta);
                    else if (settimana >= aperta.Scadenza)
                        NonEsaudita(aperta);
                }

                if (!fazione.InScena || RichiestaAperta(f) != null) continue;
                int ultima = _ultimaRichiestaChiusa[(int)f];
                if (ultima != 0 && settimana < ultima + Parametri.SettimaneTraRichieste) continue;
                Richiesta nuova = NuovaRichiesta(f);
                if (nuova != null) _richieste.Add(nuova);
            }
        }

        private void Chiudi(Richiesta richiesta, EsitoRichiesta esito)
        {
            richiesta.Esito = esito;
            richiesta.ChiusaIn = SettimanaInCorso;
            _ultimaRichiestaChiusa[(int)richiesta.Fazione] = SettimanaInCorso;
        }

        /// <summary>Esaudita, se la richiesta aperta della fazione e' proprio questa: sostegno li' e nei confinanti non suoi.</summary>
        /// <param name="piccolo">Fermento 1.0: un edificio piccolo esaudisce a meta' (+4 li', +2 accanto) e la chiude.</param>
        private void Esaudisci(IdFazione chi, Isolato isolato, VoceRichiesta voce, int? cantiere, bool piccolo = false)
        {
            if (!Parametri.RichiestePossibili) return;
            Richiesta r = RichiestaAperta(chi);
            if (r == null || r.Isolato != isolato.Id || r.Voce != voce) return;
            Chiudi(r, EsitoRichiesta.Esaudita);
            r.Cantiere = cantiere;
            double qui = piccolo ? Parametri.SostegnoRichiestaPiccolo : Parametri.SostegnoRichiestaEsaudita;
            double accanto = piccolo ? Parametri.SostegnoRichiestaPiccoloVicini : Parametri.SostegnoRichiestaEsauditaVicini;
            foreach (Abitante abitante in isolato.Abitanti)
                AumentaSostegno(abitante, chi, qui * FattoreBrontolone(abitante), Causa.Richiesta); // fermento 3a
            foreach (Isolato vicino in Quartiere.Isolati)
                if (Rete.Confinanti(isolato.Id, vicino.Id) && vicino.TenutoDa != chi)
                    foreach (Abitante abitante in vicino.Abitanti)
                        AumentaSostegno(abitante, chi, accanto * FattoreBrontolone(abitante), Causa.Richiesta);
        }

        /// <summary>Ignorata (o promessa mancata): sostegno e coesione in meno, e per un po' il limite del sostegno.</summary>
        private void NonEsaudita(Richiesta r)
        {
            bool promessa = r.Promessa;
            Chiudi(r, promessa ? EsitoRichiesta.PromessaMancata : EsitoRichiesta.Ignorata);
            Isolato isolato = Quartiere.Isolati[r.Isolato];
            double calo = promessa ? Parametri.CaloPromessaMancata : Parametri.CaloRichiestaIgnorata;
            foreach (Abitante abitante in isolato.Abitanti)
                Varia(abitante, r.Fazione, Grandezza.Sostegno, -calo * FattoreBrontolone(abitante), Causa.Richiesta); // fermento 3a
            isolato.Coesione = Math.Max(0, isolato.Coesione - (promessa ? Parametri.CoesionePromessaMancata : Parametri.CoesioneRichiestaIgnorata));
            isolato.Limita(r.Fazione, SettimanaInCorso + (promessa ? Parametri.SettimaneLimitePromessaMancata : Parametri.SettimaneLimiteIgnorata));
        }

        /// <summary>
        /// La richiesta nuova: tra gli isolati della fazione tenuti da abbastanza settimane dove contribuisce, la voce piu'
        /// lontana dalla sua soglia (a parita' l'isolato con l'id piu' basso, poi l'ordine delle voci); la quota piu'
        /// bassa solo se non manca nient'altro. Null se non manca niente.
        /// </summary>
        private Richiesta NuovaRichiesta(IdFazione f)
        {
            int settimana = SettimanaInCorso;
            Posizione[] posizioni = Posizioni();
            Richiesta migliore = null, quota = null;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.TenutoDa != f || settimana - isolato.PresoIn < Parametri.SettimaneTenutoPerRichiesta
                    || !Contribuisce(isolato, f, posizioni))
                    continue;
                foreach (VoceRichiesta voce in TutteLeVoci)
                {
                    double? distanza = Manca(isolato, f, voce);
                    if (!distanza.HasValue) continue;
                    var r = new Richiesta(f, isolato.Id, voce, settimana + 1, settimana + Parametri.SettimaneRisposta, distanza.Value);
                    if (voce == VoceRichiesta.QuotaPiuBassa)
                    {
                        if (quota == null || r.Distanza > quota.Distanza) quota = r;
                    }
                    else if (migliore == null || r.Distanza > migliore.Distanza)
                    {
                        migliore = r;
                    }
                }
            }

            return migliore ?? quota;
        }

        private static readonly VoceRichiesta[] TutteLeVoci = (VoceRichiesta[])Enum.GetValues(typeof(VoceRichiesta));

        /// <summary>
        /// Quanto manca questa voce all'isolato (distanza dalla soglia); null se non manca o non si puo' fare davvero
        /// (regola spenta, lotto pieno, gia' presente).
        /// </summary>
        public double? Manca(Isolato isolato, IdFazione f, VoceRichiesta voce)
        {
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            switch (voce)
            {
                case VoceRichiesta.Ambulatorio:
                    if (!Possibile(TipoEdificio.Ambulatorio) || isolato.Salute >= p.SogliaRichiesta) return null;
                    if (isolato.Edificio(TipoEdificio.Ambulatorio) != null || !CePosto(isolato, LarghezzaMinima(TipoEdificio.Ambulatorio))) return null;
                    return p.SogliaRichiesta - isolato.Salute;
                case VoceRichiesta.Clinica:
                    if (!Possibile(TipoEdificio.Clinica) || isolato.Salute >= p.SogliaRichiesta) return null;
                    Edificio e = isolato.Edificio(TipoEdificio.Ambulatorio);
                    if (e == null || !e.Pronto(settimana) || e.ClinicaProntaDa != 0 || e.SettimaneAperto < p.SettimaneAmbulatorioPerClinica
                        || e.Piccolo(settimana) || e.AmpliamentoInCantiere(settimana))
                        return null;
                    return p.SogliaRichiesta - isolato.Salute;
                case VoceRichiesta.Parco:
                    if (!p.ParcoPossibile || (f == IdFazione.Rivale && !p.ParcoDelRivale) || isolato.Ambiente >= p.SogliaRichiesta) return null;
                    if (isolato.ParcoProntoDa != 0 || !CePosto(isolato, LarghezzaMinima(TipoEdificio.Parco))) return null;
                    return p.SogliaRichiesta - isolato.Ambiente;
                case VoceRichiesta.Scuola:
                    if (!Possibile(TipoEdificio.Scuola) || isolato.Coesione >= p.SogliaRichiesta) return null;
                    if (isolato.Edificio(TipoEdificio.Scuola) != null || !CePosto(isolato, LarghezzaMinima(TipoEdificio.Scuola))) return null;
                    return p.SogliaRichiesta - isolato.Coesione;
                case VoceRichiesta.Polizia:
                    if (!Possibile(TipoEdificio.Polizia) || PostoDiPolizia(out _) != null || !CePosto(isolato, LarghezzaIntero)) return null;
                    double paura = PauraMedia(isolato, Altra(f));
                    return paura >= p.PauraRichiestaPolizia ? paura - p.PauraRichiestaPolizia : (double?)null;
                default:
                    if (!p.QuotaPossibile || isolato.Quota != Quota.Alta || isolato.QuotaScelta != Quota.Alta) return null;
                    int da = settimana - isolato.QuotaAltaDa;
                    return da >= p.SettimaneQuotaAltaPerRichiesta ? da - p.SettimaneQuotaAltaPerRichiesta : (double?)null;
            }
        }

        /// <summary>Fermento 1.0: lo spazio minimo per l'edificio (il piccolo, se ce l'ha).</summary>
        private int LarghezzaMinima(TipoEdificio tipo) => Parametri.CaselleEPiccoli && HaVersionePiccola(tipo) ? 1 : LarghezzaIntero;

        /// <summary>La paura media degli abitanti dell'isolato verso la fazione.</summary>
        public double PauraMedia(Isolato isolato, IdFazione verso)
        {
            double somma = 0;
            foreach (Abitante abitante in isolato.Abitanti) somma += abitante.Paura(verso);
            return isolato.Abitanti.Count == 0 ? 0 : somma / isolato.Abitanti.Count;
        }

        /// <summary>Per la copia dell'anteprima.</summary>
        private void CopiaLaParte3(Partita o)
        {
            foreach (Richiesta r in o._richieste) _richieste.Add(r.Copia());
            Array.Copy(o._ultimaRichiestaChiusa, _ultimaRichiestaChiusa, 2);
            _prossimoEdificio = o._prossimoEdificio;
        }
    }
}
