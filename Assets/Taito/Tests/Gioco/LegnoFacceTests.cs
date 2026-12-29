using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Gioco;
using Taito.Simulazione;

namespace Taito.Tests.Gioco
{
    /// <summary>
    /// Paese di legno, correzioni: le facce dei pezzi guardano fuori in ogni rotazione, nessuna coppia di facce visibili di
    /// colore diverso sullo stesso piano (lo sfarfallio con lo zoom), e quello che sta sul prato, sulle strade e sul tavolo
    /// e' appoggiato. Solo cose pubbliche e calcoli fuori da Unity: girano anche in Unity.
    /// </summary>
    public sealed class LegnoFacceTests
    {
        // ---------------------------------------------------------------- geometria dei triangoli

        private readonly struct Tri
        {
            public Tri(P3 a, P3 b, P3 c, P3 na, P3 nb, P3 nc, Rgba colore, int pezzo)
            {
                A = a; B = b; C = c; Na = na; Nb = nb; Nc = nc; Colore = colore; Pezzo = pezzo;
            }

            public P3 A { get; }
            public P3 B { get; }
            public P3 C { get; }
            public P3 Na { get; }
            public P3 Nb { get; }
            public P3 Nc { get; }
            public Rgba Colore { get; }
            public int Pezzo { get; }

            /// <summary>La normale della faccia dal verso dei punti: in Unity la faccia che si vede e' quella dove punta.</summary>
            public P3 Faccia => P3.Croce(B - A, C - A);

            public P3 Centro => (A + B + C) * (1f / 3f);
        }

        private static List<Tri> Triangoli(Forma f, P3 spostamento, int pezzo = 0)
        {
            var t = new List<Tri>(f.Triangoli.Count / 3);
            for (int i = 0; i < f.Triangoli.Count; i += 3)
            {
                int a = f.Triangoli[i], b = f.Triangoli[i + 1], c = f.Triangoli[i + 2];
                t.Add(new Tri(f.Posti[a] + spostamento, f.Posti[b] + spostamento, f.Posti[c] + spostamento, f.Normali[a], f.Normali[b], f.Normali[c],
                    f.Colori[a], pezzo));
            }

            return t;
        }

        /// <summary>Quante volte un raggio da <paramref name="o"/> lungo <paramref name="d"/> attraversa i triangoli (Moller-Trumbore).</summary>
        private static int Attraversa(IEnumerable<Tri> tri, double[] o, double[] d)
        {
            int n = 0;
            foreach (Tri t in tri)
                if (Colpo(t, o, d, out _)) n++;
            return n;
        }

        private static bool Colpo(Tri t, double[] o, double[] d, out double dist)
        {
            dist = 0;
            double[] a = { t.A.X, t.A.Y, t.A.Z }, b = { t.B.X, t.B.Y, t.B.Z }, c = { t.C.X, t.C.Y, t.C.Z };
            double[] e1 = { b[0] - a[0], b[1] - a[1], b[2] - a[2] }, e2 = { c[0] - a[0], c[1] - a[1], c[2] - a[2] };
            double[] p = Croce(d, e2);
            double det = e1[0] * p[0] + e1[1] * p[1] + e1[2] * p[2];
            if (Math.Abs(det) < 1e-14) return false;
            double inv = 1.0 / det;
            double[] s = { o[0] - a[0], o[1] - a[1], o[2] - a[2] };
            double u = (s[0] * p[0] + s[1] * p[1] + s[2] * p[2]) * inv;
            if (u < 0 || u > 1) return false;
            double[] q = Croce(s, e1);
            double v = (d[0] * q[0] + d[1] * q[1] + d[2] * q[2]) * inv;
            if (v < 0 || u + v > 1) return false;
            dist = (e2[0] * q[0] + e2[1] * q[1] + e2[2] * q[2]) * inv;
            return dist > 0;
        }

        private static double[] Croce(double[] a, double[] b) =>
            new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };

        // Una direzione storta, per non passare sugli spigoli.
        private static readonly double[] Storta = Normalizza(new[] { 0.3127, 0.8123, 0.4918 });

        private static double[] Normalizza(double[] v)
        {
            double l = Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
            return new[] { v[0] / l, v[1] / l, v[2] / l };
        }

        private static bool Dentro(IEnumerable<Tri> pezzo, P3 p) => Attraversa(pezzo, new double[] { p.X, p.Y, p.Z }, Storta) % 2 == 1;

        // ---------------------------------------------------------------- 1. le normali in ogni rotazione

        private static readonly Rgba Grigio = Rgba.Hex(0x9C6A3A);

