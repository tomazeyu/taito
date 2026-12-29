using System;
using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// T59: i segni della mappa che si spiegano da soli. La freccia dell'informatore, disegnata qui e non nel mondo: una
    /// freccia che scende sull'isolato vero del piano, uguale in tutte e 4 le viste, con la scritta "la banda punta qui".
    /// Sopra i rombi blu degli informatori una zona invisibile per il riquadro al passaggio. Freccia e rombi hanno il
    /// riquadro "che cos'e', che cosa puoi farci"; clic sulla freccia: l'isolato, sul rombo: la persona. [inventata per il gioco]
    /// </summary>
    public sealed class SegniSullaMappa
    {
        private const float LatoZonaRombo = 22f;

        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly VisualElement _freccia;
        private readonly Label _scritta;
        private readonly List<VisualElement> _rombi = new List<VisualElement>();
        private readonly List<(int Abitante, Vector3 Punto)> _punti = new List<(int, Vector3)>();
        private readonly List<int> _abitantiDeiRombi = new List<int>();
        private Partita _partita;
        private int _isolatoFreccia = -1;

        public SegniSullaMappa(VisualElement strato, Mappa mappa, Suggerimento suggerimento, Action<int> selezionaIsolato,
            Action<int> selezionaAbitante)
        {
            _strato = strato;
            _mappa = mappa;
            _freccia = new VisualElement { name = "freccia-informatore" };
            _freccia.AddToClassList("freccia-informatore");
            _freccia.style.position = Position.Absolute;
            _freccia.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
            _scritta = new Label { pickingMode = PickingMode.Ignore };
            _scritta.AddToClassList("freccia-informatore-scritta");
            _freccia.Add(_scritta);
            var disegno = new FrecciaGiu();
            _freccia.Add(disegno);
            _freccia.style.display = DisplayStyle.None;
            suggerimento?.Collega(_freccia, () => _partita == null ? null : Frasi.SpiegaFreccia(_partita));
            _freccia.RegisterCallback<ClickEvent>(_ => { if (_isolatoFreccia >= 0) selezionaIsolato?.Invoke(_isolatoFreccia); });
            _strato.Add(_freccia);
            _suggerimento = suggerimento;
            _selezionaAbitante = selezionaAbitante;
        }

        private readonly Suggerimento _suggerimento;
        private readonly Action<int> _selezionaAbitante;

        /// <summary>La freccia si vede adesso (per i test e gli strumenti).</summary>
        public bool FrecciaAccesa => _freccia.resolvedStyle.display != DisplayStyle.None && _freccia.style.display != DisplayStyle.None;

        public void Aggiorna(Partita p, Camera camera, IPanel pannello)
        {
            _partita = p;
            int? vero = p == null ? null : Targhe.IsolatoVero(p);
            bool vedi = vero.HasValue && camera != null && pannello != null;
            _freccia.style.display = vedi ? DisplayStyle.Flex : DisplayStyle.None;
            if (vedi)
            {
                _isolatoFreccia = vero.Value;
                string scritta = Frasi.ScrittaFreccia(p.Rivale);
                if (_scritta.text != scritta) _scritta.text = scritta;
                Vector3 punta = Mappa.CentroIsolato(vero.Value) + Vector3.up * (Mappa.AltezzaBlocco + Mappa.AltezzaFreccia);
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, punta, camera);
                _freccia.style.left = punto.x;
                _freccia.style.top = punto.y;
            }

            _mappa.PuntiDegliInformatori(_punti);
            for (int i = 0; i < _punti.Count; i++)
            {
                VisualElement zona = Rombo(i);
                if (camera == null || pannello == null)
                {
                    zona.style.display = DisplayStyle.None;
                    continue;
                }

                _abitantiDeiRombi[i] = _punti[i].Abitante;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, _punti[i].Punto, camera);
                zona.style.display = DisplayStyle.Flex;
                zona.style.left = punto.x - LatoZonaRombo / 2f;
                zona.style.top = punto.y - LatoZonaRombo / 2f;
            }

            for (int i = _punti.Count; i < _rombi.Count; i++) _rombi[i].style.display = DisplayStyle.None;
        }

        private VisualElement Rombo(int i)
        {
            if (i < _rombi.Count) return _rombi[i];
            var zona = new VisualElement();
            zona.AddToClassList("zona-rombo");
            zona.style.position = Position.Absolute;
            zona.style.width = zona.style.height = LatoZonaRombo;
            int indice = i;
            _abitantiDeiRombi.Add(-1);
            _suggerimento?.Collega(zona, () => _partita == null ? null : Frasi.SpiegaRombo(_partita, MappaDiLegno.Accesa));
            zona.RegisterCallback<ClickEvent>(_ => { if (_abitantiDeiRombi[indice] >= 0) _selezionaAbitante?.Invoke(_abitantiDeiRombi[indice]); });
            _rombi.Add(zona);
            _strato.Add(zona);
            return zona;
        }
    }

    /// <summary>T59: una freccia che scende, piena d'arancio col bordo scuro: gambo e punta, si riconosce da ogni vista.</summary>
    public sealed class FrecciaGiu : VisualElement
    {
        private static readonly Color Bordo = new Color(0.11f, 0.1f, 0.09f);

        public FrecciaGiu()
        {
            AddToClassList("freccia-giu");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            Painter2D p = contesto.painter2D;
            float w = r.width, h = r.height, x0 = r.xMin, y0 = r.yMin;
            float gambo = w * 0.36f, attacco = h * 0.5f;
            p.fillColor = Colori.RivaleSeguaci;
            p.strokeColor = Bordo;
            p.lineWidth = 2f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(x0 + (w - gambo) / 2f, y0 + 1f));
            p.LineTo(new Vector2(x0 + (w + gambo) / 2f, y0 + 1f));
            p.LineTo(new Vector2(x0 + (w + gambo) / 2f, y0 + attacco));
            p.LineTo(new Vector2(x0 + w - 1f, y0 + attacco));
            p.LineTo(new Vector2(x0 + w / 2f, y0 + h - 1f));
            p.LineTo(new Vector2(x0 + 1f, y0 + attacco));
            p.LineTo(new Vector2(x0 + (w - gambo) / 2f, y0 + attacco));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}

