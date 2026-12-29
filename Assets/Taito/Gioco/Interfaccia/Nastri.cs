using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Il disegno degli archi a nastro (passo D, T26), con Painter2D: usato dalla mappa e dalle icone della legenda.
    /// Un arco e' una spezzata di punti nel pannello con, per ogni punto, la frazione di lunghezza (0 alla partenza,
    /// 1 all'arrivo). Si disegna il tratto tra due frazioni: cosi' l'arco cresce, resta e si ritira verso la punta.
    /// Convince: nastro pieno, stretto alla partenza e largo all'arrivo, con la punta tonda. Spaventa: schegge staccate,
    /// larghe dietro e appuntite verso chi riceve (si distinguono anche senza colore). [inventata per il gioco]
    /// </summary>
    public static class Nastri
    {
        /// <summary>Larghezza alla partenza e all'arrivo, in unita' del pannello (pixel a 1920x1080).</summary>
        public const float LargaPartenza = 1.2f, LargaArrivo = 5.8f;

        /// <summary>Bordo scuro per lato.</summary>
        public const float Bordo = 1f;

        /// <summary>Una scheggia e lo spazio dopo, in pixel.</summary>
        public const float Scheggia = 12f, TraLeSchegge = 6f;

        /// <summary>Il filo chiaro al centro comincia a meta' dell'arco.</summary>
        public const float InizioFilo = 0.5f;

        public static readonly Color BordoScuro = new Color(0.04f, 0.09f, 0.09f, 0.55f);
        public static readonly Color FiloChiaro = new Color(1f, 0.98f, 0.92f, 0.6f);

        private static readonly List<Vector2> Sinistra = new List<Vector2>(), Destra = new List<Vector2>();

        /// <summary>Le frazioni di lunghezza di una spezzata (0 al primo punto, 1 all'ultimo).</summary>
        public static float Frazioni(IReadOnlyList<Vector2> punti, List<float> frazioni)
        {
            frazioni.Clear();
            float totale = 0f;
            frazioni.Add(0f);
            for (int i = 1; i < punti.Count; i++)
            {
                totale += Vector2.Distance(punti[i - 1], punti[i]);
                frazioni.Add(totale);
            }

            for (int i = 0; i < frazioni.Count; i++) frazioni[i] = totale > 0f ? frazioni[i] / totale : 0f;
            return totale;
        }

        /// <summary>Il punto e la direzione alla frazione <paramref name="f"/>.</summary>
        public static Vector2 Punto(IReadOnlyList<Vector2> punti, IReadOnlyList<float> frazioni, float f, out Vector2 verso)
        {
            int n = punti.Count;
            for (int i = 1; i < n; i++)
            {
                if (frazioni[i] < f && i < n - 1) continue;
                float tratto = frazioni[i] - frazioni[i - 1];
                float t = tratto > 0f ? Mathf.Clamp01((f - frazioni[i - 1]) / tratto) : 0f;
                Vector2 d = punti[i] - punti[i - 1];
                verso = d.sqrMagnitude > 0f ? d.normalized : Vector2.right;
                return Vector2.Lerp(punti[i - 1], punti[i], t);
            }

            verso = Vector2.right;
            return n > 0 ? punti[0] : Vector2.zero;
        }

        private static float Larga(float f, float partenza, float arrivo) => Mathf.Lerp(partenza, arrivo, f);

        /// <summary>
        /// Il nastro pieno tra le frazioni <paramref name="da"/> e <paramref name="a"/>, con la punta tonda; allargato di
        /// <paramref name="allarga"/> per lato (per il bordo scuro, disegnato prima).
        /// </summary>
        public static void Nastro(Painter2D p, IReadOnlyList<Vector2> punti, IReadOnlyList<float> frazioni, float da, float a,
            float partenza, float arrivo, Color colore, float allarga = 0f)
        {
            if (a - da <= 0.001f || punti.Count < 2) return;
            Sinistra.Clear();
            Destra.Clear();
            Lato(punti, frazioni, da, partenza, arrivo, allarga);
            for (int i = 1; i < punti.Count - 1; i++)
                if (frazioni[i] > da && frazioni[i] < a) Lato(punti, frazioni, frazioni[i], partenza, arrivo, allarga);
            Lato(punti, frazioni, a, partenza, arrivo, allarga);

            Vector2 fine = Punto(punti, frazioni, a, out Vector2 verso);
            float raggio = Larga(a, partenza, arrivo) / 2f + allarga;

            p.fillColor = colore;
            p.BeginPath();
            p.MoveTo(Sinistra[0]);
            for (int i = 1; i < Sinistra.Count; i++) p.LineTo(Sinistra[i]);
            // La punta tonda: dalla sinistra alla destra passando davanti.
            // Angolo della normale a sinistra (-verso.y, verso.x): scendendo di mezzo giro si passa davanti (verso).
            float sinistra = Mathf.Atan2(verso.x, -verso.y);
            const int spicchi = 8;
            for (int k = 1; k < spicchi; k++)
            {
                float ang = sinistra - Mathf.PI * k / spicchi;
                p.LineTo(fine + raggio * new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)));
            }

            for (int i = Destra.Count - 1; i >= 0; i--) p.LineTo(Destra[i]);
            p.ClosePath();
            p.Fill();
        }

        private static void Lato(IReadOnlyList<Vector2> punti, IReadOnlyList<float> frazioni, float f, float partenza,
            float arrivo, float allarga)
        {
            Vector2 c = Punto(punti, frazioni, f, out Vector2 verso);
            var normale = new Vector2(-verso.y, verso.x);
            float mezza = Larga(f, partenza, arrivo) / 2f + allarga;
            Sinistra.Add(c + normale * mezza);
            Destra.Add(c - normale * mezza);
        }

        /// <summary>Le schegge tra le frazioni <paramref name="da"/> e <paramref name="a"/>: larghe dietro, a punta davanti.</summary>
        public static void Schegge(Painter2D p, IReadOnlyList<Vector2> punti, IReadOnlyList<float> frazioni, float lunghezza,
            float da, float a, float partenza, float arrivo, Color colore, float allarga = 0f)
        {
            if (a - da <= 0.001f || punti.Count < 2 || lunghezza <= 0f) return;
            float passo = (Scheggia + TraLeSchegge) / lunghezza, lunga = Scheggia / lunghezza;
            p.fillColor = colore;
            for (float s = 0f; s < a; s += passo)
            {
                float s0 = Mathf.Max(s, da), s1 = Mathf.Min(s + lunga, a);
                if (s1 - s0 < lunga * 0.25f) continue;
                Vector2 dietro = Punto(punti, frazioni, s0, out Vector2 v0);
                Vector2 mezzo = Punto(punti, frazioni, (s0 + s1) / 2f, out Vector2 vm);
                Vector2 punta = Punto(punti, frazioni, s1, out Vector2 v1) + v1 * allarga;
                float w = Larga(s1, partenza, arrivo) / 2f;
                var n0 = new Vector2(-v0.y, v0.x);
                var nm = new Vector2(-vm.y, vm.x);
                p.BeginPath();
                p.MoveTo(dietro + n0 * (w + allarga) - v0 * allarga);
                p.LineTo(mezzo + nm * (w * 0.55f + allarga));
                p.LineTo(punta);
                p.LineTo(mezzo - nm * (w * 0.55f + allarga));
                p.LineTo(dietro - n0 * (w + allarga) - v0 * allarga);
                p.ClosePath();
                p.Fill();
            }
        }

        /// <summary>Paese di legno: la distanza tra due perle, in pixel, e il colore delle perle chiare.</summary>
        public const float TraLePerle = 8.5f;

        public static readonly Color PerlaChiara = new Color(0.965f, 0.918f, 0.824f, 1f);

        /// <summary>
        /// Paese di legno: un filo di perle al posto del nastro (una perla si' e una no chiara, l'ultima piu' grande);
        /// <paramref name="rombi"/> per chi spaventa, al posto delle schegge (si distinguono anche senza colore). Col
        /// bordo (<paramref name="allarga"/> &gt; 0) le perle sono tutte del colore dato.
        /// </summary>
        public static void Perle(Painter2D p, IReadOnlyList<Vector2> punti, IReadOnlyList<float> frazioni, float lunghezza,
            float da, float a, float partenza, float arrivo, Color colore, float allarga, bool rombi)
        {
            if (a - da <= 0.001f || punti.Count < 2 || lunghezza <= 0f) return;
            int n = Mathf.Max(4, Mathf.RoundToInt(lunghezza / TraLePerle));
            var chiara = new Color(PerlaChiara.r, PerlaChiara.g, PerlaChiara.b, colore.a);
            for (int k = 0; k <= n; k++)
            {
                float f = (float)k / n;
                if (f < da - 0.0001f || f > a + 0.0001f) continue;
                Vector2 c = Punto(punti, frazioni, f, out Vector2 verso);
                bool ultima = f + 1f / n > a + 0.0001f;
                float r = Mathf.Max(1.8f, Larga(f, partenza, arrivo) / 2f + 1.1f) * (ultima ? 1.45f : 1f) + allarga;
                p.fillColor = allarga > 0f || k % 2 == 0 || ultima ? colore : chiara;
                p.BeginPath();
                if (rombi)
                {
                    var nn = new Vector2(-verso.y, verso.x);
                    p.MoveTo(c + verso * r * 1.25f);
                    p.LineTo(c + nn * r * 0.8f);
                    p.LineTo(c - verso * r * 1.25f);
                    p.LineTo(c - nn * r * 0.8f);
                    p.ClosePath();
                }
                else p.Arc(c, r, Angle.Degrees(0), Angle.Degrees(360));

                p.Fill();
            }
        }

        /// <summary>Il filo chiaro al centro del nastro, dalla meta' fino a <paramref name="a"/>.</summary>
        public static void Filo(Painter2D p, IReadOnlyList<Vector2> punti, IReadOnlyList<float> frazioni, float da, float a,
            Color colore, float larghezza = 1f)
        {
            da = Mathf.Max(da, InizioFilo);
            if (a - da <= 0.01f) return;
            p.strokeColor = colore;
            p.lineWidth = larghezza;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(Punto(punti, frazioni, da, out _));
            for (int i = 1; i < punti.Count - 1; i++)
                if (frazioni[i] > da && frazioni[i] < a) p.LineTo(punti[i]);
            p.LineTo(Punto(punti, frazioni, a, out _));
            p.Stroke();
        }

        /// <summary>Un'onda: una spezzata chiusa (l'ellisse a terra proiettata), sottile.</summary>
        public static void Onda(Painter2D p, IReadOnlyList<Vector2> giro, Color colore, float larghezza = 1.5f)
        {
            if (giro.Count < 3) return;
            p.strokeColor = colore;
            p.lineWidth = larghezza;
            p.BeginPath();
            p.MoveTo(giro[0]);
            for (int i = 1; i < giro.Count; i++) p.LineTo(giro[i]);
            p.ClosePath();
            p.Stroke();
        }
    }
}