        private static IEnumerable<(string Nome, Action<Legnaiolo> Fai)> Pezzi()
        {
            yield return ("scatola", l => l.Scatola(0.4f, 0.3f, 0.2f, Grigio));
            yield return ("cilindro", l => l.Cilindro(0.1f, 0.15f, 0.3f, Grigio));
            yield return ("cono", l => l.Cilindro(0f, 0.15f, 0.3f, Grigio));
            yield return ("palla", l => l.Palla(0.2f, Grigio, sx: 1.3f, sy: 0.8f));
            yield return ("tornio", l => l.Tornio(new List<(float, float)> { (0f, 0f), (0.1f, 0f), (0.15f, 0.1f), (0.08f, 0.2f), (0f, 0.25f) }, Grigio));
            yield return ("sagoma", l => l.Sagoma(new List<(float, float)> { (0f, 0f), (0.3f, 0f), (0.3f, 0.1f), (0.1f, 0.1f), (0.1f, 0.3f), (0f, 0.3f) }, 0.06f, Grigio));
            yield return ("sagoma tonda", l => l.Sagoma(Legnaiolo.Cerchio(0.15f), 0.05f, Grigio, scala: 1.2f));
            yield return ("arco", l => l.Sagoma(Legnaiolo.Arco(0.2f, 0.06f, 0.2f, 2.6f), 0.05f, Grigio));
            yield return ("anello", l => l.Anello(0.2f, 0.05f, Grigio));
            yield return ("scatola girata", l => l.Scatola(0.3f, 0.2f, 0.25f, Grigio, 0.1f, 0f, 0f, 0.7f, 1.3f, 0.4f));
            yield return ("cilindro girato", l => l.Cilindro(0.08f, 0.08f, 0.2f, Grigio, 0f, 0f, 0.1f, 12, rx: 1.57f, rz: 0.6f));

            // T70: gli stessi con lo spigolo smussato.
            yield return ("scatola smussata", l => { l.Smusso = 0.02f; l.Scatola(0.4f, 0.3f, 0.2f, Grigio); });
            yield return ("cilindro smussato", l => { l.Smusso = 0.02f; l.Cilindro(0.1f, 0.15f, 0.3f, Grigio); });
            yield return ("cono smussato", l => { l.Smusso = 0.02f; l.Cilindro(0f, 0.15f, 0.3f, Grigio); });
            yield return ("sagoma smussata", l => { l.Smusso = 0.015f; l.Sagoma(new List<(float, float)> { (0f, 0f), (0.3f, 0f), (0.3f, 0.1f), (0.1f, 0.1f), (0.1f, 0.3f), (0f, 0.3f) }, 0.06f, Grigio); });
            yield return ("fiamma", l => { l.Smusso = 0.009f; l.Sagoma(PezziIntagliati.Lingua(0.36f, 0.44f, 0.07f), 0.032f, Grigio); });
        }

        private static readonly float[] Angoli = { 0.4f, 1.1f, 1.57f, 2.5f };

        [Test]
        public void OgniFacciaGuardaFuoriInOgniRotazione()
        {
            var errori = new List<string>();
            foreach ((string nome, Action<Legnaiolo> fai) in Pezzi())
            foreach (int asse in new[] { 0, 1, 2 })
            foreach (float a in Angoli)
            foreach (bool annidato in new[] { false, true })
            {
                var l = new Legnaiolo();
                if (annidato) l.Spingi(0.3f, -0.2f, 0.5f, 0.3f, -0.5f, 0.2f, 1.3f, 0.8f, 1.6f);
                l.Spingi(0.1f, 0.2f, -0.1f, asse == 0 ? a : 0f, asse == 1 ? a : 0f, asse == 2 ? a : 0f, annidato ? 0.8f : 1f, annidato ? 1.25f : 1f, 1f);
                fai(l);
                l.Togli();
                if (annidato) l.Togli();
                List<Tri> tri = Triangoli(l.Finisci(), new P3(0, 0, 0));
                int rovesce = 0, normali = 0;
                foreach (Tri t in tri)
                {
                    P3 f = t.Faccia;
                    if (f.Lunghezza < 1e-7f) continue;
                    P3 n = f.Normale;
                    // La faccia vera: un passo fuori e' fuori dal pezzo, un passo dentro e' dentro.
                    float passo = 1e-3f;
                    bool fuori = !Dentro(tri, t.Centro + n * passo) && Dentro(tri, t.Centro - n * passo);
                    if (!fuori) rovesce++;
                    if (P3.Punto(t.Na, n) <= 0f || P3.Punto(t.Nb, n) <= 0f || P3.Punto(t.Nc, n) <= 0f) normali++;
                }

                if (rovesce > 0 || normali > 0)
                    errori.Add($"{nome}, asse {"xyz"[asse]}, {a} rad{(annidato ? ", annidato e scalato" : "")}: {rovesce} facce rovesce, {normali} normali dall'altra parte su {tri.Count}");
            }

            Assert.That(errori, Is.Empty, string.Join("\n", errori.Take(30)));
        }

