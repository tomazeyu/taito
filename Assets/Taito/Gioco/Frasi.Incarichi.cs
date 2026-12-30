using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Quartieri diversi, parte 1 (T61): affidare un isolato a un militante. I numeri vengono da Parametri.</summary>
    public static partial class Frasi
    {
        private static bool AzioneIncarichi(TipoAzione tipo) => tipo == TipoAzione.Affidare || tipo == TipoAzione.RevocareIncarico;

        private static string NomeIncarichi(TipoAzione tipo) =>
            tipo == TipoAzione.Affidare ? "Affidare un isolato" : tipo == TipoAzione.RevocareIncarico ? "Revocare l'incarico" : null;

        private static string NomeBreveIncarichi(TipoAzione tipo) =>
            tipo == TipoAzione.Affidare ? "Affida" : tipo == TipoAzione.RevocareIncarico ? "Revoca" : null;

        /// <summary>Nella scheda del militante: "Affida l'isolato 4".</summary>
        public static string AffidaLIsolato(int isolato) => $"Affida l'isolato {isolato}";

        private static string EffettoIncarichi(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Affidare:
                    return EffettoAffidare(p, p.PersoneIncarico);
                case TipoAzione.RevocareIncarico: return "L'incarico finisce subito, gratis.";
                default: return null;
            }
        }

        private static string EffettoAffidare(ParametriSimulazione p, int persone) =>
            $"Ogni settimana il militante parla con le {persone} persone dell'isolato più vicine a seguirti che ancora non ti seguono: "
            + $"sostegno +{Numero(p.SostegnoIncarico)} a testa (una tua Parlare: +{Numero(p.SostegnoParlare)}{ConParlareRipetuto(p)}), con carattere e testardaggine. "
            + $"{Crediti(p.CostoIncarico)} a settimana. Quando ti seguono tutti, smette e te lo dice.";

        private static string RischioIncarichi(TipoAzione tipo, ParametriSimulazione p) =>
            tipo == TipoAzione.Affidare
                ? $"Smette se il suo sostegno scende sotto {Numero(p.SostegnoMinimoIncarico)} o se si piega al rivale; dove il rivale ha uomini prende "
                  + $"paura +{Numero(p.PauraIncarico)} a settimana. Senza crediti, quella settimana non parla. L'imprenditore, con le sue offerte di lavoro, "
                  + "cerca prima chi ha un incarico."
                : null;

        private static string RifiutoIncarichi(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.GiaIncaricato: return "Ha già un incarico.";
                case MotivoRifiuto.TroppiIncarichi:
                    return $"Hai già tutti gli incarichi che puoi dare: 1, 2 con {p.IsolatiPerSecondoIncarico} isolati tuoi, 3 con {p.IsolatiPerTerzoIncarico}.";
                case MotivoRifiuto.IsolatoLontano: return "Si affida solo il suo isolato o uno confinante.";
                case MotivoRifiuto.NessunIncarico: return "Non ha un tuo incarico.";
                default: return null;
            }
        }

        private static string MotivoBreveIncarichi(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.GiaIncaricato: return "ha già un incarico";
                case MotivoRifiuto.TroppiIncarichi: return "troppi incarichi";
                case MotivoRifiuto.IsolatoLontano: return "isolato lontano";
                case MotivoRifiuto.NessunIncarico: return "nessun incarico";
                default: return null;
            }
        }

        private static string CausaIncarichi(Causa causa) => causa == Simulazione.Causa.Incarico ? "un militante con un incarico" : null;

        private static VoceGuida GuidaIncarichi(TipoAzione tipo, ParametriSimulazione p) =>
            new VoceGuida(EffettoIncarichi(tipo, p),
                "Dove ti mancano poche persone e hai un militante lì o accanto: parla per te mentre fai altro.",
                RischioIncarichi(tipo, p) ?? "");

        private static string AzioneDelRivaleIncarichi(TipoAzione tipo, string chi, string dove) =>
            tipo == TipoAzione.Affidare ? $"{chi} ha affidato un isolato a un suo militante{dove}." : null;

        /// <summary>Nella scheda del militante: "Parla nell'isolato 4 dalla settimana 12. Ultima settimana: +15 con 3 vicini."</summary>
        public static string StatoIncarico(Partita p, Incarico i)
        {
            string stato = $"Parla per {(i.Di == IdFazione.Giocatore ? "te" : IlRivale(p.Rivale))} nell'isolato {i.Isolato} dalla settimana {i.DallaSettimana}.";
            FattoIncarico ultimo = null;
            foreach (FattoIncarico f in p.FattiIncarichi)
                if (f.Militante == i.Militante && f.Settimana >= i.DallaSettimana) ultimo = f;
            if (ultimo == null) return stato + " Comincia allo scatto.";
            return ultimo.Tipo == TipoFattoIncarico.SenzaCrediti
                ? stato + " L'ultima settimana non ha parlato: mancavano i crediti."
                : stato + $" Ultima settimana: +{Numero(ultimo.Sostegno)} con {Persone(ultimo.Ascoltati?.Count ?? 0)}.";
        }

        /// <summary>
        /// La cronaca degli incarichi: "Nadia ha parlato con 3 vicini nell'isolato 4: +15". Del rivale senza nomi di chi ha
        /// ascoltato.
        /// </summary>
        public static string FattoIncarico(Partita p, FattoIncarico f, IReadOnlyList<string> nomi = null)
        {
            bool tu = f.Di == IdFazione.Giocatore;
            string chi = tu ? Nome(nomi, f.Militante) : $"Un militante {DelRivale(p.Rivale)}";
            switch (f.Tipo)
            {
                case TipoFattoIncarico.HaParlato:
                {
                    int n = f.Ascoltati?.Count ?? 0;
                    string vicini = n == 1 ? "1 vicino" : $"{n} vicini";
                    return tu
                        ? $"{chi} ha parlato con {vicini} nell'isolato {f.Isolato}: +{Numero(f.Sostegno)}"
                        : $"{chi} ha parlato con {vicini} nell'isolato {f.Isolato}.";
                }

                case TipoFattoIncarico.SenzaCrediti: return $"{chi} questa settimana non ha parlato: mancavano i crediti per l'incarico.";
                case TipoFattoIncarico.TuttiSeguono:
                    return tu ? $"Nell'isolato {f.Isolato} ti seguono tutti: {chi} ha finito l'incarico." : $"{chi} ha finito l'incarico nell'isolato {f.Isolato}.";
                case TipoFattoIncarico.SostegnoBasso:
                    return $"{chi} ha lasciato l'incarico nell'isolato {f.Isolato}: il suo sostegno è sceso sotto {Numero(p.Parametri.SostegnoMinimoIncarico)}.";
                case TipoFattoIncarico.SiPiega: return $"{chi} ha lasciato l'incarico nell'isolato {f.Isolato}: ha troppa paura.";
                case TipoFattoIncarico.LavoraPerIlRivale: return $"{chi} ha lasciato l'incarico nell'isolato {f.Isolato}: ora lavora per l'altro.";
                case TipoFattoIncarico.Revocato:
                    return tu ? $"Hai revocato l'incarico a {chi}." : $"{Maiuscola(IlRivale(p.Rivale))} ha revocato un incarico nell'isolato {f.Isolato}.";
                default: return "";
            }
        }

        /// <summary>Nel bilancio: "incarico di Nadia (isolato 4)".</summary>
        public static string VoceIncarico(VoceAffari v, IReadOnlyList<string> nomi = null) =>
            $"incarico di {Nome(nomi, v.Attivita)} (isolato {v.Isolato})";

        /// <summary>Guida, «Le basi»: una riga sugli incarichi, con la regola accesa.</summary>
        public static List<string> GuidaAffidare(ParametriSimulazione p, bool senzaScadenza = false)
        {
            var righe = new List<string>();
            if (!p.Affidare) return righe;
            righe.Add($"Affidare un isolato (dalla scheda di un tuo militante): mezza giornata, una volta; poi il militante parla ogni settimana "
                      + $"con {(senzaScadenza ? p.PersoneIncaricoSenzaScadenza : p.PersoneIncarico)} persone del suo isolato o di uno confinante, +{Numero(p.SostegnoIncarico)} a testa, per {Crediti(p.CostoIncarico)} a settimana. "
                      + $"Un incarico all'inizio, 2 con {p.IsolatiPerSecondoIncarico} isolati tuoi, 3 con {p.IsolatiPerTerzoIncarico}. Si revoca gratis.");
            if (p.ParlareRipetuto) righe.Add(GuidaParlareRipetuto(p));
            return righe;
        }

        // ------------------------------------------------------------------ T69: Parlare ripetuto

        /// <summary>T69: "la metà", "tre quarti", "il 60%".</summary>
        public static string QuotaRipetuta(double quota) =>
            quota == 0.5 ? "la metà" : quota == 0.75 ? "tre quarti" : quota == 0.25 ? "un quarto" : $"il {Numero(quota * 100)}%";

        /// <summary>Nella scheda di Affida: ", la metà con chi hai sentito da poco".</summary>
        private static string ConParlareRipetuto(ParametriSimulazione p) =>
            p.ParlareRipetuto ? $", {QuotaRipetuta(p.QuotaParlareRipetuto)} con chi hai sentito da poco" : "";

        /// <summary>Guida, «Le basi»: la regola di Parlare ripetuto.</summary>
        public static string GuidaParlareRipetuto(ParametriSimulazione p) =>
            $"Parlare con chi hai già sentito nelle ultime {Settimane(p.SettimaneParlareRipetuto)} rende {QuotaRipetuta(p.QuotaParlareRipetuto)}: "
            + "conviene cambiare persone, o affidare l'isolato a un militante. Vale anche per il rivale; le parlate dei militanti con un incarico non contano.";

        /// <summary>T69: hai parlato con questa persona nelle ultime settimane: una Parlare adesso rende meno.</summary>
        public static bool SentitaDaPoco(Partita p, Abitante a)
        {
            int ultima = a.SettimanaParlato(IdFazione.Giocatore);
            return p.Parametri.ParlareRipetuto && ultima > 0 && p.SettimanaInCorso - ultima <= p.Parametri.SettimaneParlareRipetuto;
        }

        /// <summary>
        /// T69, sotto l'anteprima di Parlare: «Le hai parlato da poco: rende la metà.» o «5 su 8 sentite da poco: con loro rende la
        /// metà.», piu' «Puoi affidare l'isolato a un militante.» se si puo'. Null se nessuna e' stata sentita da poco.
        /// </summary>
        public static string ParlareDaPoco(Partita p, IReadOnlyList<int> persone)
        {
            if (!p.Parametri.ParlareRipetuto || persone.Count == 0) return null;
            int daPoco = 0;
            foreach (int id in persone)
                if (SentitaDaPoco(p, p.Quartiere.Abitanti[id])) daPoco++;
            if (daPoco == 0) return null;
            string quota = QuotaRipetuta(p.Parametri.QuotaParlareRipetuto);
            string riga = persone.Count == 1
                ? $"Le hai parlato da poco: rende {quota}."
                : $"{daPoco} su {persone.Count} sentite da poco: con loro rende {quota}.";
            return PuoiAffidare(p, persone) ? riga + " Puoi affidare l'isolato a un militante." : riga;
        }

        /// <summary>
        /// T69: in uno degli isolati di queste persone un tuo militante puo' prendere l'incarico adesso (tempo e crediti a
        /// parte): ha un incarico libero, l'isolato e' il suo o confina, e nessuno ce l'ha gia'.
        /// </summary>
        public static bool PuoiAffidare(Partita p, IEnumerable<int> persone)
        {
            const IdFazione tu = IdFazione.Giocatore;
            if (!p.Parametri.Affidare || p.IncarichiDi(tu) >= p.IncarichiPossibili(tu)) return false;
            var isolati = new HashSet<int>();
            foreach (int id in persone) isolati.Add(p.Quartiere.Abitanti[id].Isolato);
            foreach (Abitante m in p.Quartiere.Abitanti)
            {
                if (p.Incerto(m) || !p.EMilitante(m, tu) || p.IncaricoDi(m.Id) != null) continue;
                foreach (int isolato in isolati)
                {
                    MotivoRifiuto motivo = p.PuoFare(new Azione(tu, TipoAzione.Affidare, m.Id, isolato));
                    if (motivo == MotivoRifiuto.Nessuno || motivo == MotivoRifiuto.TempoInsufficiente || motivo == MotivoRifiuto.DenaroInsufficiente)
                        return true;
                }
            }

            return false;
        }
    }
}
