using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Che cosa ha scelto il giocatore sulla mappa: un abitante o un isolato. Clic sinistro per scegliere,
    /// Esc o un clic nel vuoto per togliere. I clic sull'interfaccia non arrivano alla mappa.
    /// Funziona anche durante un evento: si leggono i dati, le azioni restano spente (lo dice PuoFare).
    /// </summary>
    [RequireComponent(typeof(Avvio), typeof(Mappa))]
    public sealed class Selezione : MonoBehaviour
    {
        private Avvio _avvio;
        private Mappa _mappa;
        private UIDocument _documento;
        private Camera _camera;

        public int? Abitante { get; private set; }
        public int? Isolato { get; private set; }

        /// <summary>Cresce a ogni cambio di selezione.</summary>
        public int Versione { get; private set; }

        private void Awake()
        {
            _avvio = GetComponent<Avvio>();
            _mappa = GetComponent<Mappa>();
            _documento = GetComponent<UIDocument>();
        }

        public void SelezionaAbitante(int id) => Cambia(id, null);

        public void SelezionaIsolato(int id) => Cambia(null, id);

        public void Togli() => Cambia(null, null);

        private void Cambia(int? abitante, int? isolato)
        {
            if (Abitante == abitante && Isolato == isolato) return;
            Abitante = abitante;
            Isolato = isolato;
            Versione++;
            _mappa.Seleziona(abitante, isolato);
        }

        private void Update()
        {
            if (_avvio.Fase == FaseGioco.Menu)
            {
                if (Abitante.HasValue || Isolato.HasValue) Togli();
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Togli();

            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            Vector2 punto = mouse.position.ReadValue();
            if (SopraLInterfaccia(punto)) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Ray raggio = _camera.ScreenPointToRay(punto);
            if (Physics.Raycast(raggio, out RaycastHit colpo, 500f) && _mappa.Trova(colpo.collider, out bool eAbitante, out int id))
            {
                if (eAbitante) SelezionaAbitante(id);
                else SelezionaIsolato(id);
            }
            else
            {
                Togli();
            }
        }

        /// <summary>Vero se sotto il puntatore c'e' un elemento dell'interfaccia che riceve i clic.</summary>
        private bool SopraLInterfaccia(Vector2 schermo)
        {
            IPanel pannello = _documento != null ? _documento.rootVisualElement?.panel : null;
            if (pannello == null) return false;

            Vector2 punto = RuntimePanelUtils.ScreenToPanel(pannello, new Vector2(schermo.x, Screen.height - schermo.y));
            VisualElement sotto = pannello.Pick(punto);
            return sotto != null && sotto != pannello.visualTree;
        }
    }
}