        // ---------------------------------------------------------------- 2. facce sovrapposte sullo stesso piano

        private static string Hex(Rgba c) => $"#{(int)Math.Round(c.R * 255):X2}{(int)Math.Round(c.G * 255):X2}{(int)Math.Round(c.B * 255):X2}";

        private static bool Diverso(Rgba a, Rgba b) => Math.Abs(a.R - b.R) > 0.004f || Math.Abs(a.G - b.G) > 0.004f || Math.Abs(a.B - b.B) > 0.004f;

        /// <summary>
        /// Le coppie di triangoli di colore diverso che guardano dalla stessa parte, sullo stesso piano, e si coprono per un
        /// pezzo con area: la scheda grafica non sa quale disegnare e con lo zoom si vedono a strisce.
        /// </summary>
        private static List<string> Sovrapposte(List<Tri> tri, int massimo = 12)
        {
            var gruppi = new Dictionary<(int, int, int, long), List<int>>();
            var piani = new (P3 N, float D)[tri.Count];
            for (int i = 0; i < tri.Count; i++)
            {
                P3 f = tri[i].Faccia;
                if (f.Lunghezza < 1e-8f) { piani[i] = (new P3(0, 0, 0), 0f); continue; }
                P3 n = f.Normale;
                if (!Visibile(n)) { piani[i] = (new P3(0, 0, 0), 0f); continue; }
                float d = P3.Punto(n, tri[i].A);
                piani[i] = (n, d);
                var k = ((int)Math.Round(n.X * 200), (int)Math.Round(n.Y * 200), (int)Math.Round(n.Z * 200), (long)Math.Round(d * 500));
                if (!gruppi.TryGetValue(k, out List<int> g)) gruppi[k] = g = new List<int>();
                g.Add(i);
            }

            var trovate = new List<string>();
            foreach (var kv in gruppi)
            {
                // Anche il gruppo vicino per d (gli arrotondamenti al bordo).
                var vicini = new List<int>(kv.Value);
                var k2 = (kv.Key.Item1, kv.Key.Item2, kv.Key.Item3, kv.Key.Item4 + 1);
                if (gruppi.TryGetValue(k2, out List<int> sopra)) vicini.AddRange(sopra);
                List<int> g = kv.Value;
                for (int x = 0; x < g.Count; x++)
                for (int y = 0; y < vicini.Count; y++)
                {
                    int i = g[x], j = vicini[y];
                    if (j <= i && y < g.Count) continue;
                    if (i == j) continue;
                    if (!Diverso(tri[i].Colore, tri[j].Colore)) continue;
                    if (P3.Punto(piani[i].N, piani[j].N) < 0.99995f || Math.Abs(piani[i].D - piani[j].D) > 2e-4f) continue;
                    float area = AreaComune(tri[i], tri[j], piani[i].N);
                    if (area < 1e-6f) continue;
                    trovate.Add($"{tri[i].Centro} {Hex(tri[i].Colore)} e {tri[j].Centro} {Hex(tri[j].Colore)}, normale {piani[i].N}, area {area:0.######}");
                    if (trovate.Count >= massimo) return trovate;
                }
            }

            return trovate;
        }

        /// <summary>
        /// Una faccia che la telecamera (inclinata di 30 gradi come Telecamera.Inclinazione, girata in qualunque verso:
        /// persone e simboli si girano) puo' vedere: quelle rivolte in giu' non si vedono mai.
        /// </summary>
        private static bool Visibile(P3 n)
        {
            double a = 30.0 * Math.PI / 180.0;
            return n.Y * Math.Sin(a) + Math.Sqrt(n.X * n.X + n.Z * n.Z) * Math.Cos(a) > 0.01;
        }

