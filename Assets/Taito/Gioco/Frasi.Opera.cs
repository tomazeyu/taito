using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un rivale vivo, parte 6: le frasi dell'opera del quartiere e dei crediti spesi per voce.</summary>
    public static partial class Frasi
    {
        public const string NomeDellOpera = "Opera del quartiere";

        // Rivale vivo 7: il pannello del rivale.
        public const string TitoloUltimeMosse = "Le sue ultime mosse (settimana: che cosa)";
        public const string Forse = "Forse · ";

        public static string IsolatiDelRivale(int quanti) => quanti == 1 ? "1 isolato" : $"{quanti} isolati";

        private static bool AzioneOpera(TipoAzione tipo) =>
            tipo == TipoAzione.OperaPiazza || tipo == TipoAzione.OperaPoliambulatorio || tipo == TipoAzione.OperaMercatoCoperto;

        private static string NomeEdificioOpera(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Piazza: return "piazza";
                case TipoEdificio.Poliambulatorio: return "poliambulatorio";
                case TipoEdificio.MercatoCoperto: return "mercato coperto";
                default: return null;
            }
        }

        private static string NomeOpera(TipoAzione tipo) =>
            AzioneOpera(tipo) ? Maiuscola(NomeEdificioOpera(Partita.EdificioDi(tipo))) : NomeIncarichi(tipo); // T61

        private static string NomeBreveOpera(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.OperaPiazza: return "Piazza";
                case TipoAzione.OperaPoliambulatorio: return "Poliamb.";
                case TipoAzione.OperaMercatoCoperto: return "Mercato";
                default: return NomeBreveIncarichi(tipo); // T61
            }
        }

        /// <summary>Che cosa alza l'opera: "ambiente", "salute", "ricchezza".</summary>
        private static string CosaAlza(TipoEdificio tipo) =>
            tipo == TipoEdificio.Piazza ? "ambiente" : tipo == TipoEdificio.Poliambulatorio ? "salute" : "ricchezza";

        private static string EffettoOpera(TipoAzione tipo, ParametriSimulazione p)
        {
            if (!AzioneOpera(tipo)) return EffettoIncarichi(tipo, p); // T61
            TipoEdificio e = Partita.EdificioDi(tipo);
            return $"L'opera del quartiere: {CosaAlza(e)} +{Numero(p.EffettoOpera)} qui e negli isolati confinanti, finché è aperta. "
                   + $"Quando apre, sostegno +{Numero(p.SostegnoAperturaOpera)} da tutti quelli che ci abitano. "
                   + $"Una sola per partita, dalla metà, tenendo almeno {p.IsolatiPerOpera} isolati.";
        }

        private static string RischioOpera(TipoAzione tipo, ParametriSimulazione p) =>
            AzioneOpera(tipo)
                ? $"{Crediti(p.CostoOpera)} e {Settimane(p.SettimaneOpera)} di cantiere, poi {Crediti(p.MantenimentoOpera)} a settimana. Se perdi l'isolato, l'opera resta a chi lo prende."
                : RischioIncarichi(tipo, p); // T61

        /// <summary>Nel menu della casella: "ambiente +10 qui e accanto · sostegno +5 all'apertura · 2 caselle".</summary>
        private static string EffettoBreveOpera(TipoAzione tipo, ParametriSimulazione p) =>
            AzioneOpera(tipo)
                ? $"{CosaAlza(Partita.EdificioDi(tipo))} +{Numero(p.EffettoOpera)} qui e accanto · sostegno +{Numero(p.SostegnoAperturaOpera)} all'apertura"
                : null;

        private static string RifiutoOpera(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.OperaGiaFatta: return "L'opera del quartiere l'hai già fatta: una per partita.";
                case MotivoRifiuto.OperaTroppoPresto: return "L'opera del quartiere si fa dalla metà della partita.";
                case MotivoRifiuto.IsolatiPerLOpera: return $"Per l'opera del quartiere servono almeno {p.IsolatiPerOpera} isolati tuoi.";
                default: return RifiutoIncarichi(motivo, p); // T61
            }
        }

        private static string MotivoBreveOpera(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.OperaGiaFatta: return "già fatta";
                case MotivoRifiuto.OperaTroppoPresto: return "dalla metà partita";
                case MotivoRifiuto.IsolatiPerLOpera: return "servono 3 isolati";
                default: return MotivoBreveIncarichi(motivo); // T61
            }
        }

        private static string CausaOpera(Causa causa) => causa == Simulazione.Causa.Opera ? "l'opera del quartiere" : CausaIncarichi(causa) ?? CausaSenzaScadenza(causa); // T61, T71

        private static VoceGuida GuidaOpera(TipoAzione tipo, ParametriSimulazione p) =>
            new VoceGuida(EffettoOpera(tipo, p), "Quando hai crediti da parte e tre isolati: dove ti serve tenere l'isolato e quelli accanto.",
                RischioOpera(tipo, p));

        private static string AzioneDelRivaleOpera(TipoAzione tipo, string chi, string dove) =>
            AzioneOpera(tipo) ? $"{chi} ha aperto il cantiere dell'opera del quartiere ({NomeEdificioOpera(Partita.EdificioDi(tipo))}){dove}." : AzioneDelRivaleIncarichi(tipo, chi, dove); // T61

        private static string FattoOpera(FattoSituazione f, Partita p)
        {
            if (f.Tipo != TipoFattoSituazione.OperaAperta) return null;
            string chi = f.Fazione == IdFazione.Giocatore ? "La tua" : $"L'opera {DelRivale(p.Rivale)}:";
            string cosa = NomeEdificioOpera((TipoEdificio)f.Quanti);
            return f.Fazione == IdFazione.Giocatore
                ? $"La tua opera del quartiere ha aperto: il {cosa} nell'isolato {f.Isolato}. Sostegno +{Numero(p.Parametri.SostegnoAperturaOpera)} lì e accanto."
                : $"{chi} il {cosa} nell'isolato {f.Isolato} ha aperto. Sostegno +{Numero(p.Parametri.SostegnoAperturaOpera)} a lui lì e accanto.";
        }

        /// <summary>6: nella guida, con l'interruttore acceso.</summary>
        public static List<string> GuidaOpera(ParametriSimulazione p, bool senzaScadenza = false)
        {
            var righe = new List<string>();
            if (!p.OperaDelQuartiere) return righe;
            righe.Add($"Dalla {(senzaScadenza ? $"settimana {p.MetaSenzaScadenza}" : "metà della partita")}, con almeno {p.IsolatiPerOpera} isolati, puoi fare l'opera del quartiere (una sola): piazza, poliambulatorio o mercato coperto. "
                      + $"{Crediti(p.CostoOpera)}, {Settimane(p.SettimaneOpera)}, {Crediti(p.MantenimentoOpera)} a settimana, due caselle; alza ambiente, salute o ricchezza di {Numero(p.EffettoOpera)} lì e accanto. "
                      + "L'attivista rivale e l'imprenditore la fanno anche loro.");
            return righe;
        }

        private static readonly (VoceSpesa Voce, string Nome)[] NomiSpese =
        {
            (VoceSpesa.Uomini, "uomini"), (VoceSpesa.Edifici, "edifici"), (VoceSpesa.Attivita, "attività"), (VoceSpesa.Persone, "persone"),
            (VoceSpesa.Trattative, "spie e trattative"), (VoceSpesa.Opera, "opera"), (VoceSpesa.Eventi, "eventi"), (VoceSpesa.Altro, "altro")
        };

        /// <summary>
        /// 6: a fine partita, per te e per il rivale: "Tu: uomini 120, edifici 300, opera 286 · ti restano 85 crediti".
        /// Solo le voci con qualcosa.
        /// </summary>
        public static string RigaDelleSpese(Partita p, IdFazione chi)
        {
            Fazione f = p.Fazione(chi);
            var parti = new List<string>();
            foreach ((VoceSpesa voce, string nome) in NomiSpese)
                if (f.Spesi(voce) > 0) parti.Add($"{nome} {f.Spesi(voce)}");
            string spesi = parti.Count == 0 ? "niente speso" : "spesi " + string.Join(", ", parti);
            return chi == IdFazione.Giocatore
                ? $"Tu: {spesi} · ti restano {Crediti(f.Denaro)}."
                : $"{Maiuscola(IlRivale(p.Rivale))}: {spesi} · gli restano {Crediti(f.Denaro)}.";
        }
    }
}
