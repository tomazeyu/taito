using System;

namespace Taito.Gioco
{
    /// <summary>Dove si ricordano le preferenze (nel gioco PlayerPrefs; nei test un dizionario).</summary>
    public interface IPreferenze
    {
        int Leggi(string chiave, int predefinito);

        void Scrivi(string chiave, int valore);
    }

    /// <summary>
    /// T33: tutto schermo o finestra, la parte che non dipende da Unity (si prova con i test). La scelta resta tra un
    /// avvio e l'altro; al primo avvio, tutto schermo. Si ricorda anche la dimensione della finestra, per tornarci.
    /// </summary>
    public sealed class ModoSchermo
    {
        public const string ChiaveTuttoSchermo = "Taito.TuttoSchermo";
        public const string ChiaveLarghezza = "Taito.FinestraLarghezza";
        public const string ChiaveAltezza = "Taito.FinestraAltezza";

        /// <summary>La finestra la prima volta, prima che il giocatore la ridimensioni.</summary>
        public const int LarghezzaIniziale = 1280, AltezzaIniziale = 720;

        /// <summary>Sotto questa misura la finestra non si ricorda: e' una finestra di passaggio, non una scelta.</summary>
        public const int LatoMinimoRicordato = 320;

        private readonly IPreferenze _preferenze;

        public ModoSchermo(IPreferenze preferenze) => _preferenze = preferenze ?? throw new ArgumentNullException(nameof(preferenze));

        /// <summary>La scelta ricordata; vero al primo avvio.</summary>
        public bool TuttoSchermo => _preferenze.Leggi(ChiaveTuttoSchermo, 1) == 1;

        public void Ricorda(bool tuttoSchermo)
        {
            if (tuttoSchermo != TuttoSchermo) _preferenze.Scrivi(ChiaveTuttoSchermo, tuttoSchermo ? 1 : 0);
        }

        /// <summary>La dimensione della finestra a cui tornare.</summary>
        public (int Larghezza, int Altezza) Finestra =>
            (_preferenze.Leggi(ChiaveLarghezza, LarghezzaIniziale), _preferenze.Leggi(ChiaveAltezza, AltezzaIniziale));

        /// <summary>
        /// La finestra com'e' adesso (solo quando non e' tutto schermo). Non si ricorda una finestra grande come tutto il
        /// monitor: e' il passaggio al tutto schermo, non una finestra scelta.
        /// </summary>
        public void RicordaFinestra(int larghezza, int altezza, int larghezzaMonitor, int altezzaMonitor)
        {
            if (larghezza < LatoMinimoRicordato || altezza < LatoMinimoRicordato) return;
            if (larghezza >= larghezzaMonitor && altezza >= altezzaMonitor) return;
            if ((larghezza, altezza) == Finestra) return;
            _preferenze.Scrivi(ChiaveLarghezza, larghezza);
            _preferenze.Scrivi(ChiaveAltezza, altezza);
        }

        /// <summary>
        /// Il pannello dell'interfaccia (riferimento 1920 x 1080): segue l'altezza (1) da 16:9 in su, la larghezza (0)
        /// sotto il 16:9. Cosi' il pannello e' sempre largo almeno 1920 unita' e alto almeno 1080: ci sta tutto.
        /// </summary>
        public static float Adattamento(int larghezza, int altezza) => (long)larghezza * 9 < (long)altezza * 16 ? 0f : 1f;
    }
}