        /// <summary>L'area comune di due triangoli sullo stesso piano (ritaglio di Sutherland-Hodgman nel piano).</summary>
        private static float AreaComune(Tri s, Tri t, P3 n)
        {
            P3 u = Math.Abs(n.X) < 0.9f ? P3.Croce(n, new P3(1, 0, 0)).Normale : P3.Croce(n, new P3(0, 1, 0)).Normale;
            P3 v = P3.Croce(n, u);
            (double, double) Su(P3 p) => (P3.Punto(p, u), P3.Punto(p, v));
            var poligono = new List<(double X, double Y)> { Su(s.A), Su(s.B), Su(s.C) };
            var taglio = new List<(double X, double Y)> { Su(t.A), Su(t.B), Su(t.C) };
            if (Area(taglio) < 0) taglio.Reverse();
            for (int e = 0; e < 3 && poligono.Count > 0; e++)
            {
                (double X, double Y) p0 = taglio[e], p1 = taglio[(e + 1) % 3];
                bool Dentro2((double X, double Y) q) => (p1.X - p0.X) * (q.Y - p0.Y) - (p1.Y - p0.Y) * (q.X - p0.X) >= 0;
                var esce = new List<(double X, double Y)>();
                for (int i = 0; i < poligono.Count; i++)
                {
                    (double X, double Y) a = poligono[i], b = poligono[(i + 1) % poligono.Count];
                    bool da = Dentro2(a), db = Dentro2(b);
                    if (da) esce.Add(a);
                    if (da != db)
                    {
                        double ax = a.X - p0.X, ay = a.Y - p0.Y, bx = b.X - p0.X, by = b.Y - p0.Y, ex = p1.X - p0.X, ey = p1.Y - p0.Y;
                        double fa = ex * ay - ey * ax, fb = ex * by - ey * bx, k = fa / (fa - fb);
                        esce.Add((a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k));
                    }
                }

                poligono = esce;
            }

            return poligono.Count < 3 ? 0f : (float)Math.Abs(Area(poligono));
        }

        private static double Area(List<(double X, double Y)> p)
        {
            double a = 0;
            for (int i = 0; i < p.Count; i++) a += p[i].X * p[(i + 1) % p.Count].Y - p[(i + 1) % p.Count].X * p[i].Y;
            return a / 2;
        }

        private static P3 CentroIsolato(int id) => new P3((id % Rete.Lato - (Rete.Lato - 1) / 2f) * TavolaDiLegno.Passo, 0f,
            ((Rete.Lato - 1) / 2f - id / Rete.Lato) * TavolaDiLegno.Passo);

        private static readonly IdFazione?[] Padroni = { null, IdFazione.Giocatore, IdFazione.Rivale };

        /// <summary>Il fondo, il panno e i nove isolati con padroni, cura, luci e paura diversi, al loro posto.</summary>
        private static List<Tri> Plastico()
        {
            var tri = new List<Tri>();
            tri.AddRange(Triangoli(TavolaDiLegno.Fondo(), new P3(0, 0, 0), 0));
            tri.AddRange(Triangoli(TavolaDiLegno.Tavolo(60f), new P3(0, 0, 0), 1));
            for (int i = 0; i < Rete.Lato * Rete.Lato; i++)
            {
                IdFazione? padrone = Padroni[i % 3];
                var aspetto = (StatoAspetto)(i % 3);
                tri.AddRange(Triangoli(TavolaDiLegno.Isolato(padrone, aspetto, i % 2 == 0, i == 4), CentroIsolato(i), 2 + i));
                tri.AddRange(Triangoli(TavolaDiLegno.FormaAssi(i, padrone, aspetto, i == 4), CentroIsolato(i), 20 + i));
            }

            return tri;
        }

        [Test]
        public void NelPlasticoNessunaFacciaSiSovrapponeAUnAltraDiColoreDiverso()
        {
            List<string> s = Sovrapposte(Plastico());
            Assert.That(s, Is.Empty, "facce sovrapposte:\n" + string.Join("\n", s));
        }

