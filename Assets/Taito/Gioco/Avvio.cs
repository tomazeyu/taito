using System;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Taito.Gioco
{
    public enum FaseGioco
    {
        Menu,
        InPartita,
        Fine
    }

    /// <summary>
    /// Il filo del gioco: menu di partenza, partita, fine e di nuovo menu.
    /// Chiede scatti e scelte al nucleo; non cambia le regole.
    /// </summary>
    [RequireComponent(typeof(Mappa))]
    public sealed class Avvio : MonoBehaviour
    {
        public static readonly int[] Durate = { 26, 39, 52, 78 };

        /// <summary>Difficolta': mezze giornate del rivale a settimana (Facile, Normale, Difficile).</summary>
        public static readonly int[] TempiDelRivale = { 8, 10, 12 };

        [SerializeField] private Material _bloccoMateriale;
        [SerializeField] private Material _pedinaMateriale;

        private Mappa _mappa;
        private Telecamera _telecamera;

        public FaseGioco Fase { get; private set; } = FaseGioco.Menu;

        public Partita Partita { get; private set; }

        public Orologio Orologio { get; private set; }

        // Scelte del menu: restano per la partita dopo, cosi' lo stesso seme si rigioca subito.
        public TipoRivale Rivale { get; set; } = TipoRivale.ACaso;
        public int Durata { get; set; } = 52;
        public int TempoRivale { get; set; } = 10;
        public int Seme { get; set; }

        private void Awake()
        {
            _mappa = GetComponent<Mappa>();
            _telecamera = FindFirstObjectByType<Telecamera>();
            Seme = (int)(DateTime.Now.Ticks % 1000000);
        }

        public void Inizia()
        {
            // "A caso" lo risolve il nucleo con il seme: lo stesso seme da' sempre lo stesso rivale.
            Partita = new Partita(new ImpostazioniPartita(Seme, Rivale, Durata, TempoRivale));
            Orologio = new Orologio(new PartitaInCorso(Partita));
            _mappa.Costruisci(Partita, _bloccoMateriale, _pedinaMateriale);
            if (_telecamera != null)
            {
                _telecamera.MezzaMappa = Mappa.MezzaMappa;
                _telecamera.VistaIniziale(true);
                _telecamera.Comandi = true;
            }

            Fase = FaseGioco.InPartita;
        }

        /// <summary>La scelta per l'evento in attesa. Restituisce il rifiuto del nucleo, se c'e'.</summary>
        public EsitoAzione Scegli(SceltaEvento scelta)
        {
            EsitoAzione esito = Partita.Scegli(scelta);
            Orologio.DopoLaScelta();
            _mappa.Aggiorna(DurataSfumatura());
            return esito;
        }

        public void NuovaPartita()
        {
            _mappa.Svuota();
            Partita = null;
            Orologio = null;
            if (_telecamera != null) _telecamera.Comandi = false;
            Fase = FaseGioco.Menu;
        }

        private void Update()
        {
            if (Fase != FaseGioco.InPartita) return;

            Keyboard tastiera = Keyboard.current;
            if (tastiera != null)
            {
                if (tastiera.spaceKey.wasPressedThisFrame) Orologio.PausaORiprendi();
                if (tastiera.digit1Key.wasPressedThisFrame || tastiera.numpad1Key.wasPressedThisFrame) Orologio.ImpostaVelocita(1);
                if (tastiera.digit2Key.wasPressedThisFrame || tastiera.numpad2Key.wasPressedThisFrame) Orologio.ImpostaVelocita(2);
                if (tastiera.digit3Key.wasPressedThisFrame || tastiera.numpad3Key.wasPressedThisFrame) Orologio.ImpostaVelocita(3);
            }

            if (Orologio.Avanza(Time.deltaTime)) _mappa.Aggiorna(DurataSfumatura());
            _mappa.Cammina = !Orologio.InPausa;

            if (Orologio.Motivo == MotivoPausa.FinePartita) Fase = FaseGioco.Fine;
        }

        private float DurataSfumatura() => Mappa.DurataTransizione / Orologio.Velocita;
    }
}
