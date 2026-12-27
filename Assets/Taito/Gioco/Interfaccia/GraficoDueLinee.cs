using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6c: un grafico piccolo con due serie, tu e il rivale, settimana per settimana, su un asse solo che parte
    /// da zero. Gli eventi grossi sono linee verticali tratteggiate con il loro numero in alto (l'elenco sta sotto i
    /// grafici). Le serie hanno nome e valore di adesso in fondo alla linea: il colore non e' l'unico segno.
    /// </summary>
    public sealed class GraficoDueLinee : VisualElement
    {
        private const float Sinistra = 34f, Destra = 92f, Sopra = 14f, Sotto = 18f;

        private int[] _settimane = new int[0];
        private double[] _tu = new double[0], _lui = new double[0];
        private readonly List<(int Settimana, int Numero)> _segni = new List<(int, int)>();
        private double _massimo = 1;
        private double? _obiettivo;
        private bool _gradini;
        private (string Tu, string Lui) _nomi;
        private Color _colorTu, _colorLui;
        private System.Func<double, string> _valore = v => Mathf.RoundToInt((float)v).ToString();

        public GraficoDueLinee()
        {
            AddToClassList("grafico-due-linee");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
            RegisterCallback<GeometryChangedEvent>(_ => Etichette());
        }

        /// <param name="massimo">Il fondo scala; null: il valore piu' alto, arrotondato.</param>
        /// <param name="gradini">Una serie a gradini (gli isolati), invece di una linea.</param>
        public void Mostra(int[] settimane, double[] tu, double[] lui, IEnumerable<(int Settimana, int Numero)> segni,
            (string Tu, string Lui) nomi, Color colorTu, Color colorLui, double? massimo = null, double? obiettivo = null,
            bool gradini = false, System.Func<double, string> valore = null)
        {
            _settimane = settimane;
            _tu = tu;
            _lui = lui;
            _segni.Clear();
            _segni.AddRange(segni);
            _nomi = nomi;
            _colorTu = colorTu;
            _colorLui = colorLui;
            _obiettivo = obiettivo;
            _gradini = gradini;
            if (valore != null) _valore = valore;
            double alto = 1;
            for (int i = 0; i < tu.Length; i++) alto = System.Math.Max(alto, System.Math.Max(tu[i], lui[i]));
            if (obiettivo.HasValue) alto = System.Math.Max(alto, obiettivo.Value + 1);
            _massimo = massimo ?? Tondo(alto);
            Etichette();
            MarkDirtyRepaint();
        }

        /// <summary>Il fondo scala: 1, 2 o 5 per una potenza di dieci, appena sopra il valore piu' alto.</summary>
        internal static double Tondo(double alto)
        {
            double dieci = System.Math.Pow(10, System.Math.Floor(System.Math.Log10(System.Math.Max(1, alto))));
            foreach (double passo in new[] { 1.0, 2.0, 5.0, 10.0 })
                if (passo * dieci >= alto) return passo * dieci;
            return 10 * dieci;
        }

        private Rect Area()
        {
            Rect r = contentRect;
            return new Rect(r.x + Sinistra, r.y + Sopra, Mathf.Max(1, r.width - Sinistra - Destra), Mathf.Max(1, r.height - Sopra - Sotto));
        }

        private float X(Rect a, int settimana)
        {
            int prima = _settimane[0], ultima = _settimane[_settimane.Length - 1];
            return a.x + (ultima == prima ? 0 : a.width * (settimana - prima) / (ultima - prima));
        }

        private float Y(Rect a, double valore) => a.yMax - a.height * Mathf.Clamp01((float)(valore / _massimo));

        private void Disegna(MeshGenerationContext contesto)
        {
            if (_settimane.Length < 2 || contentRect.width <= 0) return;
            Rect a = Area();
            Painter2D p = contesto.painter2D;
            p.lineJoin = LineJoin.Round;

            p.strokeColor = new Color(1, 1, 1, 0.25f);
            p.lineWidth = 1f;
            p.BeginPath();
            p.MoveTo(new Vector2(a.x, a.y));
            p.LineTo(new Vector2(a.x, a.yMax));
            p.LineTo(new Vector2(a.xMax, a.yMax));
            p.Stroke();

            p.strokeColor = new Color(1, 1, 1, 0.3f);
            foreach ((int settimana, int _) in _segni) Tratteggio(p, new Vector2(X(a, settimana), a.y), new Vector2(X(a, settimana), a.yMax), true);
            if (_obiettivo.HasValue)
            {
                p.strokeColor = new Color(0.98f, 0.8f, 0.08f, 0.8f);
                Tratteggio(p, new Vector2(a.x, Y(a, _obiettivo.Value)), new Vector2(a.xMax, Y(a, _obiettivo.Value)), false);
            }

            Linea(p, a, _lui, _colorLui, -0.75f);
            Linea(p, a, _tu, _colorTu, 0.75f);
        }

        private static void Tratteggio(Painter2D p, Vector2 da, Vector2 a, bool verticale)
        {
            float lungo = verticale ? a.y - da.y : a.x - da.x;
            for (float t = 0; t < lungo; t += 7f)
            {
                p.BeginPath();
                p.MoveTo(verticale ? new Vector2(da.x, da.y + t) : new Vector2(da.x + t, da.y));
                float fine = Mathf.Min(t + 3.5f, lungo);
                p.LineTo(verticale ? new Vector2(da.x, da.y + fine) : new Vector2(da.x + fine, da.y));
                p.Stroke();
            }
        }

        /// <summary>Una serie; le due linee sono scostate di poco perche' non si coprano quando coincidono.</summary>
        private void Linea(Painter2D p, Rect a, double[] valori, Color colore, float scosta)
        {
            p.strokeColor = colore;
            p.lineWidth = 2f;
            p.BeginPath();
            for (int i = 0; i < valori.Length; i++)
            {
                var punto = new Vector2(X(a, _settimane[i]), Y(a, valori[i]) + scosta);
                if (i == 0) p.MoveTo(punto);
                else
                {
                    if (_gradini) p.LineTo(new Vector2(punto.x, Y(a, valori[i - 1]) + scosta));
                    p.LineTo(punto);
                }
            }

            p.Stroke();
        }

        private void Etichette()
        {
            Clear();
            if (_settimane.Length < 2 || float.IsNaN(contentRect.width) || contentRect.width <= 0) return;
            Rect a = Area();
            Etichetta("0", a.x - 26f, a.yMax - 8f, "grafico-asse");
            Etichetta(_valore(_massimo), a.x - 30f, a.y - 8f, "grafico-asse");
            Etichetta(_settimane[0] == 0 ? "inizio" : $"sett. {_settimane[0]}", a.x, a.yMax + 2f, "grafico-asse");
            Etichetta($"sett. {_settimane[_settimane.Length - 1]}", a.xMax - 44f, a.yMax + 2f, "grafico-asse");
            foreach ((int settimana, int numero) in _segni) Etichetta(numero.ToString(), X(a, settimana) - 4f, a.y - 15f, "grafico-segno");

            int ultima = _tu.Length - 1;
            float yTu = Y(a, _tu[ultima]) - 8f, yLui = Y(a, _lui[ultima]) - 8f;
            if (Mathf.Abs(yTu - yLui) < 15f)
            {
                if (_tu[ultima] >= _lui[ultima]) yLui = yTu + 15f;
                else yTu = yLui + 15f;
            }

            Nome($"{_nomi.Tu} {_valore(_tu[ultima])}", a.xMax, yTu, _colorTu);
            Nome($"{_nomi.Lui} {_valore(_lui[ultima])}", a.xMax, yLui, _colorLui);
        }

        private void Nome(string testo, float x, float y, Color colore)
        {
            var trattino = new VisualElement { pickingMode = PickingMode.Ignore };
            trattino.AddToClassList("grafico-trattino");
            trattino.style.left = x + 4f;
            trattino.style.top = y + 7f;
            trattino.style.backgroundColor = colore;
            Add(trattino);
            Etichetta(testo, x + 16f, y, "grafico-nome-piccolo");
        }

        private void Etichetta(string testo, float x, float y, string classe)
        {
            var l = new Label(testo) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("grafico-etichetta");
            l.AddToClassList(classe);
            l.style.left = x;
            l.style.top = y;
            Add(l);
        }
    }
}