        [Test]
        public void NegliEdificiNessunaFacciaSiSovrapponeAUnAltraDiColoreDiverso()
        {
            var errori = new List<string>();
            void Guarda(string nome, EdificioDiLegno e)
            {
                if (e == null) return;
                foreach ((string parte, Forma f) in new[] { ("basso e alto", Unisci(e.Basso, e.Alto)), ("basso e coperchio", Unisci(e.Basso, e.Coperchio)) })
                {
                    if (f == null) continue;
                    List<string> s = Sovrapposte(Triangoli(f, new P3(0, 0, 0)), 3);
                    if (s.Count > 0) errori.Add($"{nome} ({parte}): {string.Join("; ", s)}");
                }
            }

            foreach (TipoEdificio tipo in Enum.GetValues(typeof(TipoEdificio)))
            foreach (bool piccolo in new[] { false, true })
            foreach (bool chiuso in new[] { false, true })
                Guarda($"{tipo}{(piccolo ? " piccolo" : "")}{(chiuso ? " chiuso" : "")}", EdificiDiLegno.DelTipo(tipo, piccolo, chiuso));

            foreach (Ramo ramo in Enum.GetValues(typeof(Ramo)))
            foreach (int livello in new[] { 2, 3 })
            foreach (bool chiuso in new[] { false, true })
            {
                EdificiDiLegno.Programma o = EdificiDiLegno.DiAttivita(ramo, livello);
                if (o == null) continue;
                Guarda($"{ramo} {livello}{(chiuso ? " chiuso" : "")}", EdificiDiLegno.DellAttivita(o, ramo, livello, chiuso, Rgba.Hex(0x3B82F6)));
            }

            // Le forme di oggi in legno: cantiere, macerie, lavori, palazzo, campo, piazza, attivita' sul marciapiede.
            foreach (TipoEdificio tipo in Enum.GetValues(typeof(TipoEdificio)))
            foreach (EdificiSullaMappa.Stato stato in Enum.GetValues(typeof(EdificiSullaMappa.Stato)))
            {
                // Come Mappa.LegnoDi: i pezzi di oggi solo in cantiere o per i tipi senza programma di legno.
                if (stato != EdificiSullaMappa.Stato.Cantiere && EdificiDiLegno.Di(tipo) != null) continue;
                List<EdificiSullaMappa.Pezzo> pezzi;
                try { pezzi = EdificiSullaMappa.Di(tipo, stato); }
                catch (ArgumentException) { continue; }
                if (pezzi == null || pezzi.Count == 0) continue;
                Guarda($"{tipo} {stato} coi pezzi di oggi", EdificiDiLegno.DaiPezzi(pezzi));
            }

            foreach ((string nome, EdificioDiLegno e) in Intagliati()) Guarda(nome, e); // T70

            Guarda("macerie di prima", EdificiDiLegno.DaiPezzi(EdificiSullaMappa.Macerie()));
            Guarda("lavori della clinica", EdificiDiLegno.DaiPezzi(EdificiSullaMappa.LavoriClinica()));
            foreach (Ramo ramo in Enum.GetValues(typeof(Ramo)))
            foreach (EdificiSullaMappa.Stato stato in Enum.GetValues(typeof(EdificiSullaMappa.Stato)))
            {
                List<EdificiSullaMappa.Pezzo> pezzi;
                try { pezzi = EdificiSullaMappa.Attivita(ramo, 1, stato, 0x3B82F6); }
                catch (ArgumentException) { continue; }
                if (pezzi != null && pezzi.Count > 0) Guarda($"{ramo} 1 {stato}", EdificiDiLegno.DaiPezzi(pezzi));
            }

            Assert.That(errori, Is.Empty, string.Join("\n", errori.Take(60)));
        }

