using System.Collections.Generic;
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
        private readonly ChiavePersona? _chiave;

        /// <param name="chiave">Paese di legno: la persona vera (capelli, ruolo); senza, quella della legenda.</param>
        public IconaPersona(Aspetto aspetto, ChiavePersona? chiave = null)
        {
            _aspetto = aspetto;
            _chiave = chiave;
            AddToClassList("icona-persona");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            if (MappaDiLegno.Accesa)
            {
                // Paese di legno: la stessa pedina della mappa, vista come dalla telecamera.
                DisegnoLegno.Forma(contesto, r, DisegnoLegno.Persona(_chiave ?? DisegnoLegno.Chiave(_aspetto)), Telecamera.Inclinazione);
                return;
            }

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

    /// <summary>La bandierina della sede, per la legenda (T23): asta scura e stoffa azzurra.</summary>
    public sealed class IconaSede : VisualElement
    {
        public IconaSede()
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
            float x = r.x + r.width * 0.3f;
            p.strokeColor = new Color(0.95f, 0.92f, 0.84f);
            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(x, r.yMax));
            p.LineTo(new Vector2(x, r.y + 1f));
            p.Stroke();
            p.fillColor = Colori.TuSeguaci;
            p.BeginPath();
            p.MoveTo(new Vector2(x + 1f, r.y + 1f));
            p.LineTo(new Vector2(r.xMax, r.y + 1f));
            p.LineTo(new Vector2(r.xMax, r.y + r.height * 0.45f));
            p.LineTo(new Vector2(x + 1f, r.y + r.height * 0.45f));
            p.ClosePath();
            p.Fill();
        }
    }

    /// <summary>Un arco per la legenda (T23): pieno o tratteggiato, con il filo scuro e il punto in fondo.</summary>
    public sealed class IconaArco : VisualElement
    {
        private readonly bool _tratteggiato;

        public IconaArco(bool tratteggiato)
        {
            _tratteggiato = tratteggiato;
            AddToClassList("icona-persona");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private readonly List<Vector2> _punti = new List<Vector2>();
        private readonly List<float> _frazioni = new List<float>();

        /// <summary>Come sulla mappa (T26): nastro pieno che si allarga verso chi riceve, oppure schegge a punta.</summary>
        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            Painter2D p = contesto.painter2D;
            var da = new Vector2(r.x + 1f, r.yMax - 2f);
            var a = new Vector2(r.xMax - 2.5f, r.yMax - 4f);
            var cima = new Vector2(r.center.x, r.y - r.height * 0.35f);
            _punti.Clear();
            const int passi = 16;
            for (int i = 0; i <= passi; i++)
            {
                float t = (float)i / passi;
                _punti.Add((1 - t) * (1 - t) * da + 2 * (1 - t) * t * cima + t * t * a);
            }

            float lunghezza = Nastri.Frazioni(_punti, _frazioni);
            const float partenza = 1f, arrivo = 4.6f;
            if (MappaDiLegno.Accesa)
            {
                Nastri.Perle(p, _punti, _frazioni, lunghezza, 0f, 1f, partenza, arrivo, Nastri.BordoScuro, Nastri.Bordo, _tratteggiato);
                Nastri.Perle(p, _punti, _frazioni, lunghezza, 0f, 1f, partenza, arrivo, Colori.TuSeguaci, 0f, _tratteggiato);
            }
            else if (_tratteggiato)
            {
                // Nell'icona le schegge sono piu' corte, perche' se ne vedano almeno tre.
                Nastri.Schegge(p, _punti, _frazioni, lunghezza * 2f, 0f, 1f, partenza, arrivo, Nastri.BordoScuro, Nastri.Bordo);
                Nastri.Schegge(p, _punti, _frazioni, lunghezza * 2f, 0f, 1f, partenza, arrivo, Colori.TuSeguaci);
            }
            else
            {
                Nastri.Nastro(p, _punti, _frazioni, 0f, 1f, partenza, arrivo, Nastri.BordoScuro, Nastri.Bordo);
                Nastri.Nastro(p, _punti, _frazioni, 0f, 1f, partenza, arrivo, Colori.TuSeguaci);
                Nastri.Filo(p, _punti, _frazioni, 0f, 1f, Nastri.FiloChiaro, 0.8f);
            }
        }
    }
}
