using UnityEngine;
using UnityEngine.InputSystem;

namespace Taito.Gioco
{
    /// <summary>
    /// Telecamera ortografica dall'alto di sbieco: ruota a scatti di 90 gradi, zoom continuo,
    /// spostamento con il tasto destro o con WASD e frecce, limitato ai bordi della mappa.
    /// Come un plastico sul tavolo: si gira il plastico, ci si avvicina, si fa scorrere.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class Telecamera : MonoBehaviour
    {
        /// <summary>Inclinazione sull'orizzonte: vista dimetrica dei giochi.</summary>
        public const float Inclinazione = 30f;

        public const float RotazioneIniziale = 45f;
        public const float DurataRotazione = 0.35f;

        /// <summary>
        /// Dimensione ortografica: meta' dell'altezza inquadrata, in unita' di mondo. 11,5 (T22): a 16:9 tutti gli
        /// isolati e la strada intorno stanno tra i due pannelli (la diagonale della mappa e' 24,75).
        /// </summary>
        public const float ZoomIniziale = 11.5f;

        public const float ZoomMinimo = 4f;
        public const float ZoomMassimo = 14f;

        /// <summary>Ogni scatto della rotella, o del tasto + e -, moltiplica o divide la dimensione per questo.</summary>
        public const float PassoZoom = 1.15f;

        /// <summary>Quanto in fretta lo zoom raggiunge quello voluto: piu' alto, piu' secco.</summary>
        public const float RapiditaZoom = 12f;

        /// <summary>WASD e frecce: frazione dell'altezza dello schermo percorsa in un secondo.</summary>
        public const float SpostamentoPerSecondo = 0.5f;

        /// <summary>Il ritorno alla vista iniziale con Home.</summary>
        public const float RapiditaRitorno = 10f;

        private const float Distanza = 40f;

        /// <summary>
        /// La luce gira con la telecamera (T22): rispetto a chi guarda arriva sempre dallo stesso lato, cosi' i colori
        /// delle persone sono gli stessi in tutte e 4 le viste. Inclinazione e scarto della vista iniziale (luce a 20
        /// gradi con la telecamera a 45).
        /// </summary>
        public const float InclinazioneLuce = 50f;
        public const float ScartoLuce = 20f - RotazioneIniziale;

        private Light _luce;

        private Camera _camera;
        private Vector3 _fuoco;
        private Vector3? _ritorno;
        private float _imbardata, _imbardataDa, _imbardataA, _tempoRotazione;
        private float _zoom, _zoomVoluto;
        private float _rotellaInSospeso;

        /// <summary>Mezzo lato della mappa: il punto inquadrato non esce dai bordi.</summary>
        public float MezzaMappa { get; set; } = 7.5f;

        /// <summary>Falso nel menu, cosi' i tasti servono ai campi di testo.</summary>
        public bool Comandi { get; set; }

        /// <summary>T48: vero se il punto dello schermo sta sopra l'interfaccia: li' la rotella fa scorrere, non zoom.</summary>
        public System.Func<Vector2, bool> SopraInterfaccia { get; set; }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            foreach (Light luce in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (luce.type == LightType.Directional) _luce = luce;
            VistaIniziale(true);
        }

        private void OnEnable()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput += Carattere;
        }

