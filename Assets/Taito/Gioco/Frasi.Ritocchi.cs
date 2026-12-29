using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Ritocchi dell'interfaccia (T48): aspetto dell'isolato, pannello di destra, barra delle azioni a sole icone.
    public static partial class Frasi
    {
        // ---------------------------------------------------------------- aspetto dell'isolato

        /// <summary>
        /// La riga "Aspetto" della scheda dell'isolato: com'e', con la qualita' e la soglia, e che cosa la cambierebbe
        /// (solo le regole accese, con i numeri dei parametri).
        /// </summary>
        public static string AspettoDellIsolato(Partita p, int id)
        {
            ParametriSimulazione par = p.Parametri;
            Isolato b = p.Quartiere.Isolati[id];
            int q = QualitaIntera(b.Qualita);
            var alzano = new List<string>();
            if (par.ParcoPossibile) alzano.Add($"un parco (ambiente +{Numero(par.AmbienteParco)}, +{Numero(par.AmbienteParcoVicino)} accanto)");
            if (ElencoAzioni.Accesa(par, TipoAzione.IlluminareERipulire)) alzano.Add($"«{NomeAzione(TipoAzione.IlluminareERipulire)}» (ambiente +{Numero(par.AmbienteIlluminare)})");
            if (MenuDelLotto.ConLotti(par)) alzano.Add($"un ambulatorio o una clinica (salute +{Numero(par.SaluteAmbulatorio)} o +{Numero(par.SaluteClinica)})");
            var abbassano = new List<string>();
            if (par.PizzoImpoverisce) abbassano.Add("il pizzo");
            if (par.AttivitaPossibili) abbassano.Add($"un'officina (ambiente −{Numero(par.AmbienteOfficina)})");
            if (par.DemolireConMacerie) abbassano.Add("le macerie");
            string su = alzano.Count > 0 ? $" La alzano {Elenco(alzano)}." : "";
            string giu = abbassano.Count > 0 ? $" La abbassano {Elenco(abbassano)}." : "";
            int sotto = AspettoIsolato.SogliaTrascuratoDi(p.TipoDiQuartiere), da = AspettoIsolato.SogliaCuratoDi(p.TipoDiQuartiere); // T62
            switch (AspettoIsolato.Di(b.Qualita, par.QualitaEMerito, p.TipoDiQuartiere))
            {
                case StatoAspetto.Trascurato:
                    return $"trascurato: qualità {q}, sotto {sotto}. Si vede dai sacchi e dall'erba sul marciapiede.{su}";
                case StatoAspetto.Curato:
                    return $"curato: qualità {q}, da {da} in su. Si vede dalle aiuole con i cespugli fioriti sul marciapiede.{giu}";
                default:
                    return $"normale: qualità {q} (trascurato sotto {sotto}, curato da {da}).";
            }
        }

        /// <summary>
        /// T49: la riga breve del riquadro della mappa, solo per un isolato trascurato o curato ("Curato: qualità 80");
        /// null se e' normale o la qualita' e' spenta. La spiegazione lunga resta nella scheda e nella legenda.
        /// </summary>
        public static string AspettoBreve(Partita p, int id)
        {
            double qualita = p.Quartiere.Isolati[id].Qualita;
            int q = QualitaIntera(qualita);
            switch (AspettoIsolato.Di(qualita, p.Parametri.QualitaEMerito, p.TipoDiQuartiere))
            {
                case StatoAspetto.Trascurato: return $"Trascurato: qualità {q}";
                case StatoAspetto.Curato: return $"Curato: qualità {q}";
                default: return null;
            }
        }

        private static string Elenco(List<string> voci) =>
            voci.Count == 1 ? voci[0] : string.Join(", ", voci.GetRange(0, voci.Count - 1)) + " e " + voci[voci.Count - 1];

        public static string LegendaTrascurato =>
            $"sacchi e cestino rovesciato sul marciapiede: isolato trascurato (qualità sotto {AspettoIsolato.SogliaTrascurato}; sotto {AspettoIsolato.SogliaTrascuratoPovero} nel quartiere povero e in quello in crisi)";

        public static string LegendaCurato =>
            $"aiuole con cespugli fioriti sul marciapiede: isolato curato (qualità da {AspettoIsolato.SogliaCurato}; da {AspettoIsolato.SogliaCuratoBenestante} nel benestante)";
    }
}
