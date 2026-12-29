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
                    return $"Ogni settimana il militante parla con le {p.PersoneIncarico} persone dell'isolato più vicine a seguirti che ancora non ti seguono: "
                           + $"sostegno +{Numero(p.SostegnoIncarico)} a testa (una tua Parlare: +{Numero(p.SostegnoParlare)}), con carattere e testardaggine. "
                           + $"{Crediti(p.CostoIncarico)} a settimana. Quando ti seguono tutti, smette e te lo dice.";
                case TipoAzione.RevocareIncarico: return "L'incarico finisce subito, gratis.";
                default: return null;
            }
        }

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
        public static List<string> GuidaAffidare(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (!p.Affidare) return righe;
            righe.Add($"Affidare un isolato (dalla scheda di un tuo militante): mezza giornata, una volta; poi il militante parla ogni settimana "
                      + $"con {p.PersoneIncarico} persone del suo isolato o di uno confinante, +{Numero(p.SostegnoIncarico)} a testa, per {Crediti(p.CostoIncarico)} a settimana. "
                      + $"Un incarico all'inizio, 2 con {p.IsolatiPerSecondoIncarico} isolati tuoi, 3 con {p.IsolatiPerTerzoIncarico}. Si revoca gratis.");
            return righe;
        }
    }
}
