using System.Reflection;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Aiuti dei test del gioco.</summary>
    internal static class Prova
    {
        /// <summary>
        /// Le regole di prima del Quartiere vivo: i parametri dati (o quelli di difetto) con le sei regole nuove spente,
        /// per esteso, come <c>Taito.Simulazione.Tests.Prova.RegoleDiPrima</c>. I test di prima restano uguali.
        /// </summary>
        internal static ParametriSimulazione RegoleDiPrima(ParametriSimulazione parametri = null)
        {
            parametri ??= new ParametriSimulazione();
            foreach (string nome in new[]
                     {
                         nameof(ParametriSimulazione.QualitaEMerito), nameof(ParametriSimulazione.PizzoImpoverisce),
                         nameof(ParametriSimulazione.ParcoPossibile), nameof(ParametriSimulazione.ParcoDelRivale),
                         nameof(ParametriSimulazione.VoceDelParco), nameof(ParametriSimulazione.SiSegueChiConvinceDiPiu),
                         nameof(ParametriSimulazione.IncertiPossibili), // fermento 3c: i test di prima guardano i valori veri
                         // Fermento 4: i test di prima vedono solo gli eventi di prima.
                         nameof(ParametriSimulazione.EventiPiuFitti), nameof(ParametriSimulazione.InfluenzaPossibile),
                         nameof(ParametriSimulazione.LottoContesoPossibile), nameof(ParametriSimulazione.NegoziantiPossibile),
                         nameof(ParametriSimulazione.IncendioPossibile), nameof(ParametriSimulazione.BlackoutPossibile),
                         nameof(ParametriSimulazione.PoliziottoPossibile), nameof(ParametriSimulazione.CorromperePossibile),
                         nameof(ParametriSimulazione.ElezioniPossibili), nameof(ParametriSimulazione.StoriePossibili),
                         // Fermento 5: il rivale e gli uomini di prima.
                         nameof(ParametriSimulazione.UominiLegatiAgliIsolati), nameof(ParametriSimulazione.ReazioneForte),
                         nameof(ParametriSimulazione.RivaleUsaLeNovita)
                     })
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }

        /// <summary>
        /// I parametri dati (o quelli di difetto) con le novita' del passo "fermento" spente, come
        /// <c>Taito.Simulazione.Tests.Prova.SenzaFermento</c>: i test scritti prima del passo restano uguali.
        /// </summary>
        internal static ParametriSimulazione SenzaFermento(ParametriSimulazione parametri = null)
        {
            parametri ??= new ParametriSimulazione();
            foreach (string nome in new[]
                     {
                         nameof(ParametriSimulazione.QuotaSuRichiestaSenzaPremio), nameof(ParametriSimulazione.CaselleEPiccoli),
                         nameof(ParametriSimulazione.DemolireConMacerie), nameof(ParametriSimulazione.NegoziIndipendenti),
                         nameof(ParametriSimulazione.AttivitaPossibili), nameof(ParametriSimulazione.LavoraPerTe),
                         nameof(ParametriSimulazione.SupermercatoSoffoca), nameof(ParametriSimulazione.Scioperi),
                         nameof(ParametriSimulazione.Bancarotta), nameof(ParametriSimulazione.CoperturaPossibile),
                         nameof(ParametriSimulazione.PrestitiPossibili),
                         nameof(ParametriSimulazione.CentroSocialePossibile), nameof(ParametriSimulazione.CampoSportivoPossibile),
                         nameof(ParametriSimulazione.MensaPossibile), nameof(ParametriSimulazione.CovoPossibile),
                         nameof(ParametriSimulazione.IlluminarePossibile), nameof(ParametriSimulazione.FestaPossibile),
                         nameof(ParametriSimulazione.VolantiniPossibili), nameof(ParametriSimulazione.CollaboratoriPossibili),
                         nameof(ParametriSimulazione.FarIncontrarePossibile), nameof(ParametriSimulazione.PortareViaUnUomoPossibile),
                         nameof(ParametriSimulazione.CaratteriPossibili), nameof(ParametriSimulazione.IncertiPossibili),
                         nameof(ParametriSimulazione.EventiPiuFitti), nameof(ParametriSimulazione.InfluenzaPossibile),
                         nameof(ParametriSimulazione.LottoContesoPossibile), nameof(ParametriSimulazione.NegoziantiPossibile),
                         nameof(ParametriSimulazione.IncendioPossibile), nameof(ParametriSimulazione.BlackoutPossibile),
                         nameof(ParametriSimulazione.PoliziottoPossibile), nameof(ParametriSimulazione.CorromperePossibile),
                         nameof(ParametriSimulazione.ElezioniPossibili), nameof(ParametriSimulazione.StoriePossibili),
                         // Fermento 5: il rivale e gli uomini di prima.
                         nameof(ParametriSimulazione.UominiLegatiAgliIsolati), nameof(ParametriSimulazione.ReazioneForte),
                         nameof(ParametriSimulazione.RivaleUsaLeNovita),
                         // Rivale vivo, parte 2: le mosse nuove (Sabotare aggiunge un pulsante alla barra).
                         nameof(ParametriSimulazione.Sabotare), nameof(ParametriSimulazione.Rinforzi),
                         nameof(ParametriSimulazione.StrappareDipendenti), nameof(ParametriSimulazione.SindacatoPerTutti),
                         // Parte 3: Ascoltare aggiunge un pulsante alla barra.
                         nameof(ParametriSimulazione.Ascoltare),
                         // Parte 4: trattare (il rivale propone tregue con un evento).
                         nameof(ParametriSimulazione.Trattare),
                         // Parte 5: l'imprenditore (A caso, bancarotta, L'offerta).
                         nameof(ParametriSimulazione.RivaleImprenditore),
                         nameof(ParametriSimulazione.OperaDelQuartiere)
                     })
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }
    }
}
