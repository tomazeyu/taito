using UnityEngine;
using UnityEngine.InputSystem;

namespace Taito.Gioco
{
    /// <summary>
    /// T33: il passaggio tra finestra e tutto schermo nel gioco compilato: la voce del menu, il pulsante nella barra,
    /// F11 e Alt+Invio (lo fa Unity, allowFullscreenSwitch) restano d'accordo perche' tutti leggono Screen.fullScreen.
    /// Tutto schermo senza bordi alla risoluzione del monitor; la finestra torna alla dimensione di prima.
    /// Nell'Editor non fa niente. Non tocca la partita, l'orologio ne' l'azione in mano.
    /// </summary>
    public sealed class Schermo
    {
        private readonly ModoSchermo _modo = new ModoSchermo(new PreferenzeDelGioco());
        private bool _ultimo;
        private bool _cambioNostro;

        /// <summary>Solo nel gioco compilato: nell'Editor la finestra e' quella di Unity.</summary>
        public static bool Attivo => !Application.isEditor;

        /// <summary>Com'e' adesso (nell'Editor, la preferenza ricordata).</summary>
        public bool TuttoSchermo => Attivo ? Screen.fullScreen : _modo.TuttoSchermo;

        /// <summary>
        /// All'avvio: la scelta ricordata (al primo avvio tutto schermo), a meno che la riga di comando dica gia' come
        /// aprire la finestra (-screen-fullscreen, -popupwindow, -window-mode: le usano le prove).
        /// </summary>
        public void AllAvvio(string[] argomenti)
        {
            if (!Attivo) return;
            _ultimo = Screen.fullScreen;
            if (!_ultimo) RicordaFinestra();
            if (ArgomentiDiAvvio.ModoSchermoDato(argomenti)) return;
            if (_modo.TuttoSchermo != Screen.fullScreen) Imposta(_modo.TuttoSchermo);
        }

        public void Cambia() => Imposta(!TuttoSchermo);

        public void Imposta(bool tuttoSchermo)
        {
            if (!Attivo) return;
            _modo.Ricorda(tuttoSchermo);
            _cambioNostro = true;
            if (tuttoSchermo)
            {
                if (!Screen.fullScreen) RicordaFinestra();
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            }
            else
            {
                (int larghezza, int altezza) = _modo.Finestra;
                Screen.SetResolution(larghezza, altezza, FullScreenMode.Windowed);
            }
        }

        /// <summary>Ogni fotogramma, in ogni fase: F11, e il cambio fatto con Alt+Invio da ricordare.</summary>
        public void OgniFotogramma()
        {
            if (!Attivo) return;
            Keyboard tastiera = Keyboard.current;
            if (tastiera != null && tastiera.f11Key.wasPressedThisFrame) Cambia();

            bool ora = Screen.fullScreen;
            if (ora != _ultimo)
            {
                _ultimo = ora;
                if (!_cambioNostro)
                {
                    // Alt+Invio: si ricorda come gli altri modi; tornando in finestra, la dimensione di prima.
                    _modo.Ricorda(ora);
                    if (!ora)
                    {
                        (int larghezza, int altezza) = _modo.Finestra;
                        Screen.SetResolution(larghezza, altezza, FullScreenMode.Windowed);
                    }
                }

                _cambioNostro = false;
                return;
            }

            if (!ora) RicordaFinestra();
        }

        private void RicordaFinestra() =>
            _modo.RicordaFinestra(Screen.width, Screen.height, Display.main.systemWidth, Display.main.systemHeight);

        private sealed class PreferenzeDelGioco : IPreferenze
        {
            public int Leggi(string chiave, int predefinito) => PlayerPrefs.GetInt(chiave, predefinito);

            public void Scrivi(string chiave, int valore)
            {
                PlayerPrefs.SetInt(chiave, valore);
                PlayerPrefs.Save();
            }
        }
    }
}
