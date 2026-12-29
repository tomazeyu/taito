using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Quartieri diversi, parte 2 (T62): i tipi di quartiere. I numeri vengono da Parametri.</summary>
    public static partial class Frasi
    {
        /// <summary>Nel menu, nell'ordine dei pulsanti.</summary>
        public static string NomeQuartiere(TipoQuartiere tipo)
        {
            switch (tipo)
            {
                case TipoQuartiere.Povero: return "Povero";
                case TipoQuartiere.Benestante: return "Benestante";
                case TipoQuartiere.MoltoUnito: return "Molto unito";
                case TipoQuartiere.Diviso: return "Diviso";
                case TipoQuartiere.InCrisi: return "In crisi";
                case TipoQuartiere.ACaso: return "A caso";
                default: return "Misto";
            }
        }

        /// <summary>"un quartiere povero", per la finestra finale.</summary>
        public static string UnQuartiere(TipoQuartiere tipo)
        {
            switch (tipo)
            {
                case TipoQuartiere.Povero: return "un quartiere povero";
                case TipoQuartiere.Benestante: return "un quartiere benestante";
                case TipoQuartiere.MoltoUnito: return "un quartiere molto unito";
                case TipoQuartiere.Diviso: return "un quartiere diviso";
                case TipoQuartiere.InCrisi: return "un quartiere in crisi";
                default: return "un quartiere misto";
            }
        }

        private static string Da(int min, int max) => $"{min}–{max}";

        /// <summary>I valori di partenza e la regola del quartiere, in una riga.</summary>
        public static string RegolaQuartiere(TipoQuartiere tipo, ParametriSimulazione p)
        {
            bool regole = p.RegoleDeiQuartieri;
            switch (tipo)
            {
                case TipoQuartiere.Povero:
                    return $"Ricchezza {Da(p.RicchezzaMinimaPovero, p.RicchezzaMassimaPovero)}."
                           + (regole ? $" Aiutare e i favori rendono {QuotaDetta(p.QuotaAiutoPovero)}." : "");
                case TipoQuartiere.Benestante:
                    return $"Ricchezza {Da(p.RicchezzaMinimaBenestante, p.RicchezzaMassimaBenestante)}, coesione {Da(p.CoesioneMinimaBenestante, p.CoesioneMassimaBenestante)}."
                           + (regole ? $" Aiutare e i favori rendono {QuotaDetta(p.QuotaAiutoBenestante)}; bancarella e bottega costano {Crediti(p.CostoPiccolaAttivitaBenestante)}." : "");
                case TipoQuartiere.MoltoUnito:
                    return $"Coesione {Da(p.CoesioneMinimaUnito, p.CoesioneMassimaUnito)}."
                           + (regole ? $" Assemblee e feste rendono {QuotaDetta(p.QuotaRiunioniUnito)}; intimidire lascia {QuotaDetta(p.QuotaRancoreUnito)} di rancore." : "");
                case TipoQuartiere.Diviso:
                    return $"Coesione {Da(p.CoesioneMinimaDiviso, p.CoesioneMassimaDiviso)}, {Percento(p.QuotaConoscenzeTolteDiviso)} delle conoscenze tra isolati in meno."
                           + (regole ? $" La voce che arriva da un altro isolato conta il {Percento(p.QuotaVoceTraIsolati)}." : "");
                case TipoQuartiere.InCrisi:
                    return $"Ricchezza {Da(p.RicchezzaMinimaCrisi, p.RicchezzaMassimaCrisi)}, macerie in un isolato e un negozio chiuso (si riapre con «Riparare»)."
                           + (regole ? $" Una situazione ogni {Da(p.IntervalloEventiMinimoCrisi, p.IntervalloEventiMassimoCrisi)} settimane; dove ripari o costruisci, per {p.SettimaneMeritoCrisi} settimane il merito positivo conta {VolteQuota(p.QuotaMeritoCrisi)}." : "");
                case TipoQuartiere.ACaso: return "Lo decide il seme: uno dei sei.";
                default: return "Come sempre: nessuna regola sua.";
            }
        }

        /// <summary>"1/4 in più", "1/4 in meno", altrimenti la percentuale.</summary>
        private static string QuotaDetta(double q) =>
            q == 1.25 ? "1/4 in più" : q == 0.75 ? "1/4 in meno" : q > 1 ? $"il {Percento(q - 1)} in più" : $"il {Percento(1 - q)} in meno";

        private static string VolteQuota(double q) => q == 2 ? "il doppio" : $"{Numero(q)} volte";

        /// <summary>Nel pannello "Il quartiere", prima dell'obiettivo: "Quartiere povero. Aiutare e i favori rendono 1/4 in più."</summary>
        public static string RigaQuartiere(Partita p) =>
            $"Quartiere {NomeQuartiere(p.TipoDiQuartiere).ToLowerInvariant()}. {RegolaQuartiere(p.TipoDiQuartiere, p.Parametri)}";

        /// <summary>Nella guida, "Le basi".</summary>
        public static List<string> GuidaQuartieri(ParametriSimulazione p)
        {
            var righe = new List<string>
            {
                "Il quartiere si sceglie nel menu. Con lo stesso seme mappa, persone e conoscenze sono le stesse; cambiano solo i valori e la regola del quartiere:"
            };
            foreach (TipoQuartiere tipo in new[] { TipoQuartiere.Misto, TipoQuartiere.Povero, TipoQuartiere.Benestante, TipoQuartiere.MoltoUnito, TipoQuartiere.Diviso, TipoQuartiere.InCrisi })
                righe.Add($"{NomeQuartiere(tipo)}: {RegolaQuartiere(tipo, p)}");
            return righe;
        }
    }
}
