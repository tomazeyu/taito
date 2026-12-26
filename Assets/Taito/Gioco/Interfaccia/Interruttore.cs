using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Un interruttore della barra in alto ("Pausa ogni settimana", "Animazioni"), T25: una casella con il segno di spunta
    /// e, acceso, il bordo chiaro. Il giallo pieno resta alla velocita' scelta, perche' un interruttore acceso non sembri
    /// un'altra pausa. [inventata per il gioco]
    /// </summary>
    public sealed class Interruttore
    {
        public readonly Button Pulsante;
        private readonly Casella _casella;
        private bool _acceso;

        public Interruttore(string testo, Action clic)
        {
            Pulsante = Elementi.Pulsante("", clic, "velocita", "interruttore");
            _casella = new Casella();
            _casella.AddToClassList("interruttore-casella");
            _casella.pickingMode = PickingMode.Ignore;
            Pulsante.Add(_casella);
            Label nome = Testo(testo, "interruttore-nome");
            nome.pickingMode = PickingMode.Ignore;
            Pulsante.Add(nome);
        }

        public bool Acceso
        {
            get => _acceso;
            set
            {
                if (_acceso == value && Pulsante.ClassListContains("acceso") == value) return;
                _acceso = value;
                Pulsante.EnableInClassList("acceso", value);
                _casella.Acceso = value;
            }
        }

        /// <summary>La casella: vuota se spento, con il segno di spunta se acceso.</summary>
        private sealed class Casella : VisualElement
        {
            private static readonly Color Crema = new Color(0.95f, 0.92f, 0.84f);
            private bool _acceso;

            public Casella() => generateVisualContent += Disegna;

            public bool Acceso
            {
                set
                {
                    _acceso = value;
                    MarkDirtyRepaint();
                }
            }

            private void Disegna(MeshGenerationContext mgc)
            {
                if (!_acceso) return;
                Rect r = contentRect;
                Painter2D p = mgc.painter2D;
                p.strokeColor = Crema;
                p.lineWidth = 2.5f;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(r.xMin + r.width * 0.18f, r.yMin + r.height * 0.52f));
                p.LineTo(new Vector2(r.xMin + r.width * 0.42f, r.yMin + r.height * 0.76f));
                p.LineTo(new Vector2(r.xMin + r.width * 0.84f, r.yMin + r.height * 0.24f));
                p.Stroke();
            }
        }
    }
}
