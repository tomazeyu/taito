using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Un omino piccolo disegnato dal codice (T22), per la legenda, la guida e la scheda: le stesse forme della mappa
    /// (profilo del corpo e testa), le due meta', il contorno di chi teme e la curva di chi si piega.
    /// </summary>
    public sealed class IconaPersona : VisualElement
    {
        private readonly Aspetto _aspetto;

        public IconaPersona(Aspetto aspetto)
        {
            _aspetto = aspetto;
            AddToClassList("icona-persona");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;

            // Un omino dritto e' alto 0,83: occupa l'altezza dell'icona, piedi in basso al centro.
            float s = r.height / (Omino.Cima(0f) + 0.06f);
            var piedi = new Vector2(r.x + r.width / 2f - (_aspetto.Piegato ? 0.08f * s : 0f), r.yMax - 0.02f * s);
            float piega = _aspetto.Piegato ? 1f : 0f;
            float angolo = Omino.InclinazionePiegato * piega * Mathf.Deg2Rad;
            float alto = Mathf.Lerp(1f, Omino.AltezzaCorpoPiegato, piega);

            // Nell'icona chi si piega guarda a destra.
            Vector2 Punto(float x, float h)
            {
                float y = h * alto;
                float px = x * Mathf.Cos(angolo) + y * Mathf.Sin(angolo);
                float py = -x * Mathf.Sin(angolo) + y * Mathf.Cos(angolo);
                return piedi + new Vector2(px, -py) * s;
            }

            (float hy, float hz) = Omino.Testa(piega);
            Vector2 testa = piedi + new Vector2(-hz, -hy) * s;
            float raggio = Omino.RaggioTesta * s;
            Color a = Colori.DellaTinta(_aspetto.Meta), b = Colori.DellaTinta(_aspetto.AltraMeta);
            Painter2D p = contesto.painter2D;

            // Le persone scure (chi si piega) si perdono sul verde dei pannelli: un filo chiaro intorno a tutto l'omino.
            if (_aspetto.Contorno == null && (Scura(a) || Scura(b)))
            {
                p.strokeColor = FiloChiaro;
                p.lineWidth = 1.5f;
                p.lineJoin = LineJoin.Round;
                Corpo(p, Punto, -1f, 1f, false);
                p.Stroke();
                p.BeginPath();
                p.Arc(testa, raggio, Angle.Degrees(0), Angle.Degrees(360));
                p.ClosePath();
                p.Stroke();
            }

            if (_aspetto.Contorno.HasValue)
            {
                Color c = Colori.DellaTinta(_aspetto.Contorno.Value);
                p.strokeColor = c;
                p.lineWidth = Mathf.Max(1.5f, Omino.SpessoreContorno * 2f * s);
                p.lineJoin = LineJoin.Round;
                Corpo(p, Punto, -1f, 1f, false);
                p.Stroke();
                p.BeginPath();
                p.Arc(testa, raggio, Angle.Degrees(0), Angle.Degrees(360));
                p.ClosePath();
                p.Stroke();
            }

            // Meta' sinistra e meta' destra: uguali se la persona non e' divisa.
            p.fillColor = a;
            Corpo(p, Punto, -1f, 0f, true);
            p.Fill();
            p.BeginPath();
            p.Arc(testa, raggio, Angle.Degrees(90), Angle.Degrees(270));
            p.ClosePath();
            p.Fill();

            p.fillColor = b;
            Corpo(p, Punto, 0f, 1f, true);
            p.Fill();
            p.BeginPath();
            p.Arc(testa, raggio, Angle.Degrees(270), Angle.Degrees(450));
            p.ClosePath();
            p.Fill();
        }

        /// <summary>Filo intorno alle icone scure: il crema dei testi, appena trasparente.</summary>
        private static readonly Color FiloChiaro = new Color(0.95f, 0.92f, 0.84f, 0.9f);

        /// <summary>Scura sul pannello: luminanza sotto 0,12 (blu e rosso di chi si piega; l'azzurro e' 0,22).</summary>
        private static bool Scura(Color c) => 0.2126f * c.linear.r + 0.7152f * c.linear.g + 0.0722f * c.linear.b < 0.12f;

        /// <summary>Il profilo del corpo da un lato all'altro (-1 sinistra, 1 destra), chiuso alla base.</summary>
        private static void Corpo(Painter2D p, System.Func<float, float, Vector2> punto, float da, float a, bool chiuso)
        {
            var profilo = Omino.Profilo;
            p.BeginPath();
            bool primo = true;
            if (da < 0f)
                for (int i = 0; i < profilo.Length; i++)
                {
                    Vector2 q = punto(-profilo[i].Raggio, profilo[i].Altezza);
                    if (primo) p.MoveTo(q); else p.LineTo(q);
                    primo = false;
                }

            if (a > 0f)
                for (int i = profilo.Length - 1; i >= 0; i--)
                {
                    Vector2 q = punto(profilo[i].Raggio, profilo[i].Altezza);
                    if (primo) p.MoveTo(q); else p.LineTo(q);
                    primo = false;
                }

            // Una meta' sola si chiude lungo l'asse.
            if (da >= 0f) p.LineTo(punto(0f, 0f));
            if (a <= 0f) p.LineTo(punto(0f, 0f));
            if (chiuso || (da < 0f && a > 0f)) p.ClosePath();
        }
    }

    /// <summary>La staccionata della difesa, per la legenda: paletti e due traverse nel colore di chi difende.</summary>
    public sealed class IconaStaccionata : VisualElement
    {
        public IconaStaccionata()
        {
            AddToClassList("icona-persona");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            Painter2D p = contesto.painter2D;
            p.strokeColor = Colori.TuSeguaci;
            p.lineWidth = Mathf.Max(1.5f, r.height * 0.1f);
            p.lineCap = LineCap.Butt;
            float basso = r.yMax - r.height * 0.1f, alto = r.y + r.height * 0.45f;
            p.BeginPath();
            for (int i = 0; i < 4; i++)
            {
                float x = r.x + r.width * (0.1f + 0.8f * i / 3f);
                p.MoveTo(new Vector2(x, basso));
                p.LineTo(new Vector2(x, alto));
            }

            foreach (float quota in new[] { 0.6f, 0.82f })
            {
                float y = Mathf.Lerp(basso, alto, quota);
                p.MoveTo(new Vector2(r.x, y));
                p.LineTo(new Vector2(r.xMax, y));
            }

            p.Stroke();
        }
    }
}
