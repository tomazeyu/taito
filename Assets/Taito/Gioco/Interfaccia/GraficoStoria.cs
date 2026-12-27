using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 2: la storia dell'isolato nella sua scheda, settimana per settimana: qualita' (verde oliva) e sostegno medio
    /// verso di te (viola) su un asse solo da 0 a 100. Una linea verticale dove l'isolato passa di mano, nel colore di
    /// chi lo prende (grigia se non lo prende nessuno); un alberello in basso dove nasce il parco. Sotto, la legenda con
    /// i valori di adesso: i colori non sono l'unico segno. [inventata per il gioco]
    /// </summary>
    public sealed class GraficoStoria : VisualElement
    {
        public static readonly Color Qualita = new Color(0.71f, 0.77f, 0.47f), Consenso = new Color(0.77f, 0.65f, 0.91f);
        private static readonly Color Nessuno = new Color(0.6f, 0.65f, 0.63f);
        private const float Sinistra = 24f, Destra = 6f, Sopra = 6f, Sotto = 16f;

        private readonly List<IsolatoNellaSettimana> _righe = new List<IsolatoNellaSettimana>();
        private readonly Label _cento, _zero, _inizio, _fine;

        public GraficoStoria()
        {
            AddToClassList("grafico-storia");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
            _cento = Etichetta("100");
            _zero = Etichetta("0");
            _inizio = Etichetta("");
            _fine = Etichetta("");
            RegisterCallback<GeometryChangedEvent>(_ => Posiziona());
        }

        private Label Etichetta(string testo)
        {
            Label l = Testo(testo, "grafico-etichetta");
            l.pickingMode = PickingMode.Ignore;
            Add(l);
            return l;
        }

        /// <summary>La scheda dell'isolato: il grafico e la sua legenda sotto, nello stesso blocco.</summary>
        public static VisualElement ConLegenda(IReadOnlyList<IsolatoNellaSettimana> righe)
        {
            VisualElement blocco = Blocco("storia-isolato");
            if (righe.Count < 2) return blocco;
            var grafico = new GraficoStoria();
            grafico.Mostra(righe);
            blocco.Add(grafico);
            IsolatoNellaSettimana ultima = righe[righe.Count - 1];
            VisualElement legenda = Blocco("riga", "riga-centrata", "storia-legenda");
            if (ultima.Qualita.HasValue) Voce(legenda, Qualita, $"qualità {ultima.Qualita.Value}");
            Voce(legenda, Consenso, $"sostegno a te {Mathf.RoundToInt((float)ultima.Consenso)}");
            blocco.Add(legenda);
            blocco.Add(Testo(Frasi.LegendaStoria, "piccolo", "attenuato"));
            return blocco;
        }

        private static void Voce(VisualElement legenda, Color colore, string testo)
        {
            VisualElement q = Blocco("quadratino-legenda");
            q.style.backgroundColor = colore;
            legenda.Add(q);
            legenda.Add(Testo(testo, "piccolo", "storia-voce"));
        }

        public void Mostra(IReadOnlyList<IsolatoNellaSettimana> righe)
        {
            _righe.Clear();
            _righe.AddRange(righe);
            if (_righe.Count > 0)
            {
                _inizio.text = $"sett. {_righe[0].Settimana}";
                _fine.text = $"{_righe[_righe.Count - 1].Settimana}";
            }

            Posiziona();
            MarkDirtyRepaint();
        }

        private Rect Area()
        {
            Rect r = contentRect;
            return new Rect(r.x + Sinistra, r.y + Sopra, Mathf.Max(1, r.width - Sinistra - Destra), Mathf.Max(1, r.height - Sopra - Sotto));
        }

        private float X(Rect a, int settimana)
        {
            int prima = _righe[0].Settimana, ultima = _righe[_righe.Count - 1].Settimana;
            return a.x + (ultima == prima ? 0 : a.width * (settimana - prima) / (ultima - prima));
        }

        private static float Y(Rect a, double valore) => a.yMax - a.height * Mathf.Clamp01((float)valore / 100f);

        private void Posiziona()
        {
            if (contentRect.width <= 0) return;
            Rect a = Area();
            Metti(_cento, 0, a.y - 7);
            Metti(_zero, 8, a.yMax - 7);
            Metti(_inizio, a.x, a.yMax + 1);
            Metti(_fine, a.xMax - 16, a.yMax + 1);
        }

        private static void Metti(Label l, float x, float y)
        {
            l.style.left = x;
            l.style.top = y;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            if (_righe.Count < 2 || contentRect.width <= 0) return;
            Rect a = Area();
            Painter2D p = contesto.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;

            p.strokeColor = new Color(1, 1, 1, 0.22f);
            p.lineWidth = 1f;
            p.BeginPath();
            p.MoveTo(new Vector2(a.x, a.y));
            p.LineTo(new Vector2(a.x, a.yMax));
            p.LineTo(new Vector2(a.xMax, a.yMax));
            p.Stroke();
            p.strokeColor = new Color(1, 1, 1, 0.1f);
            p.BeginPath();
            p.MoveTo(new Vector2(a.x, Y(a, 50)));
            p.LineTo(new Vector2(a.xMax, Y(a, 50)));
            p.Stroke();

            // Passaggi di mano e nascita del parco.
            for (int i = 1; i < _righe.Count; i++)
            {
                IsolatoNellaSettimana prima = _righe[i - 1], ora = _righe[i];
                float x = X(a, ora.Settimana);
                if (prima.TenutoDa != ora.TenutoDa)
                {
                    p.strokeColor = ora.TenutoDa == IdFazione.Giocatore ? Colori.TuSeguaci
                        : ora.TenutoDa == IdFazione.Rivale ? Colori.RivaleSeguaci : Nessuno;
                    p.lineWidth = 2f;
                    p.BeginPath();
                    p.MoveTo(new Vector2(x, a.y));
                    p.LineTo(new Vector2(x, a.yMax));
                    p.Stroke();
                }

                // Parte 4: un quadratino per ogni edificio pronto, nel suo colore, sopra il segno del parco.
                float sopra = 0f;
                foreach (TipoEdificio tipo in new[]
                         {
                             TipoEdificio.Ambulatorio, TipoEdificio.Clinica, TipoEdificio.Scuola, TipoEdificio.Polizia,
                             TipoEdificio.CentroSociale, TipoEdificio.CampoSportivo, TipoEdificio.Mensa, TipoEdificio.Covo
                         })
                {
                    if (prima.Ha(tipo) || !ora.Ha(tipo)) continue;
                    p.fillColor = ColoreEdificio(tipo);
                    p.BeginPath();
                    p.MoveTo(new Vector2(x - 4f, a.y + 3f + sopra));
                    p.LineTo(new Vector2(x + 4f, a.y + 3f + sopra));
                    p.LineTo(new Vector2(x + 4f, a.y + 11f + sopra));
                    p.LineTo(new Vector2(x - 4f, a.y + 11f + sopra));
                    p.ClosePath();
                    p.Fill();
                    sopra += 10f;
                }

                if (!prima.ParcoPronto && ora.ParcoPronto)
                {
                    p.fillColor = Colori.Chioma;
                    p.BeginPath();
                    p.MoveTo(new Vector2(x, a.yMax - 13f));
                    p.LineTo(new Vector2(x + 5f, a.yMax - 3f));
                    p.LineTo(new Vector2(x - 5f, a.yMax - 3f));
                    p.ClosePath();
                    p.Fill();
                }
            }

            if (_righe[0].Qualita.HasValue) Linea(p, a, true);
            Linea(p, a, false);
        }

        /// <summary>Parte 4: i colori degli edifici sulla storia, come sulla mappa (verde della croce, verde acqua, scuro).</summary>
        public static Color ColoreEdificio(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Ambulatorio: return new Color(0.95f, 0.94f, 0.91f);
                case TipoEdificio.Clinica: return new Color(0.18f, 0.62f, 0.31f);
                case TipoEdificio.Scuola: return new Color(0.24f, 0.61f, 0.53f);
                // Fermento 2: i colori sul davanti, come sulla mappa.
                case TipoEdificio.CentroSociale: return new Color(0.89f, 0.7f, 0.24f);
                case TipoEdificio.CampoSportivo: return new Color(0.3f, 0.6f, 0.29f);
                case TipoEdificio.Mensa: return new Color(0.82f, 0.23f, 0.23f);
                case TipoEdificio.Covo: return new Color(0.29f, 0.25f, 0.22f);
                default: return new Color(0.19f, 0.2f, 0.23f);
            }
        }

        private void Linea(Painter2D p, Rect a, bool qualita)
        {
            p.strokeColor = qualita ? Qualita : Consenso;
            p.lineWidth = 2f;
            p.BeginPath();
            for (int i = 0; i < _righe.Count; i++)
            {
                double v = qualita ? _righe[i].Qualita ?? 0 : _righe[i].Consenso;
                var punto = new Vector2(X(a, _righe[i].Settimana), Y(a, v));
                if (i == 0) p.MoveTo(punto);
                else p.LineTo(punto);
            }

            p.Stroke();
        }
    }
}