        private void OnDisable()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput -= Carattere;
        }

        /// <summary>Centro della mappa, rotazione di partenza, zoom 9.</summary>
        public void VistaIniziale(bool subito = false)
        {
            float voluta = RotazioneIniziale + 360f * Mathf.Round((_imbardata - RotazioneIniziale) / 360f);
            _zoomVoluto = ZoomIniziale;
            if (subito)
            {
                _fuoco = Vector3.zero;
                _ritorno = null;
                _imbardata = _imbardataDa = _imbardataA = RotazioneIniziale;
                _tempoRotazione = DurataRotazione;
                _zoom = ZoomIniziale;
            }
            else
            {
                _ritorno = Vector3.zero;
                Ruota(voluta - _imbardataA);
            }

            Posiziona();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Comandi) Comanda(dt);

            // Rotazione: da un angolo all'altro con partenza e arrivo morbidi.
            _tempoRotazione = Mathf.Min(_tempoRotazione + dt, DurataRotazione);
            _imbardata = Mathf.Lerp(_imbardataDa, _imbardataA, Mathf.SmoothStep(0f, 1f, _tempoRotazione / DurataRotazione));

            _zoom = Mathf.Lerp(_zoom, _zoomVoluto, 1f - Mathf.Exp(-RapiditaZoom * dt));

            if (_ritorno.HasValue)
            {
                _fuoco = Vector3.Lerp(_fuoco, _ritorno.Value, 1f - Mathf.Exp(-RapiditaRitorno * dt));
                if ((_fuoco - _ritorno.Value).sqrMagnitude < 1e-4f)
                {
                    _fuoco = _ritorno.Value;
                    _ritorno = null;
                }
            }

            Posiziona();
        }

        private void Comanda(float dt)
        {
            Keyboard tastiera = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (tastiera != null)
            {
                if (tastiera.qKey.wasPressedThisFrame) Ruota(-90f);
                if (tastiera.eKey.wasPressedThisFrame) Ruota(90f);
                if (tastiera.homeKey.wasPressedThisFrame) VistaIniziale();

                float x = Asse(tastiera.dKey, tastiera.rightArrowKey) - Asse(tastiera.aKey, tastiera.leftArrowKey);
                float y = Asse(tastiera.wKey, tastiera.upArrowKey) - Asse(tastiera.sKey, tastiera.downArrowKey);
                if (x != 0f || y != 0f)
                {
                    // In pixel dello schermo alto 2 * zoom: stessa velocita' a schermo in tutte le direzioni.
                    Vector2 schermo = new Vector2(x, y).normalized * (SpostamentoPerSecondo * 2f * _zoom * dt);
                    Sposta(schermo);
                }
            }

            if (mouse != null)
            {
                float rotella = mouse.scroll.ReadValue().y;
                if (rotella != 0f && !(SopraInterfaccia?.Invoke(mouse.position.ReadValue()) ?? false)) Zoom(rotella > 0f ? -1 : 1);

                if (mouse.rightButton.isPressed)
                {
                    // Il terreno segue il mouse: un pixel di trascinamento sposta di un pixel.
                    Vector2 pixel = mouse.delta.ReadValue();
                    float unitaPerPixel = 2f * _zoom / Mathf.Max(1, Screen.height);
                    Sposta(-pixel * unitaPerPixel);
                }
            }

            if (_rotellaInSospeso != 0f)
            {
                Zoom((int)_rotellaInSospeso);
                _rotellaInSospeso = 0f;
            }
        }

        /// <summary>I tasti + e - arrivano come caratteri: cosi' funzionano con ogni tastiera, anche quella italiana.</summary>
        private void Carattere(char c)
        {
            if (!Comandi) return;
            if (c == '+') _rotellaInSospeso -= 1f;
            else if (c == '-') _rotellaInSospeso += 1f;
        }

        /// <param name="verso">-1 avvicina, +1 allontana.</param>
        private void Zoom(int verso)
        {
            if (verso == 0) return;
            _zoomVoluto = Mathf.Clamp(_zoomVoluto * Mathf.Pow(PassoZoom, verso), ZoomMinimo, ZoomMassimo);
        }

        private void Ruota(float gradi)
        {
            _imbardataDa = _imbardata;
            _imbardataA += gradi;
            _tempoRotazione = 0f;
        }

        /// <summary>Sposta il punto inquadrato di un tratto misurato a schermo, in unita' di mondo.</summary>
        private void Sposta(Vector2 schermo)
        {
            _ritorno = null;
            Quaternion piano = Quaternion.Euler(0f, _imbardata, 0f);
            Vector3 destra = piano * Vector3.right;
            Vector3 avanti = piano * Vector3.forward;

            // Sul terreno, un tratto verticale dello schermo e' piu' lungo: lo schermo lo vede di sbieco.
            _fuoco += destra * schermo.x + avanti * (schermo.y / Mathf.Sin(Inclinazione * Mathf.Deg2Rad));
            _fuoco.x = Mathf.Clamp(_fuoco.x, -MezzaMappa, MezzaMappa);
            _fuoco.z = Mathf.Clamp(_fuoco.z, -MezzaMappa, MezzaMappa);
        }

        private void Posiziona()
        {
            Quaternion rotazione = Quaternion.Euler(Inclinazione, _imbardata, 0f);
            transform.SetPositionAndRotation(_fuoco - rotazione * Vector3.forward * Distanza, rotazione);
            if (_camera != null) _camera.orthographicSize = _zoom;
            if (_luce != null) _luce.transform.rotation = Quaternion.Euler(InclinazioneLuce, _imbardata + ScartoLuce, 0f);
        }

        private static float Asse(UnityEngine.InputSystem.Controls.KeyControl a, UnityEngine.InputSystem.Controls.KeyControl b) =>
            a.isPressed || b.isPressed ? 1f : 0f;
    }
}
