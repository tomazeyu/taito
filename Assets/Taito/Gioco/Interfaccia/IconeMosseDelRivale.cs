using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// T58: sopra l'anello arancio di una mossa del rivale, l'icona della mossa (la stessa della barra in basso), finche'
    /// l'anello resta acceso; svanisce con lui. Piu' mosse nello stesso isolato: icone una accanto all'altra. Solo grafica.
    /// [inventata per il gioco]
    /// </summary>
    public sealed class IconeMosseDelRivale
    {
        private const float Passo = 30f;

        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly List<(Vector3 Centro, TipoAzione Tipo, float Punto)> _segni = new List<(Vector3, TipoAzione, float)>();
        private readonly List<(TipoAzione Tipo, VisualElement Elemento)> _icone = new List<(TipoAzione, VisualElement)>();
        private readonly Dictionary<Vector3, int> _perIsolato = new Dictionary<Vector3, int>();

        public IconeMosseDelRivale(VisualElement strato, Mappa mappa)
        {
            _strato = strato;
            _mappa = mappa;
        }

        /// <summary>Quante icone si vedono adesso (per i test).</summary>
        public int Accese { get; private set; }

        public void Aggiorna(Camera camera, IPanel pannello)
        {
            _mappa.SegniDelleMosse(_segni);
            _perIsolato.Clear();
            Accese = 0;
            for (int i = 0; i < _segni.Count; i++)
            {
                (Vector3 centro, TipoAzione tipo, float punto) = _segni[i];
                VisualElement icona = Icona(i, tipo);
                if (camera == null || pannello == null)
                {
                    icona.style.display = DisplayStyle.None;
                    continue;
                }

                _perIsolato.TryGetValue(centro, out int gia);
                _perIsolato[centro] = gia + 1;
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, centro, camera);
                icona.style.display = DisplayStyle.Flex;
                icona.style.left = p.x + gia * Passo;
                icona.style.top = p.y;
                icona.style.opacity = punto < 0.6f ? 1f : Mathf.Clamp01((1f - punto) / 0.4f);
                Accese++;
            }

            for (int i = _segni.Count; i < _icone.Count; i++) _icone[i].Elemento.style.display = DisplayStyle.None;
        }

        private VisualElement Icona(int i, TipoAzione tipo)
        {
            if (i < _icone.Count && _icone[i].Tipo == tipo) return _icone[i].Elemento;
            var fondo = new VisualElement { pickingMode = PickingMode.Ignore };
            fondo.AddToClassList("icona-mossa-rivale");
            fondo.style.position = Position.Absolute;
            fondo.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            fondo.Add(new Icona(tipo));
            if (i < _icone.Count)
            {
                _icone[i].Elemento.RemoveFromHierarchy();
                _icone[i] = (tipo, fondo);
            }
            else _icone.Add((tipo, fondo));

            _strato.Add(fondo);
            return fondo;
        }

        public void Svuota()
        {
            foreach ((TipoAzione _, VisualElement e) in _icone) e.RemoveFromHierarchy();
            _icone.Clear();
        }
    }
}
