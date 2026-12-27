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
                         nameof(ParametriSimulazione.VoceDelParco), nameof(ParametriSimulazione.SiSegueChiConvinceDiPiu)
                     })
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }
    }
}
