using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Le azioni A1-A6 e B1-B7 (§3.2, §3.3) e lo scontro tra uomini (§3.4).
    // Valgono per qualunque fazione: il rivale le usera' con le stesse regole.
    public sealed partial class Partita
    {
        /// <summary>Dice se l'azione si puo' fare adesso, senza farla.</summary>
        public MotivoRifiuto PuoFare(Azione azione) =>
            Valida(azione ?? throw new ArgumentNullException(nameof(azione)));

        /// <summary>Fa l'azione: scala i costi e applica subito gli effetti immediati.</summary>
        public EsitoAzione Esegui(Azione azione)
        {
            MotivoRifiuto motivo = PuoFare(azione);
            _azioni.Add(new AzioneFatta(SettimanaInCorso, azione, motivo));
            if (motivo != MotivoRifiuto.Nessuno) return new EsitoAzione(motivo);

            var esito = new EsitoAzione();
            _raccolta = esito.ListaVariazioni;
            try
            {
                Fazione fazione = Fazione(azione.Chi);
                (int tempo, int denaro) = Costo(azione);
                fazione.Tempo -= tempo;
                fazione.Denaro -= denaro;
                fazione.Spende(VoceDellAzione(azione.Tipo), denaro); // rivale vivo 6
                Applica(azione, esito);
                DopoLAzioneNelQuartiere(azione); // T62
            }
            finally
            {
                _raccolta = null;
            }

            if (esito.Difesa != null) _azioni[_azioni.Count - 1] = _azioni[_azioni.Count - 1] with { Difesa = esito.Difesa };

            ControllaArresto();
            return esito;
        }

        /// <summary>Rivale vivo 7: segna perche' il rivale ha fatto l'ultima azione (non cambia la partita).</summary>
        internal void SegnaIlPerche(PercheMossa perche)
        {
            if (_azioni.Count > 0) _azioni[_azioni.Count - 1] = _azioni[_azioni.Count - 1] with { Perche = perche };
        }

        /// <summary>Tempo (mezze giornate) e denaro di un'azione: lo stesso costo che <see cref="Esegui"/> scala.</summary>
        /// <remarks>Il costo della versione intera, senza bersaglio: per i pulsanti e i suggerimenti.</remarks>
        public (int Tempo, int Denaro) CostoDi(TipoAzione tipo) => Costo(new Azione(IdFazione.Giocatore, tipo));

        /// <summary>Fermento 1.0: il costo dipende dall'azione (il piccolo costa la meta', demolire un'attivita' dal suo livello).</summary>
        public (int Tempo, int Denaro) CostoDi(Azione azione) => Costo(azione);

        private (int tempo, int denaro) Costo(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            TipoAzione tipo = azione.Tipo;
            switch (tipo)
            {
                case TipoAzione.Assemblea: return (p.TempoAssemblea, 0);
                case TipoAzione.Aiutare: return (p.TempoAzione, p.CostoAiuto);
                case TipoAzione.OrganizzareLaDifesa: return (p.TempoDifesa, 0);
                case TipoAzione.Reclutare: return (p.TempoAzione, p.CostoUomo);
                case TipoAzione.Presidiare: return (0, 0);
                case TipoAzione.Congedare: return (0, 0);
                case TipoAzione.TogliereIlPizzo: return (0, 0); // T72
                case TipoAzione.PunizioneEsemplare: return (p.TempoPunizione, 0);
                case TipoAzione.ComprareIlSilenzio: return (0, p.CostoSilenzio);
                case TipoAzione.FareUnFavore: return (p.TempoAzione, p.CostoFavore);
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                case TipoAzione.Ampliare:
                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.AmbulatorioAPagamento:
                case TipoAzione.ClinicaConIVicini:
                case TipoAzione.ClinicaAPagamento:
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ScuolaAPagamento:
                case TipoAzione.PostoDiPolizia:
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento:
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento:
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento:
                case TipoAzione.Covo:
                case TipoAzione.OperaPiazza: // rivale vivo 6
                case TipoAzione.OperaPoliambulatorio:
                case TipoAzione.OperaMercatoCoperto:
                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire:
                case TipoAzione.CambiareQuota:
                case TipoAzione.Promettere:
                    return CostoEdificio(azione);
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.ComprareNegozio:
                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita:
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                case TipoAzione.Licenziare:
                case TipoAzione.RisolvereSciopero:
                case TipoAzione.Copertura:
                case TipoAzione.ChiedereUnPrestito:
                    return CostoAttivita(azione);
                default:
                    return AzioneDeiLavori(tipo) ? CostoLavori(azione)
                        : AzioneDelleSituazioni(tipo) ? CostoSituazioni(azione)
                        : AzioneDelleMosseNuove(tipo) ? CostoMosseNuove(azione)
                        : AzioneDellaTrattativa(tipo) ? CostoTrattativa(azione) // rivale vivo 4
                        : AzioneDegliIncarichi(tipo) ? CostoIncarichi(azione) // T61
                        : (p.TempoAzione, 0);
            }
        }

        private MotivoRifiuto Valida(Azione azione)
        {
            if (Esito != EsitoPartita.InCorso) return MotivoRifiuto.PartitaFinita;
            if (EventoInAttesa != null) return MotivoRifiuto.EventoInAttesa;
            if (azione.Chi != IdFazione.Giocatore && azione.Chi != IdFazione.Rivale) return MotivoRifiuto.BersaglioNonValido;

            Fazione fazione = Fazione(azione.Chi);
            if (!fazione.InScena) return MotivoRifiuto.FuoriScena;

            MotivoRifiuto tregua = VietatoDallaTrattativa(azione); // rivale vivo 4: tregua e promesse
            if (tregua != MotivoRifiuto.Nessuno) return tregua;
            MotivoRifiuto requisito = Requisiti(azione);
            if (requisito != MotivoRifiuto.Nessuno) return requisito;

            (int tempo, int denaro) = Costo(azione);
            if (fazione.Tempo < tempo) return MotivoRifiuto.TempoInsufficiente;
            if (fazione.Denaro < denaro) return MotivoRifiuto.DenaroInsufficiente;
            return MotivoRifiuto.Nessuno;
        }

        private MotivoRifiuto Requisiti(Azione azione)
        {
            IdFazione chi = azione.Chi;
            IdFazione altra = Altra(chi);
            int settimana = SettimanaInCorso;
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            Isolato isolato = IsolatoValido(azione.Bersaglio);

            switch (azione.Tipo)
            {
                case TipoAzione.Parlare:
                    if (abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    return abitante.HaParlatoCon(chi, settimana) ? MotivoRifiuto.GiaParlatoQuestaSettimana : MotivoRifiuto.Nessuno;

                case TipoAzione.Assemblea:
                    if (isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (Partecipanti(isolato, chi).Count == 0) return MotivoRifiuto.NessunPartecipante;
                    bool giaUnEvento = _assembleaDelRivale.HasValue || _settimanaUltimoEvento == settimana || AssembleaDelRivaleTroppoPresto;
                    return ConDilemma(chi, isolato) && giaUnEvento ? MotivoRifiuto.EventoGiaQuestaSettimana : MotivoRifiuto.Nessuno;

                case TipoAzione.Aiutare:
                case TipoAzione.FareUnFavore:
                    return abitante == null ? MotivoRifiuto.BersaglioNonValido : MotivoRifiuto.Nessuno;

                case TipoAzione.ChiedereAUnMilitante:
                    if (abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    if (!EMilitante(abitante, chi)) return MotivoRifiuto.NonEUnMilitante;
                    return VicinDelMilitante(abitante, chi).Count == 0 ? MotivoRifiuto.NessunoACuiParlare : MotivoRifiuto.Nessuno;

                case TipoAzione.OrganizzareLaDifesa:
                    return isolato == null ? MotivoRifiuto.BersaglioNonValido : MotivoRifiuto.Nessuno;

                case TipoAzione.ChiedereIlPizzo:
                    if (isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (isolato.TenutoDa != chi) return MotivoRifiuto.IsolatoNonTuo;
                    return isolato.PizzoAttivo ? MotivoRifiuto.PizzoGiaAttivo : MotivoRifiuto.Nessuno;

                case TipoAzione.TogliereIlPizzo: // T72
                    if (isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (isolato.TenutoDa != chi) return MotivoRifiuto.IsolatoNonTuo;
                    return isolato.PizzoAttivo ? MotivoRifiuto.Nessuno : MotivoRifiuto.NessunPizzo;

                case TipoAzione.Denunciare:
                    if (abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    // Fermento 4, correzione 6: il negoziante tenuto come testimone vale anche se hai denunciato da poco.
                    if (chi == IdFazione.Giocatore && TestimoneTenuto == abitante.Id && Fazione(altra).InScena) return MotivoRifiuto.Nessuno;
                    int ultima = Fazione(chi).UltimaDenuncia; // 0: mai denunciato
                    if (ultima > 0 && settimana < ultima + Parametri.SettimaneTraDenunce) return MotivoRifiuto.GiaDenunciatoDiRecente;
                    bool valido = Fazione(altra).InScena && PosizioneDi(abitante).Segue(chi)
                        && abitante.Paura(altra) < Parametri.SogliaPauraTestimone;
                    return valido ? MotivoRifiuto.Nessuno : MotivoRifiuto.TestimoneNonValido;

                case TipoAzione.Reclutare: // fermento 5a: il limite degli uomini
                    return OltreIlLimite(chi, 1) ? MotivoRifiuto.TroppiUomini : MotivoRifiuto.Nessuno;
                case TipoAzione.ComprareIlSilenzio:
                    return MotivoRifiuto.Nessuno;

                case TipoAzione.Congedare:
                    if (!Parametri.CongedoPossibile) return MotivoRifiuto.BersaglioNonValido;
                    return Fazione(chi).UominiNonAssegnati > 0 ? MotivoRifiuto.Nessuno : MotivoRifiuto.UominiInsufficienti;

                case TipoAzione.Presidiare:
                    return RequisitiPresidio(azione);

                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                    return RequisitiParco(azione, isolato);

                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.AmbulatorioAPagamento:
                case TipoAzione.ClinicaConIVicini:
                case TipoAzione.ClinicaAPagamento:
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ScuolaAPagamento:
                case TipoAzione.PostoDiPolizia:
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento:
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento:
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento:
                case TipoAzione.Covo:
                case TipoAzione.OperaPiazza: // rivale vivo 6
                case TipoAzione.OperaPoliambulatorio:
                case TipoAzione.OperaMercatoCoperto:
                    return RequisitiEdificio(azione, isolato);

                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire:
                    return RequisitiGestione(azione, isolato);

                case TipoAzione.CambiareQuota:
                    return RequisitiQuota(azione, isolato);

                case TipoAzione.Promettere:
                    return RequisitiPromessa(azione);

                case TipoAzione.Ampliare:
                    return RequisitiAmpliare(azione, isolato);

                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.ComprareNegozio:
                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita:
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                case TipoAzione.Licenziare:
                case TipoAzione.RisolvereSciopero:
                case TipoAzione.Copertura:
                case TipoAzione.ChiedereUnPrestito:
                    return RequisitiAttivita(azione);

                case TipoAzione.Intimidire:
                case TipoAzione.PunizioneEsemplare:
                    if (abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    Isolato dove = Quartiere.Isolati[abitante.Isolato];
                    int servono = azione.Tipo == TipoAzione.Intimidire ? 1 : Parametri.UominiPunizione;
                    if (dove.Uomini(chi) == 0) return MotivoRifiuto.NessunUomoNellIsolato;
                    if (dove.Uomini(chi) < servono) return MotivoRifiuto.UominiInsufficienti;
                    return dove.DifesoDa(altra, settimana) ? MotivoRifiuto.IsolatoDifeso : MotivoRifiuto.Nessuno;

                default:
                    return AzioneDeiLavori(azione.Tipo) ? RequisitiLavori(azione)
                        : AzioneDelleSituazioni(azione.Tipo) ? RequisitiSituazioni(azione)
                        : AzioneDelleMosseNuove(azione.Tipo) ? RequisitiMosseNuove(azione)
                        : AzioneDellaTrattativa(azione.Tipo) ? RequisitiTrattativa(azione) // rivale vivo 4
                        : AzioneDegliIncarichi(azione.Tipo) ? RequisitiIncarichi(azione) // T61
                        : MotivoRifiuto.BersaglioNonValido;
            }
        }

        private MotivoRifiuto RequisitiPresidio(Azione azione)
        {
            bool daValido = azione.Da == Azione.NonAssegnati || IsolatoValido(azione.Da) != null;
            bool aValido = azione.Bersaglio == Azione.NonAssegnati || IsolatoValido(azione.Bersaglio) != null;
            if (!daValido || !aValido || azione.Da == azione.Bersaglio || azione.Quanti < 1)
                return MotivoRifiuto.BersaglioNonValido;

            Fazione fazione = Fazione(azione.Chi);
            int disponibili = azione.Da == Azione.NonAssegnati
                ? fazione.UominiNonAssegnati
                : Quartiere.Isolati[azione.Da].Uomini(azione.Chi);
            if (disponibili < azione.Quanti) return MotivoRifiuto.UominiInsufficienti;

            if (azione.Bersaglio == Azione.NonAssegnati) return MotivoRifiuto.Nessuno;

            Isolato verso = Quartiere.Isolati[azione.Bersaglio];
            int settimana = SettimanaInCorso;
            if (verso.ChiusoA(azione.Chi, settimana)) return MotivoRifiuto.IsolatoChiusoDopoRivolta;
            if (verso.RitiratoDa(azione.Chi, settimana)) return MotivoRifiuto.RitiratoDopoUnoScontro;
            return fazione.PresidiSospesiFinoA >= settimana ? MotivoRifiuto.PresidiSospesi : MotivoRifiuto.Nessuno;
        }

        private void Applica(Azione azione, EsitoAzione esito)
        {
            IdFazione chi = azione.Chi;
            Fazione fazione = Fazione(chi);
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            Isolato isolato = IsolatoValido(azione.Bersaglio);

            switch (azione.Tipo)
            {
                case TipoAzione.Parlare: Parla(abitante, chi, azione: true); break;
                case TipoAzione.Assemblea:
                    if (ConDilemma(chi, isolato))
                    {
                        _assembleaDelRivale = isolato.Id; // V60: decide il giocatore come va
                        _ultimaAssembleaDelRivale = SettimanaInCorso; // T71
                    }
                    else FaiAssemblea(isolato, chi, esito);
                    break;
                case TipoAzione.Aiutare: Aiuta(abitante, chi); break;
                case TipoAzione.ChiedereAUnMilitante: FaParlareIlMilitante(abitante, chi, esito); break;
                case TipoAzione.OrganizzareLaDifesa: esito.Difesa = OrganizzaLaDifesa(isolato, chi); break;
                case TipoAzione.Denunciare: Denuncia(abitante, chi, esito); break;
                case TipoAzione.Reclutare: fazione.UominiNonAssegnati++; break;
                case TipoAzione.Congedare: fazione.UominiNonAssegnati--; break;
                case TipoAzione.Presidiare: SpostaUomini(azione, esito); break;
                case TipoAzione.Intimidire: Intimidisce(abitante, chi, esito); break;
                case TipoAzione.ChiedereIlPizzo: isolato.PizzoAttivo = true; break;
                case TipoAzione.TogliereIlPizzo: SmetteIlPizzo(isolato, chi); break; // T72
                case TipoAzione.PunizioneEsemplare: Punisce(abitante, chi, esito); break;
                case TipoAzione.ComprareIlSilenzio: AggiungiSospetto(fazione, -Parametri.CaloSospettoSilenzio); break;
                case TipoAzione.FareUnFavore: FaUnFavore(abitante, chi); break;
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento: ApriIlCantiere(isolato, chi, LottoDi(azione, isolato), azione.EPiccolo && Parametri.CaselleEPiccoli); break;
                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.AmbulatorioAPagamento:
                case TipoAzione.ClinicaConIVicini:
                case TipoAzione.ClinicaAPagamento:
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ScuolaAPagamento:
                case TipoAzione.PostoDiPolizia:
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento:
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento:
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento:
                case TipoAzione.Covo:
                case TipoAzione.OperaPiazza: // rivale vivo 6
                case TipoAzione.OperaPoliambulatorio:
                case TipoAzione.OperaMercatoCoperto: Costruisci(isolato, azione); break;
                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire: Gestisci(azione, isolato); break;
                case TipoAzione.CambiareQuota: CambiaQuota(isolato, (Quota)azione.Quanti, chi); break;
                case TipoAzione.Promettere: Promette(chi); break;
                case TipoAzione.Ampliare: Amplia(isolato, (TipoEdificio)azione.Quanti); break;
                default:
                    if (!ApplicaLavori(azione, esito) && !ApplicaSituazioni(azione) && !ApplicaMosseNuove(azione)
                        && !ApplicaTrattativa(azione, esito) && !ApplicaIncarichi(azione)) ApplicaAttivita(azione, esito);
                    break;
            }
        }

        // --- Attivista ---

        /// <summary>A1. <paramref name="azione"/>: l'azione Parlare (non una scelta di un evento), la sola che rende meno se ripetuta (T69).</summary>
        private void Parla(Abitante abitante, IdFazione chi, bool azione = false)
        {
            IdFazione altra = Altra(chi);
            int ultima = abitante.SettimanaParlato(chi);
            abitante.Incontra(chi);
            abitante.Parla(chi, SettimanaInCorso);

            bool schierato = Fazione(altra).InScena
                && (abitante.Sostegno(altra) >= Parametri.SogliaSchierato || abitante.Paura(altra) >= Parametri.SogliaSchierato);
            double sostegno = Parametri.SostegnoParlare * (schierato ? Parametri.QuotaSuGliSchierati : 1) * FattoreParlare(abitante); // 3a
            if (azione) sostegno *= QuotaParlareRipetuto(ultima); // T61, T69
            sostegno *= QuotaParlareDellaPartenza(abitante, chi); // T63: dalla strada, con i prudenti
            Convince(abitante, chi, sostegno, Causa.Parlare);
        }

        /// <summary>A2: vengono quelli che ti conoscono, con sostegno almeno 30 o molto socievoli (V27).</summary>
        private List<Abitante> Partecipanti(Isolato isolato, IdFazione chi)
        {
            var partecipanti = new List<Abitante>();
            foreach (Abitante abitante in isolato.Abitanti)
                if (VieneAllAssemblea(abitante, chi))
                    partecipanti.Add(abitante);
            return partecipanti;
        }

        private bool VieneAllAssemblea(Abitante abitante, IdFazione chi) =>
            abitante.Conosce(chi) && (abitante.Sostegno(chi) >= Parametri.SogliaSostegnoAssemblea
                                      || abitante.Socievolezza >= SocievolezzaPerAssemblea(abitante.Isolato));

        /// <summary>V60: l'assemblea dell'attivista rivale in un isolato tuo apre un evento.</summary>
        private bool ConDilemma(IdFazione chi, Isolato isolato) =>
            chi == IdFazione.Rivale && Rivale == TipoRivale.AttivistaRivale && isolato.TenutoDa == IdFazione.Giocatore
            && !(Parametri.EventiPiuFitti && _settimanaUltimoEvento == SettimanaInCorso); // fermento 4: un evento a settimana

        private void FaiAssemblea(Isolato isolato, IdFazione chi, EsitoAzione esito, double quota = 1) // T62 e T63: quartiere e partenza
        {
            List<Abitante> partecipanti = Partecipanti(isolato, chi);
            double sostegno = quota * QuotaCampagna * QuotaRiunioniDelQuartiere * QuotaAssembleaDellaPartenza(chi) * Math.Min(Parametri.SostegnoAssembleaMassimo, // fermento 4: elezioni
                Parametri.SostegnoAssemblea + partecipanti.Count / Parametri.PartecipantiPerPunto);

            var ids = new List<int>();
            foreach (Abitante abitante in partecipanti)
            {
                ids.Add(abitante.Id);
                Convince(abitante, chi, (sostegno + BonusAssembleaCentro(isolato)) * FattoreRiunioni(abitante), Causa.Assemblea); // fermento 2a, 3a
            }

            isolato.Coesione = Math.Min(100, isolato.Coesione + Parametri.CoesioneAssemblea);
            Sindacato(isolato, chi, partecipanti); // fermento 5c
            esito.ListaCoinvolti.AddRange(ids);
            _assemblee.Add(new Assemblea(chi, isolato.Id, SettimanaInCorso, ids));
        }

        /// <summary>A3. Fermento 3a: a meta' all'orgoglioso, doppio all'altruista che lo conosce; <paramref name="quota"/> per il collaboratore.</summary>
        private void Aiuta(Abitante abitante, IdFazione chi, double quota = 1)
        {
            abitante.Incontra(chi);
            quota *= QuotaAiutoDelQuartiere; // T62
            Spinge(abitante, chi, Parametri.SostegnoAiuto * quota * FattoreAiuto(abitante), Causa.Aiutare);
            foreach (int id in Quartiere.Rete.Conoscenti(abitante.Id))
            {
                Abitante conoscente = Quartiere.Abitanti[id];
                Spinge(conoscente, chi, Parametri.SostegnoAiutoConoscenti * quota * FattoreConoscente(conoscente), Causa.Aiutare, abitante.Id);
            }
        }

        /// <summary>V29: i conoscenti che non seguono, dal sostegno piu' alto.</summary>
        private List<Abitante> VicinDelMilitante(Abitante militante, IdFazione chi)
        {
            var candidati = new List<Abitante>();
            foreach (int id in Quartiere.Rete.Conoscenti(militante.Id))
                if (!PosizioneDi(Quartiere.Abitanti[id]).Segue(chi))
                    candidati.Add(Quartiere.Abitanti[id]);

            candidati.Sort((a, b) => a.Sostegno(chi) != b.Sostegno(chi)
                ? b.Sostegno(chi).CompareTo(a.Sostegno(chi))
                : a.Id.CompareTo(b.Id));
            if (candidati.Count > Parametri.VicinDelMilitante)
                candidati.RemoveRange(Parametri.VicinDelMilitante, candidati.Count - Parametri.VicinDelMilitante);
            return candidati;
        }

        /// <summary>A4.</summary>
        private void FaParlareIlMilitante(Abitante militante, IdFazione chi, EsitoAzione esito)
        {
            IdFazione altra = Altra(chi);
            List<Abitante> vicini = VicinDelMilitante(militante, chi);
            Abitante spia = vicini.Find(v => PosizioneDi(v).SiPiega(altra));

            foreach (Abitante vicino in vicini)
            {
                esito.ListaCoinvolti.Add(vicino.Id);
                Convince(vicino, chi, Parametri.SostegnoMilitante, Causa.ChiedereAUnMilitante, militante.Id);
            }

            if (spia != null)
                Varia(militante, altra, Grandezza.Paura, Parametri.PauraRiferito, Causa.ChiedereAUnMilitante, spia.Id);
        }

        /// <summary>
        /// A5, V30, V31. T21: la paura dell'altra cala a chi sostiene chi organizza (sostegno almeno SogliaSegue),
        /// divisi compresi. I militanti si contano prima del calo, come prima: un diviso sbloccato da questa stessa
        /// Difesa non conta nello scontro. T32: restituisce com'e' andata, senza cambiare niente.
        /// </summary>
        private EsitoDifesa OrganizzaLaDifesa(Isolato isolato, IdFazione chi)
        {
            IdFazione altra = Altra(chi);
            var sostenitori = new List<Abitante>();
            var militanti = new List<Abitante>();
            foreach (Abitante abitante in isolato.Abitanti)
            {
                if (EMilitante(abitante, chi)) militanti.Add(abitante);
                if (abitante.Sostegno(chi) >= Parametri.SogliaSegue) sostenitori.Add(abitante);
            }

            foreach (Abitante sostenitore in sostenitori)
                Varia(sostenitore, altra, Grandezza.Paura, -Parametri.CaloPauraDifesa, Causa.OrganizzareLaDifesa);
            isolato.Coesione = Math.Min(100, isolato.Coesione + Parametri.CoesioneDifesa);

            bool respinta = Fazione(altra).InScena && isolato.Uomini(altra) > militanti.Count;
            if (!respinta)
            {
                isolato.Difendi(chi, SettimanaInCorso + Parametri.SettimaneDifesa);
                return new EsitoDifesa(isolato.Id, chi, false, isolato.Uomini(altra), militanti.Count, isolato.DifesoFinoA(chi));
            }

            foreach (Abitante militante in militanti)
            {
                Varia(militante, chi, Grandezza.Sostegno, -Parametri.PenalitaDifesaRespinta, Causa.Scontro);
                Varia(militante, altra, Grandezza.Paura, Parametri.PenalitaDifesaRespinta, Causa.Scontro);
            }

            return new EsitoDifesa(isolato.Id, chi, true, isolato.Uomini(altra), militanti.Count, isolato.DifesoFinoA(chi));
        }

        /// <summary>A6, V33, V34.</summary>
        private void Denuncia(Abitante testimone, IdFazione chi, EsitoAzione esito, IRng dado = null)
        {
            Fazione denunciata = Fazione(Altra(chi));
            Fazione(chi).UltimaDenuncia = SettimanaInCorso;
            ChiudiLaCopertura(denunciata.Id); // fermento 1f
            AggiungiSospetto(denunciata, Parametri.SospettoDenuncia + SospettoDelCovo(denunciata.Id)); // fermento 2a

            if ((dado ?? _rng).ProssimoDouble() >= Parametri.ProbabilitaDenunciaScoperta) return;
            esito.Scoperta = true;
            denunciata.Scopre(testimone.Id);
        }

        // --- Banda ---

        /// <summary>B2, V35, V36.</summary>
        private void SpostaUomini(Azione azione, EsitoAzione esito)
        {
            IdFazione chi = azione.Chi;
            Fazione fazione = Fazione(chi);

            if (azione.Da == Azione.NonAssegnati)
                fazione.UominiNonAssegnati -= azione.Quanti;
            else
                Quartiere.Isolati[azione.Da].ImpostaUomini(chi, Quartiere.Isolati[azione.Da].Uomini(chi) - azione.Quanti);

            if (azione.Bersaglio == Azione.NonAssegnati)
            {
                fazione.UominiNonAssegnati += azione.Quanti;
                return;
            }

            Isolato verso = Quartiere.Isolati[azione.Bersaglio];
            verso.ImpostaUomini(chi, verso.Uomini(chi) + azione.Quanti);
            if (verso.Uomini(Altra(chi)) > 0)
                esito.Scontro = Scontro(verso, chi);
        }

        /// <summary>
        /// §3.4: vince chi ha piu' uomini, ma chi ne ha meno ha il 25% (V37: a pari uomini 50%).
        /// Chi perde perde un uomo e ritira gli altri.
        /// </summary>
        private EsitoScontro Scontro(Isolato isolato, IdFazione attaccante)
        {
            IdFazione difensore = Altra(attaccante);
            int uominiAttaccante = isolato.Uomini(attaccante);
            int uominiDifensore = isolato.Uomini(difensore);

            double tiro = _rng.ProssimoDouble();
            bool vinceAttaccante = VinceChiAttacca(tiro, uominiAttaccante, uominiDifensore);

            IdFazione vincitore = vinceAttaccante ? attaccante : difensore;
            IdFazione perdente = Altra(vincitore);
            var esito = new EsitoScontro(isolato.Id, vincitore, perdente, isolato.Uomini(vincitore), isolato.Uomini(perdente));

            Fazione(perdente).UominiNonAssegnati += isolato.Uomini(perdente) - 1;
            isolato.ImpostaUomini(perdente, 0);
            isolato.Ritira(perdente, SettimanaInCorso);

            foreach (Fazione fazione in _fazioni)
                AggiungiSospetto(fazione, Parametri.SospettoScontro * MoltiplicatoreNotorieta(fazione.Id, isolato.Id));
            foreach (Abitante abitante in isolato.Abitanti)
                foreach (Fazione fazione in _fazioni)
                    Varia(abitante, fazione.Id, Grandezza.Paura, Parametri.PauraScontro, Causa.Scontro);

            return esito;
        }

        /// <summary>La soglia del tiro di uno scontro (§3.4, V37); la sua probabilita' e' <see cref="ProbabilitaDiVincereLoScontro"/>.</summary>
        internal bool VinceChiAttacca(double tiro, int uominiAttaccante, int uominiDifensore) =>
            uominiAttaccante == uominiDifensore ? tiro < Parametri.ProbabilitaParita
            : uominiAttaccante > uominiDifensore ? tiro >= Parametri.ProbabilitaSfavorito
            : tiro < Parametri.ProbabilitaSfavorito;

        /// <summary>V38: nell'isolato col pizzo dell'altra fazione, se lei ha uomini li', prima si combatte.</summary>
        private bool PassaIlPizzo(Isolato isolato, IdFazione chi, EsitoAzione esito)
        {
            IdFazione altra = Altra(chi);
            if (!isolato.PizzoAttivo || isolato.TenutoDa != altra || isolato.Uomini(altra) == 0) return true;

            esito.Scontro = Scontro(isolato, chi);
            return esito.Scontro.Vincitore == chi;
        }

        /// <summary>B3.</summary>
        private void Intimidisce(Abitante bersaglio, IdFazione chi, EsitoAzione esito)
        {
            if (!PassaIlPizzo(Quartiere.Isolati[bersaglio.Isolato], chi, esito)) return;

            double moltiplicatore = MoltiplicatoreNotorieta(chi, bersaglio.Isolato); // la notorieta' di prima dell'azione
            bool seguiva = PosizioneDi(bersaglio).Segue(chi);
            double q = QuotaIntimidazione(bersaglio.Isolato, chi); // fermento 2e: un collaboratore che difende, meta'
            double r = QuotaRancoreDelQuartiere; // T62: molto unito
            bersaglio.Incontra(chi);
            bool orgoglioso = bersaglio.Carattere == Carattere.Orgoglioso; // fermento 3a
            Varia(bersaglio, chi, Grandezza.Paura, Parametri.PauraIntimidazione * q * (orgoglioso ? Parametri.PauraIntimidazioneOrgoglioso : 1), Causa.Intimidire);
            Varia(bersaglio, chi, Grandezza.Rancore, Parametri.RancoreIntimidazione * q * r * (orgoglioso ? Parametri.RancoreIntimidazioneOrgoglioso : 1), Causa.Intimidire);
            foreach (int id in Quartiere.Rete.Conoscenti(bersaglio.Id))
            {
                Abitante conoscente = Quartiere.Abitanti[id];
                Varia(conoscente, chi, Grandezza.Paura, Parametri.PauraIntimidazioneConoscenti * q, Causa.Intimidire, bersaglio.Id);
                Varia(conoscente, chi, Grandezza.Rancore, Parametri.RancoreIntimidazioneConoscenti * q * r * FattoreConoscente(conoscente), Causa.Intimidire, bersaglio.Id);
            }

            if (seguiva)
                Varia(bersaglio, chi, Grandezza.Sostegno, -bersaglio.Sostegno(chi) * Parametri.QuotaSostegnoPersa, Causa.CostoDelControllo);

            AggiungiSospetto(Fazione(chi), Parametri.SospettoIntimidazione * moltiplicatore);
        }

        /// <summary>B5, V40.</summary>
        private void Punisce(Abitante bersaglio, IdFazione chi, EsitoAzione esito)
        {
            Isolato isolato = Quartiere.Isolati[bersaglio.Isolato];
            if (!PassaIlPizzo(isolato, chi, esito)) return;

            double moltiplicatore = MoltiplicatoreNotorieta(chi, isolato.Id);
            bersaglio.Incontra(chi);
            bool contraccolpo = isolato.Coesione >= Parametri.SogliaContraccolpo;
            foreach (Abitante abitante in isolato.Abitanti)
            {
                if (contraccolpo)
                    Spinge(abitante, Altra(chi), Parametri.SostegnoContraccolpo, Causa.Contraccolpo, bersaglio.Id);
                else
                    Varia(abitante, chi, Grandezza.Paura,
                        abitante == bersaglio ? Parametri.PauraPunizione : Parametri.PauraPunizioneIsolato,
                        Causa.PunizioneEsemplare, bersaglio.Id);

                Varia(abitante, chi, Grandezza.Rancore, Parametri.RancorePunizione, Causa.PunizioneEsemplare, bersaglio.Id);
            }

            AggiungiSospetto(Fazione(chi), Parametri.SospettoPunizione * moltiplicatore);
        }

        /// <summary>B7.</summary>
        private void FaUnFavore(Abitante abitante, IdFazione chi)
        {
            double quota = QuotaAiutoDelQuartiere; // T62
            abitante.Incontra(chi);
            Varia(abitante, chi, Grandezza.Rancore, -Parametri.CaloRancoreFavore * quota, Causa.FareUnFavore);
            Spinge(abitante, chi, Parametri.SostegnoFavore * quota * FattoreAiuto(abitante), Causa.FareUnFavore);
            // Fermento 3a: l'altruista che lo conosce lo sente come un aiuto a un conoscente, doppio.
            foreach (int id in Quartiere.Rete.Conoscenti(abitante.Id))
            {
                Abitante conoscente = Quartiere.Abitanti[id];
                if (conoscente.Carattere == Carattere.Altruista)
                    Spinge(conoscente, chi, Parametri.SostegnoAiutoConoscenti * quota * Parametri.AltruistaConoscenti, Causa.FareUnFavore, abitante.Id);
            }
        }

        private Abitante AbitanteValido(int id) =>
            id >= 0 && id < Quartiere.Abitanti.Count ? Quartiere.Abitanti[id] : null;

        private Isolato IsolatoValido(int id) =>
            id >= 0 && id < Quartiere.Isolati.Count ? Quartiere.Isolati[id] : null;
    }
}
