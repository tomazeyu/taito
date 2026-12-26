using System.Collections.Generic;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Le forme della mappa fatte dal codice (T22), nessun pacchetto: corpo e testa degli omini (intere, a meta' e
    /// come guscio del contorno), staccionata, trattini delle strade, sfumatura dello sfondo.
    /// </summary>
    public static class FormeMappa
    {
        /// <summary>Spicchi del giro intero; una meta' ne ha la meta'.</summary>
        public const int Spicchi = 24;

        /// <summary>Punti del profilo del corpo tra due punti della bozza: la campana resta morbida.</summary>
        private const int PassiProfilo = 4;

        /// <summary>
        /// Il corpo ruotato intorno all'asse y, da un angolo all'altro (radianti, 0 lungo +x). Le meta' si dividono sul
        /// piano x = 0: l'asse della piega (z) sta nel taglio, cosi' piegandosi le due meta' restano uguali.
        /// </summary>
        /// <param name="gonfia">Per il guscio del contorno: quanto piu' largo e piu' alto.</param>
        /// <param name="rovescia">Il guscio si vede da dentro: facce e normali girate.</param>
        public static Mesh Corpo(float da, float a, float gonfia = 0f, bool rovescia = false)
        {
            var profilo = new List<Vector2>();
            for (int i = 0; i < Omino.Profilo.Length - 1; i++)
                for (int k = 0; k < PassiProfilo; k++)
                {
                    float t = (float)k / PassiProfilo;
                    var p0 = new Vector2(Omino.Profilo[i].Raggio, Omino.Profilo[i].Altezza);
                    var p1 = new Vector2(Omino.Profilo[i + 1].Raggio, Omino.Profilo[i + 1].Altezza);
                    profilo.Add(Vector2.Lerp(p0, p1, t));
                }

            var cima = Omino.Profilo[Omino.Profilo.Length - 1];
            profilo.Add(new Vector2(cima.Raggio, cima.Altezza));
            if (gonfia > 0f) profilo = Allargato(profilo, gonfia);
            return Tornio(profilo, da, a, rovescia, "Corpo");
        }

        /// <summary>
        /// Il profilo spostato di <paramref name="gonfia"/> lungo la sua normale verso fuori: il guscio ha lo stesso
        /// spessore sui fianchi, sulle spalle e in cima. La base scende appena sotto il lotto, la cima resta sull'asse.
        /// </summary>
        public static List<Vector2> Allargato(List<Vector2> profilo, float gonfia)
        {
            var fuori = new List<Vector2>(profilo.Count);
            for (int i = 0; i < profilo.Count; i++)
            {
                Vector2 prima = profilo[Mathf.Max(0, i - 1)], dopo = profilo[Mathf.Min(profilo.Count - 1, i + 1)];
                Vector2 verso = (dopo - prima).normalized;
                var normale = new Vector2(verso.y, -verso.x);
                Vector2 q = profilo[i] + normale * gonfia;
                if (i == 0) q.y = -gonfia;
                if (i == profilo.Count - 1) q = new Vector2(0f, profilo[i].y + gonfia);
                fuori.Add(new Vector2(Mathf.Max(0f, q.x), q.y));
            }

            return fuori;
        }

        /// <summary>La testa: una sfera (o una sua fetta) centrata nell'origine.</summary>
        public static Mesh Testa(float da, float a, float gonfia = 0f, bool rovescia = false)
        {
            const int paralleli = 10;
            var profilo = new List<Vector2>();
            float r = Omino.RaggioTesta + gonfia;
            for (int i = 0; i <= paralleli; i++)
            {
                float fi = -Mathf.PI / 2f + Mathf.PI * i / paralleli;
                profilo.Add(new Vector2(Mathf.Cos(fi) * r, Mathf.Sin(fi) * r));
            }

            profilo[0] = new Vector2(0f, -r);
            profilo[paralleli] = new Vector2(0f, r);
            return Tornio(profilo, da, a, rovescia, "Testa");
        }

        private static Mesh Tornio(List<Vector2> profilo, float da, float a, bool rovescia, string nome)
        {
            int spicchi = Mathf.Max(1, Mathf.RoundToInt(Spicchi * Mathf.Abs(a - da) / (2f * Mathf.PI)));
            int colonne = spicchi + 1;
            var vertici = new Vector3[profilo.Count * colonne];
            for (int i = 0; i < profilo.Count; i++)
                for (int j = 0; j < colonne; j++)
                {
                    float angolo = da + (a - da) * j / spicchi;
                    vertici[i * colonne + j] = new Vector3(Mathf.Cos(angolo) * profilo[i].x, profilo[i].y, Mathf.Sin(angolo) * profilo[i].x);
                }

            var triangoli = new List<int>();
            for (int i = 0; i < profilo.Count - 1; i++)
                for (int j = 0; j < spicchi; j++)
                {
                    int v00 = i * colonne + j, v01 = v00 + 1, v10 = v00 + colonne, v11 = v10 + 1;
                    triangoli.AddRange(new[] { v00, v10, v11, v00, v11, v01 });
                }

            var forma = new Mesh { name = nome, vertices = vertici, triangles = triangoli.ToArray() };
            forma.RecalculateNormals();
            if (FacceDentro(forma) != rovescia) forma.triangles = Rovescia(forma.triangles);
            forma.RecalculateNormals();
            forma.RecalculateBounds();
            return forma;
        }

        /// <summary>Vero se le normali guardano verso l'asse (dentro la forma).</summary>
        private static bool FacceDentro(Mesh forma)
        {
            Vector3[] v = forma.vertices, n = forma.normals;
            float somma = 0f;
            for (int i = 0; i < v.Length; i++) somma += v[i].x * n[i].x + v[i].z * n[i].z;
            return somma < 0f;
        }

        public static int[] Rovescia(int[] triangoli)
        {
            var rovesciati = (int[])triangoli.Clone();
            for (int i = 0; i < rovesciati.Length; i += 3) (rovesciati[i + 1], rovesciati[i + 2]) = (rovesciati[i + 2], rovesciati[i + 1]);
            return rovesciati;
        }

        /// <summary>Scatole messe insieme in una sola forma (una sola chiamata di disegno).</summary>
        public sealed class Scatole
        {
            private readonly List<Vector3> _vertici = new List<Vector3>();
            private readonly List<Vector3> _normali = new List<Vector3>();
            private readonly List<int> _triangoli = new List<int>();

            public void Aggiungi(Vector3 centro, Vector3 misura)
            {
                Vector3 m = misura / 2f;
                Faccia(centro, Vector3.up, Vector3.right, Vector3.forward, m.y, m.x, m.z);
                Faccia(centro, Vector3.down, Vector3.forward, Vector3.right, m.y, m.z, m.x);
                Faccia(centro, Vector3.right, Vector3.forward, Vector3.up, m.x, m.z, m.y);
                Faccia(centro, Vector3.left, Vector3.up, Vector3.forward, m.x, m.y, m.z);
                Faccia(centro, Vector3.forward, Vector3.up, Vector3.right, m.z, m.y, m.x);
                Faccia(centro, Vector3.back, Vector3.right, Vector3.up, m.z, m.x, m.y);
            }

            /// <summary>Un rettangolo piatto, rivolto in alto.</summary>
            public void Piano(Vector3 centro, float lungoX, float lungoZ) =>
                Faccia(centro, Vector3.up, Vector3.right, Vector3.forward, 0f, lungoX / 2f, lungoZ / 2f);

            private void Faccia(Vector3 c, Vector3 n, Vector3 u, Vector3 v, float dn, float du, float dv)
            {
                int b = _vertici.Count;
                Vector3 centro = c + n * dn;
                _vertici.Add(centro - u * du - v * dv);
                _vertici.Add(centro + u * du - v * dv);
                _vertici.Add(centro + u * du + v * dv);
                _vertici.Add(centro - u * du + v * dv);
                for (int i = 0; i < 4; i++) _normali.Add(n);

                // Il verso dei triangoli segue la normale: per Unity la faccia davanti e' quella di Cross(b - a, c - a).
                bool dritto = Vector3.Dot(Vector3.Cross(u, v), n) > 0f;
                if (dritto) _triangoli.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                else _triangoli.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }

            public Mesh Forma(string nome)
            {
                var forma = new Mesh { name = nome };
                if (_vertici.Count > 65000) forma.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                forma.SetVertices(_vertici);
                forma.SetNormals(_normali);
                forma.SetTriangles(_triangoli, 0);
                forma.RecalculateBounds();
                return forma;
            }
        }

        /// <summary>
        /// La staccionata intorno a un quadrato di mezzo lato <paramref name="mezzo"/>, alta 1 (la mappa la scala):
        /// paletti e due traverse. Rotta: manca un paletto ogni 4 e la traversa alta ha dei buchi.
        /// </summary>
        public static Mesh Staccionata(float mezzo, bool rotta)
        {
            const float passo = 0.24f, paletto = 0.05f, traversa = 0.035f;
            var s = new Scatole();
            for (int lato = 0; lato < 4; lato++)
            {
                Vector3 normale = lato == 0 ? Vector3.forward : lato == 1 ? Vector3.back : lato == 2 ? Vector3.right : Vector3.left;
                Vector3 lungo = lato < 2 ? Vector3.right : Vector3.forward;
                int paletti = Mathf.RoundToInt(2f * mezzo / passo);
                for (int i = 0; i <= paletti; i++)
                {
                    if (rotta && (i + lato) % 4 == 2) continue;
                    float x = -mezzo + 2f * mezzo * i / paletti;
                    Vector3 c = normale * mezzo + lungo * x + Vector3.up * 0.5f;
                    s.Aggiungi(c, lato < 2 ? new Vector3(paletto, 1f, traversa) : new Vector3(traversa, 1f, paletto));
                }

                foreach (float quota in new[] { 0.35f, 0.78f })
                {
                    // La traversa alta della staccionata rotta e' a pezzi.
                    int pezzi = rotta && quota > 0.5f ? 3 : 1;
                    float pezzo = 2f * mezzo / pezzi;
                    for (int k = 0; k < pezzi; k++)
                    {
                        float lunghezza = pezzi > 1 ? pezzo * 0.62f : 2f * mezzo;
                        float x = -mezzo + pezzo * (k + 0.5f);
                        Vector3 c = normale * (mezzo + traversa) + lungo * x + Vector3.up * quota;
                        s.Aggiungi(c, lato < 2 ? new Vector3(lunghezza, 0.12f, traversa) : new Vector3(traversa, 0.12f, lunghezza));
                    }
                }
            }

            return s.Forma(rotta ? "Staccionata rotta" : "Staccionata");
        }

        /// <summary>Una sfumatura radiale: chiara al centro, scura al bordo.</summary>
        public static Texture2D Sfumatura(Color centro, Color bordo, int lato = 64)
        {
            var t = new Texture2D(lato, lato, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Sfondo" };
            var pixel = new Color[lato * lato];
            for (int y = 0; y < lato; y++)
                for (int x = 0; x < lato; x++)
                {
                    float dx = (x + 0.5f) / lato * 2f - 1f, dy = (y + 0.5f) / lato * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    pixel[y * lato + x] = Color.Lerp(centro, bordo, Mathf.SmoothStep(0f, 1f, d));
                }

            t.SetPixels(pixel);
            t.Apply();
            return t;
        }
    }
}
