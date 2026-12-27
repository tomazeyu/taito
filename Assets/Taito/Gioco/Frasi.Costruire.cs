using Taito.Simulazione;

namespace Taito.Gioco
{
    // Parte 3 (T39): edifici, mantenimento, quota e richieste. Numeri solo da Parametri.
    public static partial class Frasi
    {
        private static bool EdificioDaCostruire(TipoAzione? tipo) =>
            tipo >= TipoAzione.AmbulatorioConIVicini && tipo <= TipoAzione.PostoDiPolizia;

        public static string NomeEdificio(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Parco: return "parco";
                case TipoEdificio.Ambulatorio: return "ambulatorio";
                case TipoEdificio.Clinica: return "clinica";
                case TipoEdificio.Scuola: return "scuola";
                default: return "posto di polizia";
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
                    return $"{Crediti(p.CreditiQuotaAlta)}; il sostegno non supera {Numero(p.LimiteSostegno)} ({Numero(p.LimiteSostegnoConMerito)} con merito almeno {Numero(p.MeritoPerLimiteAlto)}); più rancore.";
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
                default: return null;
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
                default: return "";
            }
        }

        private static string RifiutoCostruire(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.LottiPieni: return $"I lotti dell'isolato sono pieni ({p.LottiPerIsolato}): per costruire bisogna demolire qualcosa.";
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
                default: return null;
            }
        }

        private static string MotivoBreveCostruire(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.LottiPieni: return "lotti pieni";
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
                default: return null;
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
                    return new VoceGuida(effetto, "Dove la paura pesa: aiuta chi non usa la paura.", "Toglie paura anche alla tua banda.");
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
    }
}