        /// <summary>T70: tutti i pezzi intagliati, come li mette la mappa.</summary>
        internal static IEnumerable<(string Nome, EdificioDiLegno E)> Intagliati()
        {
            foreach (TipoEdificio tipo in Enum.GetValues(typeof(TipoEdificio)))
            {
                if (tipo == TipoEdificio.Parco) continue;
                foreach (bool piccolo in new[] { false, true })
                foreach (bool meta in new[] { false, true })
                    yield return ($"cantiere {tipo}{(piccolo ? " piccolo" : "")}{(meta ? " a meta'" : "")}", EdificiDiLegno.InCantiere(tipo, piccolo, meta));
                yield return ($"lavori intorno {tipo}", EdificiDiLegno.LavoriIntorno(tipo));
                if (tipo != TipoEdificio.CampoSportivo && tipo != TipoEdificio.Piazza) continue;
                foreach (bool chiuso in new[] { false, true }) yield return ($"{tipo}{(chiuso ? " chiuso" : "")}", EdificiDiLegno.Intagliato(tipo, false, chiuso));
                yield return ($"{tipo} piccolo", EdificiDiLegno.Intagliato(tipo, true, false));
            }

            Rgba blu = Rgba.Hex(0x3B82F6);
            foreach (Ramo ramo in Enum.GetValues(typeof(Ramo)))
            {
                foreach (int livello in new[] { 1, 2, 3 })
                foreach (bool meta in new[] { false, true })
                    yield return ($"cantiere {ramo} {livello}{(meta ? " a meta'" : "")}", EdificiDiLegno.InCantiere(ramo, livello, meta));
                foreach (bool chiuso in new[] { false, true }) yield return ($"{ramo} 1{(chiuso ? " chiusa" : "")}", EdificiDiLegno.SulMarciapiede(ramo, chiuso, blu));
            }

            yield return ("macerie", EdificiDiLegno.MacerieNelLotto());
            yield return ("palazzo", EdificiDiLegno.PalazzoNelLotto());
            yield return ("parco", EdificiDiLegno.DelParco(false));
            yield return ("parco in cantiere", EdificiDiLegno.DelParco(true));
            EdificioDiLegno Solo(Forma f) => new EdificioDiLegno { Basso = f };
            for (int i = 0; i < PezziIntagliati.LingueDelFuoco; i++) yield return ($"fuoco {i}", Solo(PezziIntagliati.Fuoco(i)));
            yield return ("brace", Solo(PezziIntagliati.Brace()));
            yield return ("sbarre", Solo(PezziIntagliati.Sbarre()));
            yield return ("pali della festa", Solo(PezziIntagliati.PaliDellaFesta(2f, 0.85f)));
            for (int i = 0; i < PezziIntagliati.ColoriFesta.Length; i++) yield return ($"bandierina {i}", Solo(PezziIntagliati.Bandierina(i)));
            yield return ("asta", Solo(PezziIntagliati.AstaDellaSede(1.1f)));
            yield return ("bandiera", Solo(PezziIntagliati.BandieraDellaSede(0.5f, 0.25f, blu)));
            yield return ("anello", Solo(PezziIntagliati.AnelloDellaMossa(blu)));
            yield return ("pedone", Solo(PezziIntagliati.Pedone(blu)));
            foreach (PezziIntagliati.Cartello c in Enum.GetValues(typeof(PezziIntagliati.Cartello)))
                if (c != PezziIntagliati.Cartello.Nessuno) yield return ($"cartello {c}", Solo(PezziIntagliati.FormaCartello(c)));
        }

        private static Forma Unisci(Forma a, Forma b)
        {
            if (a == null) return b;
            if (b == null) return a;
            var f = new Forma();
            foreach (Forma x in new[] { a, b })
            {
                int base0 = f.Posti.Count;
                f.Posti.AddRange(x.Posti);
                f.Normali.AddRange(x.Normali);
                f.Colori.AddRange(x.Colori);
                foreach (int i in x.Triangoli) f.Triangoli.Add(base0 + i);
            }

            return f;
        }

        private static ChiavePersona Chiave(Tinta meta, Posa posa = Posa.Dritta, Tinta? altra = null, Tinta? teme = null, IdFazione? lavora = null,
            IdFazione? cliente = null, bool gestore = false, bool collaboratore = false, bool informatore = false, bool banda = false, int v = 0) =>
            new ChiavePersona(meta, altra ?? meta, teme, posa, lavora, cliente, gestore, collaboratore, informatore, banda, v);

        private static IEnumerable<(string Nome, ChiavePersona Chiave)> Persone()
        {
            for (int v = 0; v < 6; v++)
            {
                yield return ($"nessuno {v}", Chiave(Tinta.Nessuno, v: v));
                yield return ($"tuo {v}", Chiave(Tinta.TuSeguaci, v: v));
                yield return ($"piegato {v}", Chiave(Tinta.TuPiegati, Posa.Piegata, v: v));
                yield return ($"piegato al rivale {v}", Chiave(Tinta.RivalePiegati, Posa.Piegata, v: v));
                yield return ($"spaventato {v}", Chiave(Tinta.TuSeguaci, Posa.Spaventata, teme: Tinta.RivalePiegati, v: v));
                yield return ($"diviso {v}", Chiave(Tinta.TuSeguaci, altra: Tinta.RivaleSeguaci, v: v));
                yield return ($"lavoratore {v}", Chiave(Tinta.Nessuno, lavora: IdFazione.Rivale, v: v));
                yield return ($"cliente {v}", Chiave(Tinta.Nessuno, cliente: IdFazione.Giocatore, v: v));
                yield return ($"gestore {v}", Chiave(Tinta.TuSeguaci, gestore: true, v: v));
                yield return ($"collaboratore {v}", Chiave(Tinta.TuSeguaci, collaboratore: true, v: v));
                yield return ($"informatore {v}", Chiave(Tinta.TuSeguaci, informatore: true, v: v));
                yield return ($"banda {v}", Chiave(Tinta.RivaleSeguaci, banda: true, v: v));
                yield return ($"banda piegato {v}", Chiave(Tinta.RivalePiegati, Posa.Piegata, banda: true, v: v));
            }
        }

        [Test]
        public void NellePersoneNessunaFacciaSiSovrapponeAUnAltraDiColoreDiverso()
        {
            var errori = new List<string>();
            foreach ((string nome, ChiavePersona k) in Persone())
            {
                List<string> s = Sovrapposte(Triangoli(PersonaDiLegno.Costruisci(k).Forma, new P3(0, 0, 0)), 3);
                if (s.Count > 0) errori.Add($"{nome}: {string.Join("; ", s)}");
            }

            foreach (Simbolo simbolo in Enum.GetValues(typeof(Simbolo)).Cast<Simbolo>().Where(x => x != Simbolo.Nessuno))
            foreach (bool grande in new[] { false, true })
            {
                List<string> s = Sovrapposte(Triangoli(SimboloPersona.Forma(new SegnoPersona(simbolo, grande, IdFazione.Rivale), 0.3f, 0.06f), new P3(0, 0, 0)), 3);
                if (s.Count > 0) errori.Add($"simbolo {simbolo}{(grande ? " grande" : "")}: {string.Join("; ", s)}");
            }

            Assert.That(errori, Is.Empty, string.Join("\n", errori.Take(60)));
        }

        [Test]
        public void LeFacceDellePersoneEDegliEdificiGuardanoFuori()
        {
            // Le forme vere, con i pezzi girati come li gira il gioco: nessuna normale dall'altra parte della sua faccia.
            var errori = new List<string>();
            void Guarda(string nome, Forma f)
            {
                if (f == null) return;
                int male = 0;
                foreach (Tri t in Triangoli(f, new P3(0, 0, 0)))
                {
                    P3 n = t.Faccia;
                    if (n.Lunghezza < 1e-8f) continue;
                    if (P3.Punto(t.Na, n) <= 0f || P3.Punto(t.Nb, n) <= 0f || P3.Punto(t.Nc, n) <= 0f) male++;
                }

                if (male > 0) errori.Add($"{nome}: {male} triangoli con la normale dall'altra parte");
            }

            foreach ((string nome, ChiavePersona k) in Persone()) Guarda(nome, PersonaDiLegno.Costruisci(k).Forma);
            foreach (Simbolo simbolo in Enum.GetValues(typeof(Simbolo)).Cast<Simbolo>().Where(x => x != Simbolo.Nessuno))
                Guarda($"simbolo {simbolo}", SimboloPersona.Forma(new SegnoPersona(simbolo, false, IdFazione.Rivale), 0.3f, 0.06f));
            foreach (TipoEdificio tipo in Enum.GetValues(typeof(TipoEdificio)))
            {
                EdificioDiLegno e = EdificiDiLegno.DelTipo(tipo, false, true);
                if (e == null) continue;
                Guarda($"{tipo} chiuso", e.Basso);
                Guarda($"{tipo} chiuso, sopra", e.Alto);
                Guarda($"{tipo} chiuso, coperchio", e.Coperchio);
            }

            foreach ((string nome, EdificioDiLegno e) in Intagliati())
                foreach (Forma f in new[] { e.Basso, e.Alto, e.Coperchio }) Guarda(nome, f); // T70

            Guarda("fondo", TavolaDiLegno.Fondo());
            Guarda("uomo in cappotto", MovimentiDiLegno.UomoInCappotto(Rgba.Hex(0x2B2A30)));
            Assert.That(errori, Is.Empty, string.Join("\n", errori.Take(30)));
        }

        // ---------------------------------------------------------------- 3. tutto appoggiato

        /// <summary>
        /// I pezzi staccati (triangoli che non si toccano in nessun vertice): per ognuno almeno un punto piu' basso deve
        /// stare su un altro pezzo (al massimo 2 millesimi di vuoto) o dentro un altro pezzo. Il panno e il piede della
        /// cornice stanno sul tavolo vero: non contano.
        /// </summary>
        [Test]
        public void NelPlasticoTuttoEAppoggiato()
        {
            List<Tri> tri = Plastico();
            int[] pezzo = Componenti(tri);
            int quanti = pezzo.Length == 0 ? 0 : pezzo.Max() + 1;
            var perPezzo = new List<Tri>[quanti];
            for (int i = 0; i < quanti; i++) perPezzo[i] = new List<Tri>();
            for (int i = 0; i < tri.Count; i++) perPezzo[pezzo[i]].Add(tri[i]);
            var scatole = perPezzo.Select(Limiti).ToArray();
            float fondoDelPanno = TavolaDiLegno.CimaPanno - 0.02f;

            var sospesi = new List<int>();
            for (int p = 0; p < quanti; p++)
            {
                (P3 min, P3 max) = scatole[p];
                if (min.Y <= fondoDelPanno + 1e-4f) continue;
                var bassi = perPezzo[p].SelectMany(t => new[] { t.A, t.B, t.C }).Where(v => v.Y < min.Y + 1e-4f).Distinct().Take(8).ToList();
                P3 centro = (min + max) * 0.5f;
                bool appoggiato = false;
                foreach (P3 v in bassi)
                {
                    // Un filo verso il centro del pezzo, per non cadere sugli spigoli di chi sta sotto.
                    P3 verso = new P3(centro.X - v.X, 0f, centro.Z - v.Z);
                    P3 q = verso.Lunghezza > 1e-5f ? v + verso.Normale * 1e-3f : v;
                    var giu = new double[] { q.X, q.Y + 1e-3, q.Z };
                    double piuVicino = double.MaxValue;
                    for (int o = 0; o < quanti && !appoggiato; o++)
                    {
                        if (o == p) continue;
                        (P3 a, P3 b) = scatole[o];
                        if (q.X < a.X - 1e-4f || q.X > b.X + 1e-4f || q.Z < a.Z - 1e-4f || q.Z > b.Z + 1e-4f || a.Y > q.Y + 2e-3f) continue;
                        if (q.Y <= b.Y && q.Y >= a.Y && Dentro(perPezzo[o], q)) appoggiato = true;
                        foreach (Tri t in perPezzo[o])
                            if (Colpo(t, giu, new double[] { 0, -1, 0 }, out double d))
                                piuVicino = Math.Min(piuVicino, d);
                    }

                    if (piuVicino <= 3e-3) appoggiato = true;
                    if (appoggiato) break;
                }

                if (!appoggiato) sospesi.Add(p);
            }

            // T70: oppure e' incastrato (un pezzo entra nell'altro) in uno che sta su: listelli inchiodati ai paletti, tronchi in catasta.
            for (bool cambiato = true; cambiato;)
            {
                cambiato = false;
                foreach (int p in sospesi.ToList())
                    if (Enumerable.Range(0, quanti).Any(o => o != p && !sospesi.Contains(o) && Incastrati(perPezzo[p], scatole[p], perPezzo[o], scatole[o])))
                    {
                        sospesi.Remove(p);
                        cambiato = true;
                    }
            }

            Assert.That(sospesi, Is.Empty, "sospesi:\n" + string.Join("\n", sospesi.Take(20).Select(p =>
                $"pezzo in {(scatole[p].Min + scatole[p].Max) * 0.5f}, base a {scatole[p].Min.Y:0.###}, colore {perPezzo[p][0].Colore.R:0.##},{perPezzo[p][0].Colore.G:0.##},{perPezzo[p][0].Colore.B:0.##}")));
        }

        private static bool Incastrati(List<Tri> a, (P3 Min, P3 Max) la, List<Tri> b, (P3 Min, P3 Max) lb)
        {
            if (la.Min.X > lb.Max.X || lb.Min.X > la.Max.X || la.Min.Y > lb.Max.Y || lb.Min.Y > la.Max.Y || la.Min.Z > lb.Max.Z || lb.Min.Z > la.Max.Z) return false;
            bool Entra(List<Tri> chi, List<Tri> dove) =>
                chi.Any(t => new[] { t.A, t.B, t.C, t.Centro, (t.A + t.B) * 0.5f, (t.B + t.C) * 0.5f, (t.A + t.C) * 0.5f }.Any(v => Dentro(dove, v)));
            return Entra(a, b) || Entra(b, a);
        }

        [Test]
        public void IlPratoStaSottoLeStradeELeStradeSottoGliIncroci()
        {
            Assert.That(TavolaDiLegno.CimaPrato, Is.LessThan(TavolaDiLegno.CimaStrada - 0.02f));
            Assert.That(TavolaDiLegno.CimaStrada, Is.LessThan(TavolaDiLegno.CimaIncrocio));
            Assert.That(TavolaDiLegno.CimaIncrocio, Is.LessThan(TavolaDiLegno.CimaBase));
        }

        private static (P3 Min, P3 Max) Limiti(List<Tri> tri)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, z1 = float.MinValue;
            foreach (Tri t in tri)
            foreach (P3 p in new[] { t.A, t.B, t.C })
            {
                x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); z0 = Math.Min(z0, p.Z);
                x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); z1 = Math.Max(z1, p.Z);
            }

