using System;
using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>Un punto o una direzione nello spazio, senza UnityEngine: per le forme di legno e i loro test.</summary>
    public readonly struct P3
    {
        public P3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public static P3 operator +(P3 a, P3 b) => new P3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static P3 operator -(P3 a, P3 b) => new P3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static P3 operator *(P3 a, float k) => new P3(a.X * k, a.Y * k, a.Z * k);
        public static float Punto(P3 a, P3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static P3 Croce(P3 a, P3 b) => new P3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public float Lunghezza => (float)Math.Sqrt(X * X + Y * Y + Z * Z);

        public P3 Normale
        {
            get
            {
                float l = Lunghezza;
                return l > 1e-9f ? this * (1f / l) : new P3(0f, 1f, 0f);
            }
        }

        public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
    }

    /// <summary>Un colore (0..1), senza UnityEngine.</summary>
    public readonly struct Rgba : IEquatable<Rgba>
    {
        public Rgba(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public float R { get; }
        public float G { get; }
        public float B { get; }
        public float A { get; }

        public static Rgba Hex(int rgb) => new Rgba(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

        /// <summary>Piu' scuro (sotto 1) o piu' chiaro (sopra 1), come <c>scuri</c> della bozza.</summary>
        public Rgba Per(float k) => new Rgba(Math.Min(1f, R * k), Math.Min(1f, G * k), Math.Min(1f, B * k), A);

        public static Rgba Misto(Rgba a, Rgba b, float t) =>
            new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);

        public bool Equals(Rgba o) => R == o.R && G == o.G && B == o.B && A == o.A;
        public override bool Equals(object obj) => obj is Rgba o && Equals(o);
        public override int GetHashCode() => (R, G, B, A).GetHashCode();
    }

    /// <summary>Una trasformazione affine (rotazione, scala, spostamento), come le matrici dei gruppi della bozza.</summary>
    public readonly struct Matrice
    {
        private readonly float _a, _b, _c, _d, _e, _f, _g, _h, _i, _tx, _ty, _tz;

        private Matrice(float a, float b, float c, float d, float e, float f, float g, float h, float i, float tx, float ty, float tz)
        {
            _a = a; _b = b; _c = c; _d = d; _e = e; _f = f; _g = g; _h = h; _i = i;
            _tx = tx; _ty = ty; _tz = tz;
        }

        public static readonly Matrice Identita = new Matrice(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0);

        /// <summary>
        /// Spostamento, rotazione (radianti, ordine XYZ come gli Euler della bozza: prima z, poi y, poi x) e scala.
        /// </summary>
        public static Matrice Trs(float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f, float sx = 1f, float sy = 1f, float sz = 1f)
        {
            float cx = (float)Math.Cos(rx), snx = (float)Math.Sin(rx), cy = (float)Math.Cos(ry), sny = (float)Math.Sin(ry);
            float cz = (float)Math.Cos(rz), snz = (float)Math.Sin(rz);
            // R = Rx * Ry * Rz (three.js, ordine 'XYZ').
            float r00 = cy * cz, r01 = -cy * snz, r02 = sny;
            float r10 = cx * snz + snx * sny * cz, r11 = cx * cz - snx * sny * snz, r12 = -snx * cy;
            float r20 = snx * snz - cx * sny * cz, r21 = snx * cz + cx * sny * snz, r22 = cx * cy;
            return new Matrice(r00 * sx, r01 * sy, r02 * sz, r10 * sx, r11 * sy, r12 * sz, r20 * sx, r21 * sy, r22 * sz, x, y, z);
        }

        public static Matrice operator *(Matrice m, Matrice n) => new Matrice(
            m._a * n._a + m._b * n._d + m._c * n._g, m._a * n._b + m._b * n._e + m._c * n._h, m._a * n._c + m._b * n._f + m._c * n._i,
            m._d * n._a + m._e * n._d + m._f * n._g, m._d * n._b + m._e * n._e + m._f * n._h, m._d * n._c + m._e * n._f + m._f * n._i,
            m._g * n._a + m._h * n._d + m._i * n._g, m._g * n._b + m._h * n._e + m._i * n._h, m._g * n._c + m._h * n._f + m._i * n._i,
            m._a * n._tx + m._b * n._ty + m._c * n._tz + m._tx, m._d * n._tx + m._e * n._ty + m._f * n._tz + m._ty,
            m._g * n._tx + m._h * n._ty + m._i * n._tz + m._tz);

        public P3 Punto(P3 p) => new P3(_a * p.X + _b * p.Y + _c * p.Z + _tx, _d * p.X + _e * p.Y + _f * p.Z + _ty, _g * p.X + _h * p.Y + _i * p.Z + _tz);

        /// <summary>
        /// Una normale: con l'inversa trasposta, cosi' regge anche la scala non uniforme. L'inversa trasposta e' la
        /// matrice dei cofattori divisa per il determinante: si moltiplica per i cofattori cosi' come sono (non trasposti,
        /// che girerebbero la normale all'indietro), col segno del determinante per le scale a specchio.
        /// </summary>
        public P3 Normale(P3 n)
        {
            float c00 = _e * _i - _f * _h, c01 = _f * _g - _d * _i, c02 = _d * _h - _e * _g;
            float c10 = _c * _h - _b * _i, c11 = _a * _i - _c * _g, c12 = _b * _g - _a * _h;
            float c20 = _b * _f - _c * _e, c21 = _c * _d - _a * _f, c22 = _a * _e - _b * _d;
            float segno = _a * c00 + _b * c01 + _c * c02 < 0f ? -1f : 1f;
            return new P3(c00 * n.X + c01 * n.Y + c02 * n.Z, c10 * n.X + c11 * n.Y + c12 * n.Z, c20 * n.X + c21 * n.Y + c22 * n.Z).Normale * segno;
        }
    }

    /// <summary>
    /// Una forma pronta per una mesh: posti, normali, colori nei vertici e triangoli. Le coordinate sono quelle di Unity
    /// (y in alto, il davanti verso -z, la telecamera che guarda lungo +z); i triangoli in senso orario visti da fuori.
    /// </summary>
    public sealed class Forma
    {
        public readonly List<P3> Posti = new List<P3>();
        public readonly List<P3> Normali = new List<P3>();
        public readonly List<Rgba> Colori = new List<Rgba>();
        public readonly List<int> Triangoli = new List<int>();

        public int Vertici => Posti.Count;

        public (P3 Min, P3 Max) Limiti()
        {
            if (Posti.Count == 0) return (new P3(0, 0, 0), new P3(0, 0, 0));
            float x0 = float.MaxValue, y0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, z1 = float.MinValue;
            foreach (P3 p in Posti)
            {
                x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); z0 = Math.Min(z0, p.Z);
                x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); z1 = Math.Max(z1, p.Z);
            }

            return (new P3(x0, y0, z0), new P3(x1, y1, z1));
        }
    }

    /// <summary>
    /// Il falegname delle forme di legno (paese di legno): scatole, cilindri, sfere, profili torniti, sagome estruse e
    /// anelli, tutti in una forma sola con il colore nei vertici, come <c>unisci</c> della bozza. Lavora nelle coordinate
    /// della bozza (three.js: il davanti verso +z) cosi' le misure si copiano uguali; <see cref="Finisci"/> le gira in
    /// quelle di Unity. Solo C#: i test controllano le forme senza Unity. [inventata per il gioco]
    /// </summary>
    public sealed class Legnaiolo
    {
        private readonly List<P3> _posti = new List<P3>(), _normali = new List<P3>();
        private readonly List<Rgba> _colori = new List<Rgba>();
        private readonly List<int> _triangoli = new List<int>();
        private readonly Stack<Matrice> _pila = new Stack<Matrice>();
        private Matrice _m = Matrice.Identita;

        /// <summary>
        /// Chi segue tutte e due le parti (T22): finche' e' acceso, i pezzi con il colore <see cref="Meta"/> si colorano a
        /// meta': la sinistra (x &lt; 0, vista dal davanti) di quel colore, la destra di <see cref="AltraMeta"/>.
        /// </summary>
        public Rgba? Meta { get; set; }
        public Rgba AltraMeta { get; set; }

        /// <summary>
        /// Legno intagliato (T70): quanto e' smussato lo spigolo di scatole, cilindri e sagome (0: spigolo vivo, come le
        /// persone). Un pezzo sottile si smussa meno; la faccia smussata porta l'alfa <see cref="Spigolo"/>, cosi' il
        /// materiale la mostra consumata, col legno sotto la vernice. Il pezzo non diventa mai piu' largo.
        /// </summary>
        public float Smusso { get; set; }

        /// <summary>Il colore del taglio delle sagome (legno nudo): se manca, il fianco ha il colore della faccia.</summary>
        public Rgba? Taglio { get; set; }

        /// <summary>L'alfa dei vertici dice al materiale che cosa sono: 1 vernice opaca, 0.5 vernice lucida, 0.75 liscio senza venature, 0 spigolo consumato.</summary>
        public const float Spigolo = 0f, Lucido = 0.5f, Liscio = 0.75f;

        /// <summary>Sotto questa misura lo smusso non si vede: non si fa.</summary>
        private const float SmussoMinimo = 0.004f;

        private static Rgba Consumato(Rgba c) => new Rgba(c.R, c.G, c.B, Spigolo);

        /// <summary>Entra in un gruppo spostato, ruotato e scalato rispetto a quello di adesso.</summary>
        public void Spingi(Matrice m)
        {
            _pila.Push(_m);
            _m = _m * m;
        }

        public void Spingi(float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f, float sx = 1f, float sy = 1f, float sz = 1f) =>
            Spingi(Matrice.Trs(x, y, z, rx, ry, rz, sx, sy, sz));

        public void Togli() => _m = _pila.Pop();

        // ---------- i pezzi

        /// <summary>Una scatola con la base a y (come <c>geoBox</c> della bozza, senza lo smusso: lo fanno luce e venature).</summary>
        public void Scatola(float w, float h, float d, Rgba c, float x = 0f, float y = 0f, float z = 0f, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            Matrice m = _m * Matrice.Trs(x, y, z, rx, ry, rz);
            float a = w / 2f, b = d / 2f;
            float s = Math.Min(Smusso, 0.24f * Math.Min(w, Math.Min(h, d)));
            if (s >= SmussoMinimo)
            {
                ScatolaSmussata(m, a, h, b, s, c);
                return;
            }

            var v = new P3[8];
            for (int i = 0; i < 8; i++) v[i] = new P3((i & 1) == 0 ? -a : a, (i & 2) == 0 ? 0f : h, (i & 4) == 0 ? -b : b);
            Faccia(m, c, v[0], v[1], v[3], v[2], new P3(0, 0, -1));
            Faccia(m, c, v[4], v[5], v[7], v[6], new P3(0, 0, 1));
            Faccia(m, c, v[0], v[4], v[6], v[2], new P3(-1, 0, 0));
            Faccia(m, c, v[1], v[5], v[7], v[3], new P3(1, 0, 0));
            Faccia(m, c, v[0], v[1], v[5], v[4], new P3(0, -1, 0));
            Faccia(m, c, v[2], v[3], v[7], v[6], new P3(0, 1, 0));
        }

        /// <summary>
        /// La scatola con gli spigoli smussati: sei facce rientrate, dodici spigoli e otto angoli. Sugli spigoli le normali
        /// sono quelle delle facce vicine: la luce ci gira sopra come su un bordo carteggiato.
        /// </summary>
        private void ScatolaSmussata(Matrice m, float a, float h, float b, float s, Rgba c)
        {
            Rgba bordo = Consumato(c);
            float mh = h / 2f;
            var mezzi = new[] { a, mh, b };
            // Il punto dell'angolo (segni sx, sy, sz) sulla faccia dell'asse k: pieno su quell'asse, rientrato sugli altri due.
            P3 V(int k, int sx, int sy, int sz) =>
                new P3(sx * (mezzi[0] - (k == 0 ? 0f : s)), mh + sy * (mezzi[1] - (k == 1 ? 0f : s)), sz * (mezzi[2] - (k == 2 ? 0f : s)));
            P3 N(int k, int g) => new P3(k == 0 ? g : 0f, k == 1 ? g : 0f, k == 2 ? g : 0f);

            foreach (int g in new[] { -1, 1 })
            {
                Faccia(m, c, V(0, g, -1, -1), V(0, g, 1, -1), V(0, g, 1, 1), V(0, g, -1, 1), N(0, g));
                Faccia(m, c, V(1, -1, g, -1), V(1, 1, g, -1), V(1, 1, g, 1), V(1, -1, g, 1), N(1, g));
                Faccia(m, c, V(2, -1, -1, g), V(2, 1, -1, g), V(2, 1, 1, g), V(2, -1, 1, g), N(2, g));
                foreach (int k in new[] { -1, 1 })
                {
                    // Spigoli lungo x (facce y e z), lungo y (x e z), lungo z (x e y).
                    Quad(m, bordo, V(1, -1, g, k), V(1, 1, g, k), V(2, 1, g, k), V(2, -1, g, k), N(1, g), N(1, g), N(2, k), N(2, k));
                    Quad(m, bordo, V(0, g, -1, k), V(0, g, 1, k), V(2, g, 1, k), V(2, g, -1, k), N(0, g), N(0, g), N(2, k), N(2, k));
                    Quad(m, bordo, V(0, g, k, -1), V(0, g, k, 1), V(1, g, k, 1), V(1, g, k, -1), N(0, g), N(0, g), N(1, k), N(1, k));
                    foreach (int j in new[] { -1, 1 })
                        Tri(m, bordo, V(0, g, k, j), V(1, g, k, j), V(2, g, k, j), N(0, g), N(1, k), N(2, j));
                }
            }
        }

        /// <summary>Un cilindro (o tronco di cono) con la base a y: <paramref name="sopra"/> e' il raggio in alto, come nella bozza.</summary>
        public void Cilindro(float sopra, float sotto, float h, Rgba c, float x = 0f, float y = 0f, float z = 0f, int n = 16,
            float rx = 0f, float ry = 0f, float rz = 0f)
        {
            Matrice m = _m * Matrice.Trs(x, y, z, rx, ry, rz);
            float pendenza = (sotto - sopra) / Math.Max(h, 1e-5f);
            float s = Math.Min(Smusso, 0.24f * Math.Min(h, 2f * Math.Max(sopra, sotto)));
            if (s >= SmussoMinimo)
            {
                CilindroSmussato(m, sopra, sotto, h, s, c, n);
                return;
            }

            for (int i = 0; i < n; i++)
            {
                float t0 = (float)(2 * Math.PI * i / n), t1 = (float)(2 * Math.PI * (i + 1) / n);
                P3 d0 = new P3((float)Math.Sin(t0), 0f, (float)Math.Cos(t0)), d1 = new P3((float)Math.Sin(t1), 0f, (float)Math.Cos(t1));
                P3 n0 = new P3(d0.X, pendenza, d0.Z).Normale, n1 = new P3(d1.X, pendenza, d1.Z).Normale;
                P3 a0 = d0 * sotto, a1 = d1 * sotto, b0 = d0 * sopra + new P3(0, h, 0), b1 = d1 * sopra + new P3(0, h, 0);
                Quad(m, c, a0, a1, b1, b0, n0, n1, n1, n0);
                if (sopra > 0f) Tri(m, c, new P3(0, h, 0), b0, b1, new P3(0, 1, 0), new P3(0, 1, 0), new P3(0, 1, 0));
                if (sotto > 0f) Tri(m, c, new P3(0, 0, 0), a1, a0, new P3(0, -1, 0), new P3(0, -1, 0), new P3(0, -1, 0));
            }
        }

        /// <summary>Il cilindro con i due bordi smussati (un raggio piu' piccolo dello smusso resta a punta).</summary>
        private void CilindroSmussato(Matrice m, float sopra, float sotto, float h, float s, Rgba c, int n)
        {
            Rgba bordo = Consumato(c);
            float su = sopra > 2f * s ? s : 0f, giu = sotto > 2f * s ? s : 0f;
            float pendenza = (sotto - sopra) / Math.Max(h, 1e-5f);
            // Il fianco comincia e finisce uno smusso piu' in la', sulla stessa retta: il pezzo non si allarga.
            float r0 = sotto + (sopra - sotto) * giu / h, r1 = sopra + (sotto - sopra) * su / h;
            P3 alto = new P3(0, 1, 0), basso = new P3(0, -1, 0);
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)(2 * Math.PI * i / n), t1 = (float)(2 * Math.PI * (i + 1) / n);
                P3 d0 = new P3((float)Math.Sin(t0), 0f, (float)Math.Cos(t0)), d1 = new P3((float)Math.Sin(t1), 0f, (float)Math.Cos(t1));
                P3 n0 = new P3(d0.X, pendenza, d0.Z).Normale, n1 = new P3(d1.X, pendenza, d1.Z).Normale;
                P3 A(P3 d, float r, float y) => d * r + new P3(0, y, 0);
                Quad(m, c, A(d0, r0, giu), A(d1, r0, giu), A(d1, r1, h - su), A(d0, r1, h - su), n0, n1, n1, n0);
                if (su > 0f) Quad(m, bordo, A(d0, r1, h - su), A(d1, r1, h - su), A(d1, sopra - su, h), A(d0, sopra - su, h), n0, n1, alto, alto);
                if (giu > 0f) Quad(m, bordo, A(d0, r0, giu), A(d1, r0, giu), A(d1, sotto - giu, 0f), A(d0, sotto - giu, 0f), n0, n1, basso, basso);
                if (sopra > 0f) Tri(m, c, new P3(0, h, 0), A(d0, sopra - su, h), A(d1, sopra - su, h), alto, alto, alto);
                if (sotto > 0f) Tri(m, c, new P3(0, 0, 0), A(d1, sotto - giu, 0f), A(d0, sotto - giu, 0f), basso, basso, basso);
            }
        }

        /// <summary>Una sfera (schiacciata con la scala), centrata: <paramref name="n"/> spicchi, <paramref name="m"/> fasce.</summary>
        public void Palla(float r, Rgba c, float x = 0f, float y = 0f, float z = 0f, int n = 12, int m = 9,
            float sx = 1f, float sy = 1f, float sz = 1f, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            Matrice mat = _m * Matrice.Trs(x, y, z, rx, ry, rz, sx, sy, sz);
            for (int j = 0; j < m; j++)
            {
                float v0 = (float)(Math.PI * j / m), v1 = (float)(Math.PI * (j + 1) / m);
                for (int i = 0; i < n; i++)
                {
                    float u0 = (float)(2 * Math.PI * i / n), u1 = (float)(2 * Math.PI * (i + 1) / n);
                    P3 p00 = Sfera(u0, v0), p10 = Sfera(u1, v0), p11 = Sfera(u1, v1), p01 = Sfera(u0, v1);
                    if (j == 0) Tri(mat, c, p00 * r, p11 * r, p01 * r, p00, p11, p01);
                    else if (j == m - 1) Tri(mat, c, p00 * r, p10 * r, p11 * r, p00, p10, p11);
                    else Quad(mat, c, p00 * r, p10 * r, p11 * r, p01 * r, p00, p10, p11, p01);
                }
            }
        }

        private static P3 Sfera(float u, float v) =>
            new P3((float)(-Math.Cos(u) * Math.Sin(v)), (float)Math.Cos(v), (float)(Math.Sin(u) * Math.Sin(v)));

        /// <summary>Un profilo tornito intorno all'asse y: coppie (raggio, altezza), come <c>tornio</c> della bozza.</summary>
        public void Tornio(IReadOnlyList<(float R, float Y)> profilo, Rgba c, float x = 0f, float y = 0f, float z = 0f, int n = 16,
            float rx = 0f, float ry = 0f, float rz = 0f)
        {
            Matrice m = _m * Matrice.Trs(x, y, z, rx, ry, rz);
            int k = profilo.Count;
            var normali2 = new (float R, float Y)[k];
            for (int i = 0; i < k; i++)
            {
                // La normale del profilo: perpendicolare alla tangente (media dei due tratti vicini), verso fuori.
                (float r0, float y0) = profilo[Math.Max(0, i - 1)];
                (float r1, float y1) = profilo[Math.Min(k - 1, i + 1)];
                float dr = r1 - r0, dy = y1 - y0, l = (float)Math.Sqrt(dr * dr + dy * dy);
                normali2[i] = l > 1e-6f ? (dy / l, -dr / l) : (1f, 0f);
            }

            for (int s = 0; s < n; s++)
            {
                float a0 = (float)(2 * Math.PI * s / n), a1 = (float)(2 * Math.PI * (s + 1) / n);
                float s0 = (float)Math.Sin(a0), c0 = (float)Math.Cos(a0), s1 = (float)Math.Sin(a1), c1 = (float)Math.Cos(a1);
                for (int i = 0; i < k - 1; i++)
                {
                    (float ra, float ya) = profilo[i];
                    (float rb, float yb) = profilo[i + 1];
                    (float na, float nya) = normali2[i];
                    (float nb, float nyb) = normali2[i + 1];
                    Quad(m, c, new P3(ra * s0, ya, ra * c0), new P3(ra * s1, ya, ra * c1), new P3(rb * s1, yb, rb * c1), new P3(rb * s0, yb, rb * c0),
                        new P3(na * s0, nya, na * c0), new P3(na * s1, nya, na * c1), new P3(nb * s1, nyb, nb * c1), new P3(nb * s0, nyb, nb * c0));
                }
            }
        }

        /// <summary>
        /// Una sagoma piatta estrusa lungo z, centrata sullo spessore (come <c>forma</c> della bozza): la faccia davanti
        /// guarda +z. I punti sono in senso qualsiasi; la sagoma puo' essere concava, non avere buchi.
        /// </summary>
        public void Sagoma(IReadOnlyList<(float X, float Y)> punti, float spessore, Rgba c, float x = 0f, float y = 0f, float z = 0f,
            float rx = 0f, float ry = 0f, float rz = 0f, float scala = 1f)
        {
            Matrice m = _m * Matrice.Trs(x, y, z, rx, ry, rz, scala, scala, 1f);
            List<(float X, float Y)> p = Pulisci(punti);
            if (p.Count < 3) return;
            float mezzo = spessore / 2f;
            float s = Math.Min(Smusso / Math.Max(scala, 1e-3f), 0.3f * spessore);
            List<(float X, float Y)> f = s >= SmussoMinimo ? Rientrata(p, ref s) : null;
            Rgba fianco = Taglio ?? c;
            if (f == null) { f = p; s = 0f; }
            List<int> tri = Orecchie(f);
            for (int i = 0; i < tri.Count; i += 3)
            {
                (float ax, float ay) = f[tri[i]];
                (float bx, float by) = f[tri[i + 1]];
                (float cx, float cy) = f[tri[i + 2]];
                Tri(m, c, new P3(ax, ay, mezzo), new P3(bx, by, mezzo), new P3(cx, cy, mezzo), new P3(0, 0, 1), new P3(0, 0, 1), new P3(0, 0, 1));
                Tri(m, c, new P3(ax, ay, -mezzo), new P3(cx, cy, -mezzo), new P3(bx, by, -mezzo), new P3(0, 0, -1), new P3(0, 0, -1), new P3(0, 0, -1));
            }

            bool antiorario = Area(p) > 0f;
            P3 Fianco(int i)
            {
                (float ax, float ay) = p[(i + p.Count) % p.Count];
                (float bx, float by) = p[(i + 1) % p.Count];
                float dx = bx - ax, dy = by - ay;
                return antiorario ? new P3(dy, -dx, 0f).Normale : new P3(-dy, dx, 0f).Normale;
            }

            // Una curva tagliata col seghetto e' liscia: dove due lati quasi si continuano la normale e' quella di mezzo.
            P3 Liscia(P3 qui, P3 vicino) => s > 0f && P3.Punto(qui, vicino) > 0.8f ? (qui + vicino).Normale : qui;
            float taglio = mezzo - s;
            Rgba bordo = Consumato(c);
            P3 su = new P3(0, 0, 1), giu = new P3(0, 0, -1);
            for (int i = 0; i < p.Count; i++)
            {
                (float ax, float ay) = p[i];
                (float bx, float by) = p[(i + 1) % p.Count];
                P3 fuori = Fianco(i), na = Liscia(fuori, Fianco(i - 1)), nb = Liscia(fuori, Fianco(i + 1));
                Quad(m, fianco, new P3(ax, ay, -taglio), new P3(bx, by, -taglio), new P3(bx, by, taglio), new P3(ax, ay, taglio), na, nb, nb, na);
                if (s <= 0f) continue;
                (float cx, float cy) = f[i];
                (float dx, float dy) = f[(i + 1) % f.Count];
                Quad(m, bordo, new P3(ax, ay, taglio), new P3(bx, by, taglio), new P3(dx, dy, mezzo), new P3(cx, cy, mezzo), na, nb, su, su);
                Quad(m, bordo, new P3(ax, ay, -taglio), new P3(bx, by, -taglio), new P3(dx, dy, -mezzo), new P3(cx, cy, -mezzo), na, nb, giu, giu);
            }
        }

        /// <summary>
        /// La faccia di una sagoma smussata: il contorno rientrato di <paramref name="s"/>, un punto per punto. Se il pezzo e'
        /// troppo stretto lo smusso si dimezza; se non ci sta proprio, niente (null).
        /// </summary>
        private static List<(float X, float Y)> Rientrata(List<(float X, float Y)> p, ref float s)
        {
            for (int prova = 0; prova < 3; prova++, s /= 2f)
            {
                List<(float X, float Y)> f = Allarga(p, -s);
                if (f.Count != p.Count) return null;
                bool regge = Area(f) * Area(p) > 0f && Math.Abs(Area(f)) < Math.Abs(Area(p));
                for (int i = 0; i < p.Count && regge; i++)
                {
                    int j = (i + 1) % p.Count;
                    // Ogni lato resta girato come prima: se si rovescia, lo smusso ha mangiato il pezzo.
                    float dx = p[j].X - p[i].X, dy = p[j].Y - p[i].Y;
                    if ((f[j].X - f[i].X) * dx + (f[j].Y - f[i].Y) * dy <= 0f) regge = false;
                }

                if (regge) return f;
            }

            return null;
        }

        /// <summary>Un anello (toro) nel piano xy, da 0 a <paramref name="arco"/> radianti, come <c>anello</c> della bozza.</summary>
        public void Anello(float r, float t, Rgba c, float x = 0f, float y = 0f, float z = 0f, float arco = (float)(2 * Math.PI),
            float rx = 0f, float ry = 0f, float rz = 0f, int giri = 20, int lati = 8)
        {
            Matrice m = _m * Matrice.Trs(x, y, z, rx, ry, rz);
            for (int j = 0; j < giri; j++)
            {
                float u0 = arco * j / giri, u1 = arco * (j + 1) / giri;
                for (int i = 0; i < lati; i++)
                {
                    float v0 = (float)(2 * Math.PI * i / lati), v1 = (float)(2 * Math.PI * (i + 1) / lati);
                    P3 n00 = Toro(u0, v0), n10 = Toro(u1, v0), n11 = Toro(u1, v1), n01 = Toro(u0, v1);
                    Quad(m, c, SulToro(r, t, u0, v0), SulToro(r, t, u1, v0), SulToro(r, t, u1, v1), SulToro(r, t, u0, v1), n00, n10, n11, n01);
                }
            }
        }

        private static P3 Toro(float u, float v) =>
            new P3((float)(Math.Cos(v) * Math.Cos(u)), (float)(Math.Cos(v) * Math.Sin(u)), (float)Math.Sin(v));

        private static P3 SulToro(float r, float t, float u, float v) =>
            new P3((float)((r + t * Math.Cos(v)) * Math.Cos(u)), (float)((r + t * Math.Cos(v)) * Math.Sin(u)), (float)(t * Math.Sin(v)));

        // ---------- le sagome: aiuti per curve e cerchi

        public static List<(float X, float Y)> Cerchio(float r, float cx = 0f, float cy = 0f, int n = 20)
        {
            var p = new List<(float, float)>(n);
            for (int i = 0; i < n; i++)
            {
                double a = 2 * Math.PI * i / n;
                p.Add((cx + (float)(Math.Cos(a) * r), cy + (float)(Math.Sin(a) * r)));
            }

            return p;
        }

        /// <summary>Una curva di Bezier quadratica da <paramref name="da"/> (escluso) a <paramref name="a"/>, aggiunta in coda.</summary>
        public static void Quadratica(List<(float X, float Y)> p, (float X, float Y) da, (float X, float Y) ctrl, (float X, float Y) a, int passi = 8)
        {
            for (int i = 1; i <= passi; i++)
            {
                float t = (float)i / passi, u = 1f - t;
                p.Add((u * u * da.X + 2 * u * t * ctrl.X + t * t * a.X, u * u * da.Y + 2 * u * t * ctrl.Y + t * t * a.Y));
            }
        }

        /// <summary>Una curva di Bezier cubica da <paramref name="da"/> (escluso) a <paramref name="a"/>, aggiunta in coda.</summary>
        public static void Cubica(List<(float X, float Y)> p, (float X, float Y) da, (float X, float Y) c1, (float X, float Y) c2, (float X, float Y) a, int passi = 10)
        {
            for (int i = 1; i <= passi; i++)
            {
                float t = (float)i / passi, u = 1f - t;
                float k0 = u * u * u, k1 = 3 * u * u * t, k2 = 3 * u * t * t, k3 = t * t * t;
                p.Add((k0 * da.X + k1 * c1.X + k2 * c2.X + k3 * a.X, k0 * da.Y + k1 * c1.Y + k2 * c2.Y + k3 * a.Y));
            }
        }

        /// <summary>Un arco spesso come sagoma: raggio di mezzo, spessore, da un angolo all'altro (radianti).</summary>
        public static List<(float X, float Y)> Arco(float r, float spessore, float da, float a, float cx = 0f, float cy = 0f, int passi = 14)
        {
            var p = new List<(float, float)>();
            float fuori = r + spessore / 2f, dentro = Math.Max(0f, r - spessore / 2f);
            for (int i = 0; i <= passi; i++)
            {
                double t = da + (a - da) * i / passi;
                p.Add((cx + (float)(Math.Cos(t) * fuori), cy + (float)(Math.Sin(t) * fuori)));
            }

            for (int i = passi; i >= 0; i--)
            {
                double t = da + (a - da) * i / passi;
                p.Add((cx + (float)(Math.Cos(t) * dentro), cy + (float)(Math.Sin(t) * dentro)));
            }

            return p;
        }

        /// <summary>Una sagoma girata di <paramref name="angolo"/> radianti intorno all'origine e spostata.</summary>
        public static List<(float X, float Y)> Gira(IEnumerable<(float X, float Y)> punti, float angolo, float dx = 0f, float dy = 0f)
        {
            float c = (float)Math.Cos(angolo), s = (float)Math.Sin(angolo);
            var p = new List<(float, float)>();
            foreach ((float x, float y) in punti) p.Add((x * c - y * s + dx, x * s + y * c + dy));
            return p;
        }

        /// <summary>
        /// La sagoma allargata di <paramref name="d"/> tutto intorno (punte tagliate): il bordo scuro dei simboli. Per sagome
        /// semplici, anche concave.
        /// </summary>
        public static List<(float X, float Y)> Allarga(IReadOnlyList<(float X, float Y)> punti, float d)
        {
            List<(float X, float Y)> p = Pulisci(punti);
            int n = p.Count;
            var fuori = new List<(float, float)>(n);
            if (n < 3) return fuori;
            float verso = Area(p) > 0f ? 1f : -1f;
            for (int i = 0; i < n; i++)
            {
                (float px, float py) = p[(i + n - 1) % n];
                (float cx, float cy) = p[i];
                (float nx, float ny) = p[(i + 1) % n];
                // Normali dei due lati, verso fuori.
                (float ax, float ay) = Fuori(px, py, cx, cy, verso);
                (float bx, float by) = Fuori(cx, cy, nx, ny, verso);
                float mx = ax + bx, my = ay + by, l = (float)Math.Sqrt(mx * mx + my * my);
                if (l < 1e-5f) { fuori.Add((cx + ax * d, cy + ay * d)); continue; }
                mx /= l;
                my /= l;
                float coseno = mx * ax + my * ay;
                float k = d / Math.Max(coseno, 0.5f); // punta tagliata oltre 2 volte lo spessore
                fuori.Add((cx + mx * k, cy + my * k));
            }

            return fuori;
        }

        private static (float, float) Fuori(float ax, float ay, float bx, float by, float verso)
        {
            float dx = bx - ax, dy = by - ay, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-6f) return (0f, 0f);
            return (dy / l * verso, -dx / l * verso);
        }

        // ---------- la forma finita

        /// <summary>
        /// La forma nelle coordinate di Unity: z rovesciata (il davanti della bozza, +z, diventa -z, verso la telecamera)
        /// e i triangoli girati di conseguenza.
        /// </summary>
        public Forma Finisci()
        {
            var f = new Forma();
            for (int i = 0; i < _posti.Count; i++)
            {
                f.Posti.Add(new P3(_posti[i].X, _posti[i].Y, -_posti[i].Z));
                f.Normali.Add(new P3(_normali[i].X, _normali[i].Y, -_normali[i].Z));
                f.Colori.Add(_colori[i]);
            }

            for (int i = 0; i < _triangoli.Count; i += 3)
            {
                f.Triangoli.Add(_triangoli[i]);
                f.Triangoli.Add(_triangoli[i + 2]);
                f.Triangoli.Add(_triangoli[i + 1]);
            }

            return f;
        }

        // ---------- dentro

        private void Faccia(Matrice m, Rgba c, P3 a, P3 b, P3 cc, P3 d, P3 n) => Quad(m, c, a, b, cc, d, n, n, n, n);

        private void Quad(Matrice m, Rgba c, P3 a, P3 b, P3 cc, P3 d, P3 na, P3 nb, P3 nc, P3 nd)
        {
            Tri(m, c, a, b, cc, na, nb, nc);
            Tri(m, c, a, cc, d, na, nc, nd);
        }

        /// <summary>
        /// Un triangolo: posti e normali passano per la matrice; il verso si sceglie dalla normale (la faccia guarda dove
        /// guardano le normali), cosi' i pezzi non si preoccupano dell'ordine dei punti.
        /// </summary>
        private void Tri(Matrice m, Rgba c, P3 a, P3 b, P3 cc, P3 na, P3 nb, P3 nc)
        {
            P3 pa = m.Punto(a), pb = m.Punto(b), pc = m.Punto(cc);
            P3 croce = P3.Croce(pb - pa, pc - pa);
            if (croce.Lunghezza < 1e-9f) return;
            P3 qa = m.Normale(na), qb = m.Normale(nb), qc = m.Normale(nc);
            bool dritto = P3.Punto(croce, qa + qb + qc) >= 0f;
            P3 faccia = croce.Normale * (dritto ? 1f : -1f);

            Rgba colore = c;
            if (Meta.HasValue && c.Equals(Meta.Value) && (pa.X + pb.X + pc.X) / 3f >= 0f) colore = AltraMeta;

            int i = _posti.Count;
            _posti.Add(pa); _posti.Add(pb); _posti.Add(pc);
            _normali.Add(VersoFuori(qa, faccia)); _normali.Add(VersoFuori(qb, faccia)); _normali.Add(VersoFuori(qc, faccia));
            _colori.Add(colore); _colori.Add(colore); _colori.Add(colore);
            _triangoli.Add(i);
            _triangoli.Add(dritto ? i + 1 : i + 2);
            _triangoli.Add(dritto ? i + 2 : i + 1);
        }

        /// <summary>
        /// T70: una normale di uno spigolo smussato puo' finire appena dietro la faccia quando il pezzo e' schiacciato
        /// (scala non uniforme): si raddrizza verso la faccia quanto basta, cosi' la luce non ci entra da dietro.
        /// </summary>
        private static P3 VersoFuori(P3 n, P3 faccia)
        {
            float d = P3.Punto(n, faccia);
            return d >= 0.02f ? n : (n + faccia * (0.1f - d)).Normale;
        }

        private static List<(float X, float Y)> Pulisci(IReadOnlyList<(float X, float Y)> punti)
        {
            var p = new List<(float X, float Y)>();
            foreach ((float x, float y) in punti)
            {
                if (p.Count > 0 && Math.Abs(p[p.Count - 1].X - x) < 1e-5f && Math.Abs(p[p.Count - 1].Y - y) < 1e-5f) continue;
                p.Add((x, y));
            }

            while (p.Count > 1 && Math.Abs(p[0].X - p[p.Count - 1].X) < 1e-5f && Math.Abs(p[0].Y - p[p.Count - 1].Y) < 1e-5f)
                p.RemoveAt(p.Count - 1);
            return p;
        }

        public static float Area(IReadOnlyList<(float X, float Y)> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                (float x0, float y0) = p[i];
                (float x1, float y1) = p[(i + 1) % p.Count];
                a += x0 * y1 - x1 * y0;
            }

            return a / 2f;
        }

        /// <summary>Triangoli di un poligono semplice, con il metodo delle orecchie.</summary>
        public static List<int> Orecchie(IReadOnlyList<(float X, float Y)> p)
        {
            var tri = new List<int>();
            int n = p.Count;
            var resto = new List<int>(n);
            for (int i = 0; i < n; i++) resto.Add(i);
            if (Area(p) < 0f) resto.Reverse();

            int guardia = 0;
            while (resto.Count > 3 && guardia++ < 10000)
            {
                bool tagliata = false;
                for (int i = 0; i < resto.Count; i++)
                {
                    int a = resto[(i + resto.Count - 1) % resto.Count], b = resto[i], c = resto[(i + 1) % resto.Count];
                    if (Giro(p[a], p[b], p[c]) <= 1e-9f) continue; // concavo
                    bool dentro = false;
                    foreach (int k in resto)
                    {
                        if (k == a || k == b || k == c) continue;
                        if (Dentro(p[k], p[a], p[b], p[c])) { dentro = true; break; }
                    }

                    if (dentro) continue;
                    tri.Add(a); tri.Add(b); tri.Add(c);
                    resto.RemoveAt(i);
                    tagliata = true;
                    break;
                }

                if (!tagliata)
                {
                    // Sagoma storta (punti quasi allineati): si chiude a ventaglio.
                    for (int i = 1; i < resto.Count - 1; i++) { tri.Add(resto[0]); tri.Add(resto[i]); tri.Add(resto[i + 1]); }
                    return tri;
                }
            }

            if (resto.Count == 3) { tri.Add(resto[0]); tri.Add(resto[1]); tri.Add(resto[2]); }
            return tri;
        }

        private static float Giro((float X, float Y) a, (float X, float Y) b, (float X, float Y) c) =>
            (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

        private static bool Dentro((float X, float Y) p, (float X, float Y) a, (float X, float Y) b, (float X, float Y) c) =>
            Giro(a, b, p) >= 0f && Giro(b, c, p) >= 0f && Giro(c, a, p) >= 0f;
    }
}