namespace Taito.Gioco
{
    /// <summary>
    /// T59: le linee che legano ogni targa al suo isolato: dal bordo della targa allo spigolo del blocco, con un punto
    /// sullo spigolo, del colore del bordo della targa (chi tiene l'isolato) con un contorno scuro. Si capisce di chi e' la targa anche quando sta davanti all'isolato accanto. Quella dell'isolato sotto il
    /// mouse (o sotto la sua targa) e' gialla, con un bordo giallo intorno alla targa: la targa si illumina anche quando e'
    /// semitrasparente per lasciar vedere chi c'e' sotto. Solo grafica, non prende il mouse. [inventata per il gioco]
    /// </summary>
    public sealed class LineeDelleTarghe : VisualElement
    {
        private static readonly UnityEngine.Color Scuro = new UnityEngine.Color(0.07f, 0.19f, 0.18f, 0.9f);
        private readonly System.Collections.Generic.List<(UnityEngine.Vector2 Da, UnityEngine.Vector2 A, UnityEngine.Rect Targa, bool Accesa, UnityEngine.Color Colore)> _linee =
            new System.Collections.Generic.List<(UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Rect, bool, UnityEngine.Color)>();

        public LineeDelleTarghe()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = style.right = style.bottom = 0;
            generateVisualContent += Disegna;
        }

        /// <summary>Quante linee ci sono adesso (per i test).</summary>
        public int Quante => _linee.Count;

        public void Svuota() => _linee.Clear();

        /// <summary>Una linea dalla targa (riquadro nel pannello) allo spigolo del suo blocco (punto nel pannello).</summary>
        public void Aggiungi(UnityEngine.Rect targa, UnityEngine.Vector2 spigolo, bool accesa, UnityEngine.Color colore)
        {
            var da = new UnityEngine.Vector2(targa.center.x, spigolo.y < targa.yMin ? targa.yMin : targa.yMax);
            _linee.Add((da, spigolo, targa, accesa, colore));
        }

        public void Ridisegna() => MarkDirtyRepaint();

        private void Disegna(MeshGenerationContext contesto)
        {
            Painter2D p = contesto.painter2D;
            p.lineCap = LineCap.Round;
            foreach ((UnityEngine.Vector2 da, UnityEngine.Vector2 a, UnityEngine.Rect targa, bool accesa, UnityEngine.Color colore) in _linee)
            {
                UnityEngine.Vector2 o = worldBound.position;
                UnityEngine.Color c = accesa ? Colori.Selezione : colore;
                c.a = 1f;
                foreach ((UnityEngine.Color tinta, float largo, float raggio) in new[] { (Scuro, 4.5f, 5f), (c, 2.5f, 3.5f) })
                {
                    p.strokeColor = tinta;
                    p.lineWidth = largo;
                    p.BeginPath();
                    p.MoveTo(da - o);
                    p.LineTo(a - o);
                    p.Stroke();
                    p.fillColor = tinta;
                    p.BeginPath();
                    p.Arc(a - o, raggio, 0f, 360f);
                    p.Fill();
                }

                p.strokeColor = Colori.Selezione;
                if (!accesa) continue;
                p.lineWidth = 2f;
                p.BeginPath();
                var r = new UnityEngine.Rect(targa.position - o, targa.size);
                p.MoveTo(new UnityEngine.Vector2(r.xMin - 2f, r.yMin - 2f));
                p.LineTo(new UnityEngine.Vector2(r.xMax + 2f, r.yMin - 2f));
                p.LineTo(new UnityEngine.Vector2(r.xMax + 2f, r.yMax + 2f));
                p.LineTo(new UnityEngine.Vector2(r.xMin - 2f, r.yMax + 2f));
                p.ClosePath();
                p.Stroke();
            }
        }
    }
}
