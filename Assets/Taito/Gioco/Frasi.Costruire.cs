using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Parte 3 (T39): edifici, mantenimento, quota e richieste. Numeri solo da Parametri.
    public static partial class Frasi
    {
        private static bool EdificioDaCostruire(TipoAzione? tipo) =>
            (tipo >= TipoAzione.AmbulatorioConIVicini && tipo <= TipoAzione.PostoDiPolizia) || EdificioDeiLavori(tipo);

        public static string NomeEdificio(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Parco: return "parco";
                case TipoEdificio.Ambulatorio: return "ambulatorio";
                case TipoEdificio.Clinica: return "clinica";
                case TipoEdificio.Scuola: return "scuola";
                case TipoEdificio.Polizia: return "posto di polizia";
                default: return NomeEdificioLavori(tipo);
            }
        }

        public static string NomeQuota(Quota quota)
        {
            switch (quota)
            {
                case Quota.Nessuna: return "Nessuna";
                case Quota.Alta: return "Alta";
                default: return "Normale";
            }
        }

        /// <summary>Che cosa fa la quota, in una riga.</summary>
        public static string EffettoQuota(Quota quota, ParametriSimulazione p)
        {
            switch (quota)
            {
                case Quota.Nessuna: return $"0 crediti; sostegno +{Numero(p.SostegnoQuotaNessuna)} a settimana a tutti.";
                case Quota.Alta:
                    return $"{Crediti(p.CreditiQuotaAlta)}; il sostegno non supera {Numero(p.LimiteSostegnoQuotaAlta)} ({Numero(p.LimiteSostegnoQuotaAltaConMerito)} con merito almeno {Numero(p.MeritoPerLimiteAlto)}); più rancore.";
                default: return $"{Crediti(p.CreditiContributo)}.";
            }
        }

        private static string NomeCostruire(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.AmbulatorioConIVicini: return "Ambulatorio con i vicini";
                case TipoAzione.AmbulatorioAPagamento: return "Ambulatorio a pagamento";
                case TipoAzione.ClinicaConIVicini: return "Clinica con i vicini";
                case TipoAzione.ClinicaAPagamento: return "Clinica a pagamento";
                case TipoAzione.ScuolaConIVicini: return "Scuola con i vicini";
                case TipoAzione.ScuolaAPagamento: return "Scuola a pagamento";
                case TipoAzione.PostoDiPolizia: return "Posto di polizia";
                case TipoAzione.ChiudereEdificio: return "Chiudere l'edificio";
                case TipoAzione.RiaprireEdificio: return "Riaprire l'edificio";
                case TipoAzione.Demolire: return "Demolire";
                case TipoAzione.CambiareQuota: return "Cambiare la quota";
                case TipoAzione.Promettere: return "Promettere";
                default: return NomeFermento(tipo);
            }
        }

        private static string EffettoCostruire(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.AmbulatorioAPagamento:
                    return $"Tra {p.SettimaneAmbulatorio} settimane un ambulatorio: salute +{Numero(p.SaluteAmbulatorio)} qui, +{Numero(p.SaluteAmbulatorioVicino)} negli isolati confinanti. Costa {Crediti(p.MantenimentoAmbulatorio)} a settimana.";
                case TipoAzione.ClinicaConIVicini:
                case TipoAzione.ClinicaAPagamento:
                    return $"In {p.SettimaneClinica} settimane l'ambulatorio diventa una clinica: salute +{Numero(p.SaluteClinica)} qui, +{Numero(p.SaluteClinicaVicino)} accanto. In tutto {Crediti(p.MantenimentoClinica)} a settimana.";
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ScuolaAPagamento:
                    return $"Tra {p.SettimaneScuola} settimane una scuola: coesione +{Numero(p.CoesioneScuola)} a settimana fino a {Numero(p.CoesioneScuolaMassima)}; all'assemblea viene anche chi ha socievolezza almeno {p.SocievolezzaAssembleaScuola}. Costa {Crediti(p.MantenimentoScuola)} a settimana.";
                case TipoAzione.PostoDiPolizia:
                    return $"Tra {p.SettimanePolizia} settimane il posto di polizia, l'unico del quartiere: qui la paura cala di {Numero(p.CaloPauraPolizia)} in più a settimana, verso tutti; le azioni violente danno più sospetto. Costa {Crediti(p.MantenimentoPolizia)} a settimana.";
                case TipoAzione.ChiudereEdificio:
                    return "Dalla settimana dopo l'edificio è chiuso: niente effetto e niente mantenimento.";
                case TipoAzione.RiaprireEdificio:
                    return "Dalla settimana dopo l'edificio riapre, se puoi pagare il mantenimento.";
                case TipoAzione.Demolire:
                    return $"Libera il lotto subito, senza rimborso; sostegno -{Numero(p.CaloSostegnoDemolire)} a tutti nell'isolato.";
                case TipoAzione.CambiareQuota:
                    return $"Nessuna: {EffettoQuota(Quota.Nessuna, p)} Normale: {EffettoQuota(Quota.Normale, p)} Alta: {EffettoQuota(Quota.Alta, p)} Vale dallo scatto, poi resta ferma {p.SettimaneQuotaFerma} settimane.";
                case TipoAzione.Promettere:
                    return $"Altre {p.SettimanePromessa} settimane per rispondere alla richiesta; se poi non la esaudisci: sostegno -{Numero(p.CaloPromessaMancata)} e coesione -{Numero(p.CoesionePromessaMancata)}.";
                default: return EffettoFermento(tipo, p) ?? "";
            }
        }

        private static string RifiutoCostruire(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.LottiPieni:
                    return p.CaselleEPiccoli
                        ? $"Non c'è posto: il fondo dell'isolato ha {p.CasellePerIsolato} caselle e un edificio intero ne vuole 2 della stessa metà. Per costruire bisogna demolire qualcosa."
                        : $"I lotti dell'isolato sono pieni ({p.LottiPerIsolato}): per costruire bisogna demolire qualcosa.";
                case MotivoRifiuto.EdificioGiaPresente: return "Qui ce n'è già uno.";
                case MotivoRifiuto.PoliziaGiaPresente: return "Nel quartiere c'è già un posto di polizia: se ne fa uno solo, per tutti.";
                case MotivoRifiuto.AmbulatorioMancante: return "La clinica si fa ingrandendo un ambulatorio aperto.";
                case MotivoRifiuto.AmbulatorioTroppoGiovane: return $"La clinica si fa con l'ambulatorio aperto da almeno {p.SettimaneAmbulatorioPerClinica} settimane.";
                case MotivoRifiuto.NessunEdificio: return "Qui non c'è un edificio di questo tipo.";
                case MotivoRifiuto.EdificioInCantiere: return "È ancora in cantiere.";
                case MotivoRifiuto.EdificioGiaChiuso: return "È già chiuso.";
                case MotivoRifiuto.EdificioGiaAperto: return "È già aperto.";
                case MotivoRifiuto.QuotaGiaScelta: return "Questa quota è già quella scelta.";
                case MotivoRifiuto.QuotaFerma: return $"Dopo un cambio la quota resta ferma {p.SettimaneQuotaFerma} settimane.";
                case MotivoRifiuto.NessunaRichiesta: return "Qui non c'è una richiesta a cui rispondere.";
                case MotivoRifiuto.GiaPromesso: return "Hai già promesso: si promette una volta sola.";
                case MotivoRifiuto.LottoOccupato: return "Questa casella è occupata: scegline una libera.";
                case MotivoRifiuto.QuotaAltaBloccata:
                    return $"Hai abbassato la quota perché te l'hanno chiesto: la quota alta qui non si rimette per {p.SettimaneQuotaAltaBloccata} settimane.";
                default: return RifiutoFermento(motivo, p);
            }
        }

        private static string MotivoBreveCostruire(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.LottiPieni: return "niente posto";
                case MotivoRifiuto.EdificioGiaPresente: return "c'è già";
                case MotivoRifiuto.PoliziaGiaPresente: return "polizia già fatta";
                case MotivoRifiuto.AmbulatorioMancante: return "serve l'ambulatorio";
                case MotivoRifiuto.AmbulatorioTroppoGiovane: return "ambulatorio da poco";
                case MotivoRifiuto.NessunEdificio: return "nessun edificio";
                case MotivoRifiuto.EdificioInCantiere: return "in cantiere";
                case MotivoRifiuto.EdificioGiaChiuso: return "già chiuso";
                case MotivoRifiuto.EdificioGiaAperto: return "già aperto";
                case MotivoRifiuto.QuotaGiaScelta: return "già scelta";
                case MotivoRifiuto.QuotaFerma: return "quota ferma";
                case MotivoRifiuto.NessunaRichiesta: return "nessuna richiesta";
                case MotivoRifiuto.GiaPromesso: return "già promesso";
                case MotivoRifiuto.LottoOccupato: return "casella occupata";
                case MotivoRifiuto.QuotaAltaBloccata: return "alta bloccata";
                default: return MotivoBreveFermento(motivo);
            }
        }

        private static string CausaCostruire(Causa causa)
        {
            switch (causa)
            {
                case Simulazione.Causa.Quota: return "la quota per la cassa comune";
                case Simulazione.Causa.Richiesta: return "una richiesta degli abitanti";
                case Simulazione.Causa.Demolire: return "un edificio demolito";
                case Simulazione.Causa.Polizia: return "il posto di polizia";
                default: return null;
            }
        }

        private static VoceGuida GuidaCostruire(TipoAzione tipo, ParametriSimulazione p)
        {
            string effetto = EffettoCostruire(tipo, p);
            switch (tipo)
            {
                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ClinicaConIVicini:
                    return new VoceGuida(effetto, $"In un tuo isolato con un lotto libero e almeno {p.SeguaciEdificioVicini} persone che ti seguono.",
                        "Costa molto tempo; il mantenimento si paga ogni settimana, e se i crediti non bastano l'edificio resta chiuso.");
                case TipoAzione.AmbulatorioAPagamento:
                case TipoAzione.ScuolaAPagamento:
                case TipoAzione.ClinicaAPagamento:
                    return new VoceGuida(effetto, "In un tuo isolato con un lotto libero: poco tempo, molti crediti.",
                        "Il mantenimento si paga ogni settimana, e se i crediti non bastano l'edificio resta chiuso.");
                case TipoAzione.PostoDiPolizia:
                    return new VoceGuida(effetto, "Dove la paura pesa: aiuta chi non usa la paura.", RischioPolizia(p, TipoRivale.BandaDelMercato)); // T50
                case TipoAzione.Demolire:
                    return new VoceGuida(effetto, "Per liberare un lotto.", "La gente non la prende bene.");
                case TipoAzione.CambiareQuota:
                    return new VoceGuida(effetto, "Nessuna dove l'isolato è in bilico; alta dove è saldo e servono crediti.",
                        "Con la quota alta il sostegno non sale oltre il limite, da nessuna fonte.");
                case TipoAzione.Promettere:
                    return new VoceGuida(effetto, "Quando la richiesta sta per scadere e non puoi ancora esaudirla.", "Mancare una promessa costa il doppio.");
                default:
                    return new VoceGuida(effetto, "In un edificio tuo.", "");
            }
        }
        // ---------------------------------------------------------------- parte 4: il menu dei lotti

        /// <summary>"Ambulatorio · isolato 5, lotto 1"; "Lotto libero · isolato 5, lotto 2".</summary>
        public static string TitoloLotto(Partita p, int isolato, int lotto, TipoEdificio? tipo, IdFazione? di)
        {
            if (p.Parametri.CaselleEPiccoli)
                return $"{(tipo.HasValue ? Maiuscola(NomeEdificio(tipo.Value)) : "Casella libera")} · isolato {isolato}, casella {lotto + 1}";
            return $"{(tipo.HasValue ? Maiuscola(NomeEdificio(tipo.Value)) : "Lotto libero")} · isolato {isolato}, lotto {lotto + 1}";
        }

        public static string LottoLibero(Partita p, Isolato qui)
        {
            ParametriSimulazione par = p.Parametri;
            bool attivita = par.AttivitaPossibili && qui.TenutoDa != IdFazione.Rivale;
            if (qui.TenutoDa != IdFazione.Giocatore)
                return attivita ? "I servizi si costruiscono solo negli isolati tuoi; qui puoi aprire un'attività." : "Si costruisce solo negli isolati tuoi.";
            if (par.CaselleEPiccoli)
                return $"Qui si può costruire. Caselle libere nell'isolato: {p.CaselleLibere(qui)} su {p.NumeroCaselle}. Un piccolo prende questa casella, un intero tutta la metà.";
            return $"Qui si può costruire. Lotti liberi nell'isolato: {p.LottiLiberi(qui)} su {par.LottiPerIsolato}.";
        }

        public static string StatoParcoNelLotto(Partita p, Isolato qui) => Maiuscola(ParcoQui(p, qui.Id) ?? "parco");

        private static string CostruitoDa(Partita p, IdFazione di) =>
            di == IdFazione.Giocatore ? "costruito da te" : $"costruito {DelRivale(p.Rivale)}";

        /// <summary>Lo stato di un edificio, in poche righe: cantiere, aperto o chiuso con il perche', e la prossima settimana.</summary>
        public static List<string> StatoEdificio(Partita p, Isolato qui, Edificio e)
        {
            int settimana = p.SettimanaInCorso;
            var righe = new List<string>();
            int mantenimento = p.Mantenimento(e, settimana);
            if (!e.Pronto(settimana))
                righe.Add($"In cantiere ({CostruitoDa(p, e.Di)}): pronto {TraSettimane(e.ProntoDa - settimana)}. Poi costa {Crediti(mantenimento)} a settimana.");
            else if (e.Aperto(settimana))
                righe.Add($"Aperto ({CostruitoDa(p, e.Di)}). Costa {Crediti(mantenimento)} a settimana a chi tiene l'isolato.");
            else
                righe.Add($"Chiuso: {PercheChiuso(p, qui, e)}.");

            // T50: il posto di polizia aperto, con il suo stato.
            if (e.Base == TipoEdificio.Polizia && e.Aperto(settimana) && EffettoPoliziaQui(p) is string polizia) righe.Add(polizia);

            if (e.ClinicaInCantiere(settimana))
                righe.Add($"La clinica è in cantiere: pronta {TraSettimane(e.ClinicaProntaDa - settimana)}; intanto l'ambulatorio funziona.");

            if (e.Pronto(settimana) && qui.TenutoDa == IdFazione.Giocatore)
            {
                foreach (PagamentoEdificio pag in p.PrevisioneCrediti(IdFazione.Giocatore).Edifici)
                    if (pag.Edificio == e.Id && pag.Motivo == MotivoChiuso.CreditiInsufficienti)
                        righe.Add($"Attenzione: alla fine della settimana i crediti non bastano per il mantenimento ({Crediti(pag.Costo)}): resterà chiuso.");
            }

            return righe;
        }

        private static string PercheChiuso(Partita p, Isolato qui, Edificio e)
        {
            if (e.ChiusoDaChiTiene) return "l'ha chiuso chi tiene l'isolato";
            if (e.Incendiato) return "è bruciato: resta chiuso finché non lo ripari"; // fermento 4
            if (e.Sabotato) return "è sabotato: resta chiuso finché non lo ripara chi tiene l'isolato"; // rivale vivo 2.1
            if (p.SettimanaInCorso <= e.SpentoFinoA) return $"manca la corrente fino alla settimana {e.SpentoFinoA}";
            if (qui.TenutoDa == null) return "l'isolato non è di nessuno, e nessuno paga il mantenimento";
            if (qui.TenutoDa == IdFazione.Rivale && p.Rivale == TipoRivale.BandaDelMercato) return "la banda non paga i servizi";
            return "i crediti non bastavano per il mantenimento";
        }

        /// <summary>Parte 4: il motivo di un edificio chiuso, in breve (bilancio).</summary>
        public static string MotivoChiusoBreve(MotivoChiuso motivo)
        {
            switch (motivo)
            {
                case MotivoChiuso.ChiusoDaChiTiene: return "chiuso da te";
                case MotivoChiuso.CreditiInsufficienti: return "i crediti non bastano";
                case MotivoChiuso.IsolatoDiNessuno: return "isolato di nessuno";
                case MotivoChiuso.BandaRivale: return "la banda non paga";
                case MotivoChiuso.Incendiato: return "bruciato";
                case MotivoChiuso.Sabotato: return "sabotato";
                case MotivoChiuso.AlBuio: return "senza corrente";
                default: return "aperto";
            }
        }

        /// <summary>L'effetto in una riga corta, per il menu del lotto (il dettaglio sta nel suggerimento).</summary>
        public static string EffettoBreveLotto(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (Partita.EdificioDi(tipo))
            {
                case TipoEdificio.Parco: return $"ambiente +{Numero(p.AmbienteParco)} qui, +{Numero(p.AmbienteParcoVicino)} accanto";
                case TipoEdificio.Ambulatorio: return $"salute +{Numero(p.SaluteAmbulatorio)} qui, +{Numero(p.SaluteAmbulatorioVicino)} accanto";
                case TipoEdificio.Clinica: return $"salute +{Numero(p.SaluteClinica)} qui, +{Numero(p.SaluteClinicaVicino)} accanto";
                case TipoEdificio.Scuola: return $"coesione +{Numero(p.CoesioneScuola)} a settimana; assemblee più piene";
                case TipoEdificio.CentroSociale:
                case TipoEdificio.CampoSportivo:
                case TipoEdificio.Mensa:
                case TipoEdificio.Covo: return EffettoBreveLavori(tipo, p, false);
                case TipoEdificio.Piazza:
                case TipoEdificio.Poliambulatorio:
                case TipoEdificio.MercatoCoperto: return EffettoBreveOpera(tipo, p); // rivale vivo 6
                default: return $"paura −{Numero(p.CaloPauraPolizia)} in più a settimana; la violenza dà più sospetto";
            }
        }

        /// <summary>"4 settimane · 5 cr/settimana"; "3 settimane · gratis dopo".</summary>
        public static string TempiLotto(VoceLotto voce)
        {
            var parti = new List<string>();
            if (voce.Settimane > 0) parti.Add(voce.Settimane == 1 ? "pronto in 1 settimana" : $"pronto in {voce.Settimane} settimane");
            if (voce.Settimane > 0) parti.Add(voce.Mantenimento > 0 ? $"poi {voce.Mantenimento} cr a settimana" : "poi niente da pagare");
            return string.Join(" · ", parti);
        }
        // ---------------------------------------------------------------- parte 4: saldo e bilancio

        /// <summary>La scritta della barretta del saldo: "+15 a settimana".</summary>
        public static string SaldoBreve(PrevisioneCrediti prev) => $"{Segno(prev.Saldo)} a settimana";

        /// <summary>Al passaggio del mouse sulla barretta: entrate e uscite in una riga.</summary>
        public static string EntrateEUscite(PrevisioneCrediti prev) =>
            $"Entrate {Segno(prev.Entrate)} · uscite {Segno(-(prev.Stipendi + prev.Mantenimento))} (stipendi {prev.Stipendi}, edifici {prev.Mantenimento}) · saldo {Segno(prev.Saldo)}. Clic o F9: il bilancio.";

        /// <summary>La nota di un isolato nel bilancio: quota e pizzo, o perche' non da' niente.</summary>
        public static string NotaEntrataIsolato(Partita p, EntrataIsolato e)
        {
            Isolato qui = p.Quartiere.Isolati[e.Isolato];
            var parti = new List<string>();
            if (qui.TenutoDa == IdFazione.Giocatore)
            {
                string quota = p.Parametri.QuotaPossibile ? $"quota {Minuscola(NomeQuota(qui.QuotaScelta))}" : "contributi";
                parti.Add(e.Contributo > 0 ? $"{quota} {Segno(e.Contributo)}"
                    : qui.QuotaScelta == Quota.Nessuna && p.Parametri.QuotaPossibile ? $"{quota}"
                    : $"{quota}: niente, ti seguono meno di quanti si piegano");
            }

            if (e.Pizzo > 0) parti.Add($"{PizzoDa(e.CheSiPiegano)} {Segno(e.Pizzo)}");
            return string.Join(" · ", parti);
        }

        public const string TitoloBilancio = "Bilancio";

        // ---------------------------------------------------------------- parte 4: richieste e quota nella scheda

        public static string CheCosaChiedono(VoceRichiesta voce)
        {
            switch (voce)
            {
                case VoceRichiesta.Ambulatorio: return "un ambulatorio";
                case VoceRichiesta.Clinica: return "la clinica";
                case VoceRichiesta.Parco: return "un parco";
                case VoceRichiesta.Scuola: return "una scuola";
                case VoceRichiesta.Polizia: return "il posto di polizia";
                default: return "una quota più bassa";
            }
        }

        /// <summary>Le settimane che restano per rispondere, questa compresa (allo scatto della scadenza e' ignorata).</summary>
        public static int SettimanePerRispondere(Partita p, Richiesta r) => Math.Max(1, r.Scadenza - p.SettimanaInCorso + 1);

        /// <summary>Sulla targa: "chiedono · 3".</summary>
        /// <summary>T59: sulla targa, accanto all'icona della cosa chiesta: "8 sett.".</summary>
        public static string SegnoRichiesta(Partita p, Richiesta r) => SettimaneBrevi(SettimanePerRispondere(p, r));

        /// <summary>Nel riquadro della scheda.</summary>
        public static string TestoRichiesta(Partita p, Richiesta r)
        {
            int resta = SettimanePerRispondere(p, r);
            string tempo = resta == 1 ? "questa è l'ultima settimana per rispondere" : $"hai {resta} settimane per rispondere";
            string promessa = r.Promessa ? " Hai promesso: se poi non la fai, ti costa il doppio." : "";
            return $"Gli abitanti chiedono {CheCosaChiedono(r.Voce)}: {tempo}.{promessa}";
        }

        /// <summary>
        /// Che cosa succede se la fai o no. Dopo la promessa i numeri sono quelli della promessa mancata; con la quota
        /// (fermento 0.1) abbassarla evita solo la penalita'.
        /// </summary>
        public static string EffettoRichiesta(ParametriSimulazione p, Richiesta r)
        {
            string fai = r.Voce == VoceRichiesta.QuotaPiuBassa && p.QuotaSuRichiestaSenzaPremio
                ? $"Se abbassi la quota: nessun sostegno in più, eviti solo la penalità; poi qui la quota alta non si rimette per {p.SettimaneQuotaAltaBloccata} settimane. "
                : $"Se la fai: sostegno +{Numero(p.SostegnoRichiestaEsaudita)} qui e +{Numero(p.SostegnoRichiestaEsauditaVicini)} nei confinanti non tuoi. ";
            string non = r.Promessa
                ? $"Se non la fai dopo la promessa: sostegno −{Numero(p.CaloPromessaMancata)}, coesione −{Numero(p.CoesionePromessaMancata)} e per {p.SettimaneLimitePromessaMancata} settimane il sostegno non supera {Numero(p.LimiteSostegno)}."
                : $"Se la ignori: sostegno −{Numero(p.CaloRichiestaIgnorata)}, coesione −{Numero(p.CoesioneRichiestaIgnorata)} e per {p.SettimaneLimiteIgnorata} settimane il sostegno non supera {Numero(p.LimiteSostegno)}.";
            return fai + non;
        }

        /// <summary>Per la cronaca: una richiesta nuova o chiusa.</summary>
        public static string CronacaRichiesta(Richiesta r, Partita p)
        {
            switch (r.Esito)
            {
                case EsitoRichiesta.InAttesa:
                    return $"Isolato {r.Isolato}: gli abitanti chiedono {CheCosaChiedono(r.Voce)} ({SettimanePerRispondere(p, r)} settimane per rispondere).";
                case EsitoRichiesta.Esaudita:
                    return r.Voce == VoceRichiesta.QuotaPiuBassa && p.Parametri.QuotaSuRichiestaSenzaPremio
                        ? $"Isolato {r.Isolato}: hai abbassato la quota come chiedevano. Niente penalità; la quota alta resta bloccata {p.Parametri.SettimaneQuotaAltaBloccata} settimane."
                        : $"Isolato {r.Isolato}: hai fatto quello che chiedevano ({CheCosaChiedono(r.Voce)}). Sostegno in più.";
                case EsitoRichiesta.Ignorata: return $"Isolato {r.Isolato}: non hai risposto alla richiesta ({CheCosaChiedono(r.Voce)}). Sostegno e coesione in meno.";
                case EsitoRichiesta.PromessaMancata: return $"Isolato {r.Isolato}: promessa mancata ({CheCosaChiedono(r.Voce)}). Sostegno e coesione in meno, il doppio.";
                default: return $"Isolato {r.Isolato}: non è più tuo, la richiesta cade.";
            }
        }

        /// <summary>Sotto i pulsanti della quota: in vigore, scelta, ferma.</summary>
        public static string StatoQuota(Partita p, Isolato qui)
        {
            string testo = qui.Quota == qui.QuotaScelta
                ? $"In vigore: {Minuscola(NomeQuota(qui.Quota))}. {EffettoQuota(qui.Quota, p.Parametri)}"
                : $"In vigore: {Minuscola(NomeQuota(qui.Quota))}; dallo scatto: {Minuscola(NomeQuota(qui.QuotaScelta))}. {EffettoQuota(qui.QuotaScelta, p.Parametri)}";
            int ferma = p.QuotaFermaFinoA(qui) - p.SettimanaInCorso + 1;
            if (ferma > 0) testo += ferma == 1 ? " Si può cambiare dalla settimana prossima." : $" Si può cambiare tra {ferma} settimane.";
            return testo;
        }

        /// <summary>Il limite del sostegno, se c'e'.</summary>
        public static string LimiteQui(Partita p, int isolato)
        {
            double? limite = p.LimiteSostegno(isolato, IdFazione.Giocatore);
            return limite.HasValue ? $"Qui il sostegno verso di te non supera {Numero(limite.Value)}." : null;
        }

        /// <summary>Nella scheda, un lotto in una riga: "Lotto 1: ambulatorio, aperto".</summary>
        public static string LottoInBreve(Partita p, Isolato qui, int lotto)
        {
            int settimana = p.SettimanaInCorso;
            string nome = p.Parametri.CaselleEPiccoli ? "Casella" : "Lotto";
            if (MenuDelLotto.ParcoSullaCasella(p, qui, lotto))
                return $"{nome} {lotto + 1}: parco{(qui.ParcoPiccolo(settimana) && p.Parametri.CaselleEPiccoli ? " piccolo" : "")}, {(qui.Parco(settimana) == StatoParco.Cantiere ? "in cantiere" : "pronto")}";
            Edificio e = MenuDelLotto.EdificioSullaCasella(p, qui, lotto);
            if (e != null)
            {
                string stato = !e.Pronto(settimana) ? "in cantiere" : e.Aperto(settimana) ? "aperto" : "chiuso";
                string piccolo = e.Piccolo(settimana) && p.Parametri.CaselleEPiccoli ? " piccolo" : "";
                return $"{nome} {lotto + 1}: {NomeEdificio(e.Tipo(settimana))}{piccolo}, {stato}";
            }

            Attivita a = MenuDelLotto.AttivitaSullaCasella(p, qui, lotto);
            if (a != null) return $"{nome} {lotto + 1}: {AttivitaInBreve(p, a)}";
            if (qui.Palazzo(lotto)) return $"{nome} {lotto + 1}: palazzo dell'investitore"; // T64
            return qui.Macerie(lotto) ? $"{nome} {lotto + 1}: macerie" : $"{nome} {lotto + 1}: libera";
        }

        /// <summary>"negozio tuo, aperto"; "bancarella indipendente".</summary>
        public static string AttivitaInBreve(Partita p, Attivita a)
        {
            int settimana = p.SettimanaInCorso;
            int livello = Math.Max(1, a.LivelloPronto(settimana));
            bool f = Femminile(a.Ramo, livello);
            string di = a.Indipendente ? "indipendente" : a.Di == IdFazione.Giocatore ? (f ? "tua" : "tuo") : "del rivale";
            string stato = a.InCantiere(settimana) ? "in cantiere" : a.InSciopero ? "in sciopero" : a.Chiusa(settimana) ? (f ? "chiusa" : "chiuso") : (f ? "aperta" : "aperto");
            string dove = a.Casella < 0 ? " (marciapiede)" : "";
            return $"{Maiuscola(NomeAttivita(a.Ramo, livello))} {di}, {stato}{dove}";
        }

        // ---------------------------------------------------------------- parte 4: guida

        // ---------------------------------------------------------------- fermento 0.2: il menu nella colonna

        public static string TornaAllaScheda(int isolato) => $"← Scheda dell'isolato {isolato}";
        public const string CheCosaCostruire = "COSTRUIRE QUI";
        public const string CheCosaFare = "GESTIRE";
        public static string DaCrediti(int crediti) => crediti <= 0 ? "gratis" : $"da {crediti} cr";

        // ---------------------------------------------------------------- fermento 0.4: il bilancio a gruppi

        public const string GruppoGenerale = "Lavoro e uomini";

        /// <summary>"Isolato 3" diventa "Entrate"; "Ambulatorio, isolato 3" diventa "Ambulatorio".</summary>
        public static string VoceNelGruppo(string voce, int isolato)
        {
            if (voce == $"Isolato {isolato}") return "Entrate";
            string coda = $", isolato {isolato}";
            return voce.EndsWith(coda) ? voce.Substring(0, voce.Length - coda.Length) : voce;
        }

        public const string LegendaEdifici = "edificio in fondo all'isolato (clic: il menu del lotto); grigio con le assi: chiuso";
        public const string LegendaCaselle = "edificio o attività in fondo all'isolato (clic: il menu della casella); grigio con le assi: chiuso";

        public static List<string> GuidaCostruireBasi(ParametriSimulazione p, bool senzaScadenza = false)
        {
            var righe = new List<string>();
            if (MenuDelLotto.ConLotti(p))
            {
                righe.Add(p.CaselleEPiccoli
                    ? $"Ogni isolato ha {p.CasellePerIsolato} caselle in fila, in fondo: un edificio intero prende le 2 caselle di una metà, uno piccolo una. Clic su una casella: il menu con parco, ambulatorio, scuola e polizia, intero e piccolo uno accanto all'altro, con costo, settimane, mantenimento ed effetto; su un edificio: ampliare, ingrandire, chiudere o riaprire, demolire."
                    : $"Ogni isolato ha {p.LottiPerIsolato} lotti, in fondo. Clic su un lotto: il menu con parco, ambulatorio, scuola e polizia, con costo, settimane, mantenimento ed effetto; su un edificio: ingrandire, chiudere o riaprire, demolire.");
                righe.Add("Un edificio resta all'isolato: lavora per chi lo tiene, e chi lo tiene ne paga il mantenimento ogni settimana, dopo gli stipendi, dal più vecchio. Se i crediti non bastano, gli ultimi restano chiusi e non fanno niente.");
            }

            if (p.QuotaPossibile)
                righe.Add($"Quota per la cassa comune, isolato per isolato, nella scheda: nessuna (sostegno +{Numero(p.SostegnoQuotaNessuna)} a settimana), normale ({Crediti(p.CreditiContributo)}), alta ({Crediti(p.CreditiQuotaAlta)}, ma il sostegno non supera {Numero(p.LimiteSostegnoQuotaAlta)}). Dopo un cambio resta ferma {p.SettimaneQuotaFerma} settimane.");
            if (p.RichiestePossibili)
                righe.Add($"Richieste: in un isolato tuo da almeno {p.SettimaneTenutoPerRichiesta} settimane gli abitanti chiedono quello che manca. Hai {p.SettimaneRisposta} settimane per farlo; «Prometti» ne dà altre {p.SettimanePromessa}, ma mancare la promessa costa il doppio.");
            if (MenuDelLotto.ConLotti(p) || p.QuotaPossibile)
                righe.Add("Bilancio (F9, o clic su Denaro o sulla barretta del saldo): entrate e uscite della settimana isolato per isolato, che cosa chiuderà, i crediti tra 4 settimane. Vista Soldi (F8): quali isolati rendono e quali costano.");
            righe.AddRange(GuidaFermentoBasi(p));
            righe.AddRange(GuidaLavoriBasi(p));
            righe.AddRange(GuidaSituazioniBasi(p, senzaScadenza));
            righe.AddRange(GuidaSituazioniNuove(p)); // T64
            righe.AddRange(GuidaRivaliBasi(p));
            return righe;
        }

        public static List<string> GuidaSimboliCostruire(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (MenuDelLotto.ConLotti(p))
            {
                righe.Add("Edifici bassi in fondo all'isolato: ambulatorio bianco con la croce verde, clinica più grande con due fasce verdi, scuola con il tetto verde acqua e l'orologio, posto di polizia scuro con la fascia a scacchi e il lampeggiante.");
                righe.Add("Pali, assi e muri che salgono: il cantiere, con le settimane che mancano. Colori spenti e assi sulla porta: chiuso.");
            }

            if (p.RichiestePossibili) righe.Add("Icona di un edificio e «3 sett.» sulla targa: una richiesta degli abitanti e le settimane che restano per rispondere."); // T59
            if (MenuDelLotto.ConLotti(p) || p.QuotaPossibile)
                righe.Add("Barretta accanto a Denaro: il saldo della settimana, zero al centro; verde verso destra se guadagni, rossa verso sinistra se perdi. Le spese di un'azione non la spostano.");
            righe.AddRange(GuidaFermentoSimboli(p));
            righe.AddRange(GuidaLavoriSimboli(p));
            righe.AddRange(GuidaSituazioniSimboli(p));
            return righe;
        }

        // ---------------------------------------------------------------- parte 4: cronaca

        public static string EdificioPronto(TipoEdificio tipo, int isolato) =>
            EdificioFemminile(tipo) ? $"Nell'isolato {isolato} {Articolo(tipo)} è pronta." : $"Nell'isolato {isolato} {Articolo(tipo)} è pronto.";

        /// <summary>T58: pronto ma chiuso, con il motivo ("Nell'isolato 7 la scuola è pronta, ma resta chiusa: la banda non paga.").</summary>
        public static string EdificioProntoMaChiuso(TipoEdificio tipo, int isolato, MotivoChiuso motivo) =>
            $"Nell'isolato {isolato} {Articolo(tipo)} è {(EdificioFemminile(tipo) ? "pronta, ma resta chiusa" : "pronto, ma resta chiuso")}: {MotivoChiusoBreve(motivo)}.";

        public static string EdificioChiusoPerICrediti(TipoEdificio tipo, int isolato) =>
            $"{Maiuscola(Articolo(tipo))} dell'isolato {isolato} resta chiuso: i crediti non bastano per il mantenimento.";

        private static string Articolo(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Ambulatorio: return "l'ambulatorio";
                case TipoEdificio.Clinica: return "la clinica";
                case TipoEdificio.Scuola: return "la scuola";
                case TipoEdificio.Parco: return "il parco";
                case TipoEdificio.CentroSociale: return "il centro sociale";
                case TipoEdificio.CampoSportivo: return "il campo sportivo";
                case TipoEdificio.Mensa: return "la mensa";
                case TipoEdificio.Covo: return "il covo";
                default: return "il posto di polizia";
            }
        }

        public static string EdificioCominciato(IdFazione chi, TipoAzione tipo, int isolato, int settimane, TipoRivale rivale)
        {
            TipoEdificio edificio = Partita.EdificioDi(tipo);
            string cosa = edificio == TipoEdificio.Clinica ? "l'ingrandimento in clinica" : $"il cantiere {Del(Articolo(edificio))}";
            string chiFa = chi == IdFazione.Giocatore ? "Hai aperto" : $"{Maiuscola(IlRivale(rivale))} ha aperto";
            return $"{chiFa} {cosa} nell'isolato {isolato}: pronto {TraSettimane(settimane)}.";
        }

        /// <summary>Nella cronaca, le altre azioni del rivale sugli edifici e sulla quota.</summary>
        private static string AzioneDelRivaleCostruire(TipoAzione tipo, string chi, string dove)
        {
            switch (tipo)
            {
                case TipoAzione.ChiudereEdificio: return $"{chi} ha chiuso un edificio{dove}.";
                case TipoAzione.RiaprireEdificio: return $"{chi} ha riaperto un edificio{dove}.";
                case TipoAzione.Demolire: return $"{chi} ha demolito{dove}.";
                case TipoAzione.CambiareQuota: return $"{chi} ha cambiato la quota{dove}.";
                case TipoAzione.Promettere: return $"{chi} ha promesso agli abitanti{dove}.";
                default: return AzioneDelRivaleNovita(tipo, chi, dove);
            }
        }

        /// <summary>"la scuola" -> "della scuola"; "il covo" -> "del covo"; "l'ambulatorio" -> "dell'ambulatorio".</summary>
        private static string Del(string articolo) =>
            articolo.StartsWith("il ") ? "del " + articolo.Substring(3) : "del" + articolo;

        /// <summary>Sopra un cantiere: "Scuola · 3 settimane".</summary>
        public static string CartellinoEdificio(TipoEdificio tipo, int mancano) =>
            $"{Maiuscola(NomeEdificio(tipo))} · {(mancano == 1 ? "1 settimana" : $"{mancano} settimane")}";
    }
}
