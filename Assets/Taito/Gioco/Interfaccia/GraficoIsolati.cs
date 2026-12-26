using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Fine partita (T27): gli isolati tenuti da te e dal rivale settimana per settimana, a gradini, con la linea
    /// tratteggiata dell'obiettivo. Un asse solo; le due serie hanno il nome in fondo alla linea, non solo il colore.
    /// </summary>
    public sealed class GraficoIsolati : VisualElement
    {
        private const float Sinistra = 22f, Destra = 96f, Sopra = 10f, Sotto = 20f;

        private readonly List<IsolatiDellaSettimana> _settimane = new List<IsolatiDellaSettimana>();
        private int _obiettivo, _massimo;
        private Color _colorTu, _colorLui;

        public GraficoIsolati()
        {
            AddToClassList("grafico-isolati");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
            RegisterCallback<GeometryChangedEvent>(_ => Etichette());
        }

        public void Mostra(IReadOnlyList<IsolatiDellaSettimana> settimane, int obiettivo, string nomeTu, string nomeLui,
            Color colorTu, Color colorLui)
        {
            _settimane.Clear();
            _settimane.AddRange(settimane);
            _obiettivo = obiettivo;
            _colorTu = colorTu;
            _colorLui = colorLui;
            _massimo = obiettivo + 1;
            foreach (IsolatiDellaSettimana s in settimane) _massimo = Mathf.Max(_massimo, Mathf.Max(s.Tuoi, s.DelRivale));
            _nomi = (nomeTu, nomeLui);
            Etichette();
            MarkDirtyRepaint();
        }

        private (string Tu, string Lui) _nomi;

        private Rect Area()
        {
            Rect r = contentRect;
            return new Rect(r.x + Sinistra, r.y + Sopra, Mathf.Max(1, r.width - Sinistra - Destra), Mathf.Max(1, r.height - Sopra - Sotto));
        }

        private float X(Rect a, int settimana)
        {
            int prima = _settimane[0].Settimana, ultima = _settimane[_settimane.Count - 1].Settimana;
            return a.x + (ultima == prima ? 0 : a.width * (settimana - prima) / (ultima - prima));
        }

        private float Y(Rect a, float valore) => a.yMax - a.height * valore / _massimo;

        private void Disegna(MeshGenerationContext contesto)
        {
            if (_settimane.Count == 0 || contentRect.width <= 0) return;
            Rect a = Area();
            Painter2D p = contesto.painter2D;

            // Asse e base, recessivi.
            p.strokeColor = new Color(1, 1, 1, 0.25f);
            p.lineWidth = 1f;
            p.BeginPath();
            p.MoveTo(new Vector2(a.x, a.y));
            p.LineTo(new Vector2(a.x, a.yMax));
            p.LineTo(new Vector2(a.xMax, a.yMax));
            p.Stroke();

            // Obiettivo: tratteggio giallo.
            p.strokeColor = new Color(0.98f, 0.8f, 0.08f, 0.8f);
            float yo = Y(a, _obiettivo);
            for (float x = a.x; x < a.xMax; x += 8f)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x, yo));
                p.LineTo(new Vector2(Mathf.Min(x + 4f, a.xMax), yo));
                p.Stroke();
            }

            Gradini(p, a, false, _colorLui, -0.75f);
            Gradini(p, a, true, _colorTu, 0.75f);
        }

        /// <summary>Una serie a gradini; le due linee sono scostate di poco perche' non si coprano quando coincidono.</summary>
        private void Gradini(Painter2D p, Rect a, bool tu, Color colore, float scosta)
        {
            p.strokeColor = colore;
            p.lineWidth = 2f;
            p.lineJoin = LineJoin.Miter;
            p.BeginPath();
            for (int i = 0; i < _settimane.Count; i++)
            {
                IsolatiDellaSettimana s = _settimane[i];
                float y = Y(a, tu ? s.Tuoi : s.DelRivale) + scosta;
                float x = X(a, s.Settimana);
                if (i == 0) p.MoveTo(new Vector2(x, y));
                else
                {
                    IsolatiDellaSettimana prima = _settimane[i - 1];
                    p.LineTo(new Vector2(x, Y(a, tu ? prima.Tuoi : prima.DelRivale) + scosta));
                    p.LineTo(new Vector2(x, y));
                }
            }

            p.Stroke();
        }

        private void Etichette()
        {
            Clear();
            if (_settimane.Count == 0 || float.IsNaN(contentRect.width) || contentRect.width <= 0) return;
            Rect a = Area();
            IsolatiDellaSettimana ultima = _settimane[_settimane.Count - 1];

            Etichetta("0", a.x - 16f, a.yMax - 8f, "grafico-asse");
            Etichetta(_obiettivo.ToString(), a.x - 16f, Y(a, _obiettivo) - 8f, "grafico-obiettivo");
            Etichetta(_settimane[0].Settimana == 0 ? "inizio" : $"settimana {_settimane[0].Settimana}", a.x, a.yMax + 3f, "grafico-asse");
            Etichetta($"settimana {ultima.Settimana}", a.xMax - 62f, a.yMax + 3f, "grafico-asse");

            // Nomi in fondo alle linee; se sono troppo vicini, quello del rivale va sotto.
            float yTu = Y(a, ultima.Tuoi) - 8f, yLui = Y(a, ultima.DelRivale) - 8f;
            if (Mathf.Abs(yTu - yLui) < 15f)
            {
                if (ultima.Tuoi >= ultima.DelRivale) yLui = yTu + 15f;
                else yTu = yLui + 15f;
            }

            Nome($"{_nomi.Tu} {ultima.Tuoi}", a.xMax, yTu, _colorTu);
            Nome($"{_nomi.Lui} {ultima.DelRivale}", a.xMax, yLui, _colorLui);
        }

        /// <summary>Il nome nel colore del testo, con accanto un trattino nel colore della serie.</summary>
        private void Nome(string testo, float x, float y, Color colore)
        {
            var trattino = new VisualElement { pickingMode = PickingMode.Ignore };
            trattino.AddToClassList("grafico-trattino");
            trattino.style.left = x + 4f;
            trattino.style.top = y + 7f;
            trattino.style.backgroundColor = colore;
            Add(trattino);
            Etichetta(testo, x + 16f, y, "grafico-nome");
        }

        private Label Etichetta(string testo, float x, float y, string classe)
        {
            var l = new Label(testo) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("grafico-etichetta");
            l.AddToClassList(classe);
            l.style.left = x;
            l.style.top = y;
            Add(l);
            return l;
        }
    }
}