            return (new P3(x0, y0, z0), new P3(x1, y1, z1));
        }

        /// <summary>Unisce i triangoli che hanno un vertice nello stesso posto (dello stesso pezzo di partenza).</summary>
        private static int[] Componenti(List<Tri> tri)
        {
            var padre = Enumerable.Range(0, tri.Count).ToArray();
            int Radice(int i)
            {
                while (padre[i] != i) i = padre[i] = padre[padre[i]];
                return i;
            }

            var visti = new Dictionary<(int, long, long, long), int>();
            for (int i = 0; i < tri.Count; i++)
                foreach (P3 p in new[] { tri[i].A, tri[i].B, tri[i].C })
                {
                    var k = (tri[i].Pezzo, (long)Math.Round(p.X * 1e4), (long)Math.Round(p.Y * 1e4), (long)Math.Round(p.Z * 1e4));
                    if (visti.TryGetValue(k, out int j)) padre[Radice(i)] = Radice(j);
                    else visti[k] = i;
                }

            var numeri = new Dictionary<int, int>();
            var esce = new int[tri.Count];
            for (int i = 0; i < tri.Count; i++)
            {
                int r = Radice(i);
                if (!numeri.TryGetValue(r, out int n)) numeri[r] = n = numeri.Count;
                esce[i] = n;
            }

            return esce;
        }
    }
}
