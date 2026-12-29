namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: la voce «Mappa di legno» del menu, accesa all'inizio e ricordata. Spenta, torna l'aspetto di prima.
    /// Rete di sicurezza temporanea (un ripiego, non la soluzione): quando il legno avra' convinto, l'aspetto di prima si
    /// togliera' dal codice.
    /// </summary>
    public static class MappaDiLegno
    {
        public const string Chiave = "Taito.MappaDiLegno";

        /// <summary>Dove si ricorda la scelta (PlayerPrefs; i test lo sostituiscono).</summary>
        public static System.Func<bool> Leggi = () => UnityEngine.PlayerPrefs.GetInt(Chiave, 1) == 1;

        public static System.Action<bool> Scrivi = accesa =>
        {
            UnityEngine.PlayerPrefs.SetInt(Chiave, accesa ? 1 : 0);
            UnityEngine.PlayerPrefs.Save();
        };

        private static bool? _accesa;

        public static bool Accesa
        {
            get => _accesa ??= Leggi();
            set
            {
                _accesa = value;
                Scrivi(value);
            }
        }

        /// <summary>Per i test: rilegge la scelta alla prossima domanda.</summary>
        public static void Dimentica() => _accesa = null;
    }
}
