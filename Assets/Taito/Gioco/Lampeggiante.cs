using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Il lampeggiante del posto di polizia (C# puro, si puo' testare). T50: spento quando il posto e' corrotto, perche'
    /// non frena la paura di chi l'ha comprato; altrimenti mezzo giro acceso, fisso con le animazioni spente.
    /// </summary>
    public static class Lampeggiante
    {
        public const float Periodo = 1.2f;

        public static bool Acceso(Partita p, bool animazioni, float tempo)
        {
            if (p != null && p.PoliziaCorrottaDa.HasValue) return false;
            if (!animazioni) return true;
            float giro = tempo % Periodo;
            if (giro < 0) giro += Periodo;
            return giro < Periodo / 2f;
        }
    }
}
