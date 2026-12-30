using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un rivale vivo (docs/PASSO_RIVALE_VIVO.md): le frasi del piano, del temperamento e delle voci doppie.</summary>
    public static partial class Frasi
    {
        /// <summary>1b: il temperamento in una riga, per il pannello del rivale quando e' noto.</summary>
        public static string Temperamento(Temperamento t)
        {
            switch (t)
            {
                case Simulazione.Temperamento.Prudente: return "Temperamento: prudente. Difende, cambia piano tardi, mantiene la parola.";
                case Simulazione.Temperamento.Impulsivo: return "Temperamento: impulsivo. Attacca presto, cambia spesso, tradisce volentieri.";
                case Simulazione.Temperamento.Calcolatore: return "Temperamento: calcolatore. Aspetta il momento, colpisce dove sei debole, tradisce solo se conviene.";
                default: return null;
            }
        }

        /// <summary>1b: prima della meta' della partita il temperamento non si sa.</summary>
        public static string TemperamentoIgnoto(Partita p) =>
            $"Temperamento: non lo sai ancora. Lo scopri dalla settimana {p.SettimanaDiMeta + 1}.";

        /// <summary>Le righe della guida sul rivale vivo, solo per le regole accese.</summary>
        public static List<string> GuidaRivaleVivo(ParametriSimulazione p, bool senzaScadenza = false)
        {
            var righe = new List<string>();
            if (p.PianoDelRivale)
                righe.Add($"Il rivale ha un piano: prendere un isolato di nessuno, toglierti uno dei tuoi o difendere uno suo in bilico. Sceglie dove gli manca meno gente, dove lo difendi meno e dove guadagna di più. Ogni {p.SettimaneControlloPiano} settimane guarda se la gente che gli manca è calata: se no, lascia quell'isolato per {p.SettimaneIsolatoLasciato} settimane e porta altrove gli uomini.");
            if (p.VociDoppie)
                righe.Add("La voce sul rivale nomina due isolati possibili, in ordine di numero: uno è quello vero, l'altro è il secondo che gli conviene. Se ne nomina uno solo, è sicuro.");
            if (p.Temperamento)
                righe.Add("Il rivale ha un temperamento: prudente, impulsivo o calcolatore. Cambia quanto rischia, quanto aspetta prima di cambiare piano e quanto mantiene la parola, non i suoi crediti né i suoi uomini. Lo scopri dopo la " + (senzaScadenza ? $"settimana {p.MetaSenzaScadenza}." : "metà della partita."));
            if (p.RivaleUsaICrediti)
                righe.Add($"Il rivale tiene da parte stipendi e spese di {p.SettimaneCreditiDaTenere} settimane e usa il resto: la banda recluta uomini, l'attivista fa feste e aiuta chi esita.");
            return righe;
        }
    }
}
