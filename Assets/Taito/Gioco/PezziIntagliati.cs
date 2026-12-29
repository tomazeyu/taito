using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Legno intagliato (T70): i pezzi che non sono edifici con un programma, disegnati come li farebbe chi costruisce un
    /// plastico: sagome tagliate da un pannello di balsa (col taglio di legno nudo e il colore a zone), pezzi torniti,
    /// listelli. Solo C#: si provano senza Unity. Il davanti e' verso +z come nelle altre forme di legno (<see
    /// cref="Legnaiolo"/>); chi li mette nel lotto li sposta al loro posto. Mai azzurro ne' arancio delle fazioni sugli
    /// edifici (il fuoco e le bandiere a parte). [inventata per il gioco]
    /// </summary>
    public static class PezziIntagliati
    {
        public const float Smusso = 0.012f;
        private const float Pi = (float)Math.PI;

        public static readonly Rgba Nudo = Rgba.Hex(0xE0BE88), Listello = Rgba.Hex(0xD2A868), Taglio = Rgba.Hex(0xB98A50),
            Segatura = Rgba.Hex(0xE3C58E), Terra = Rgba.Hex(0x9A7B55), Ghisa = Rgba.Hex(0x4A443F), Chiodo = Rgba.Hex(0xC9CCCB),
            Mattone = Rgba.Hex(0xA9573C), Intonaco = Rgba.Hex(0xEBD9B4), Fuliggine = Rgba.Hex(0x2B2421), Fumo = Rgba.Hex(0x8C8580),
            FumoChiaro = Rgba.Hex(0xB1AAA2), FiammaRossa = Rgba.Hex(0xC4311F), FiammaArancio = Rgba.Hex(0xEE7A1D),
            FiammaGialla = Rgba.Hex(0xFBC93A), RossoVernice = Rgba.Hex(0xB93A2E), BiancoVernice = Rgba.Hex(0xF5EBD6),
            Foglia = Rgba.Hex(0x5F9950), Acqua = Rgba.Hex(0x8DB9A2), Pietra = Rgba.Hex(0xD9CDB4), PietraScura = Rgba.Hex(0xAFA48C),
            Oro = Rgba.Hex(0xDDB13C);

        public static Legnaiolo Nuovo(float smusso = Smusso) => new Legnaiolo { Smusso = smusso, Taglio = Taglio };

        // ---------------------------------------------------------------- aiuti

        private static List<(float X, float Y)> Punti(params float[] xy)
        {
            var p = new List<(float, float)>();
            for (int i = 0; i + 1 < xy.Length; i += 2) p.Add((xy[i], xy[i + 1]));
            return p;
        }

        /// <summary>Un listello da un punto a un altro (centro delle due teste), di sezione quadrata.</summary>
        private static void Asta(Legnaiolo l, P3 a, P3 b, float lato, Rgba c, float alto = 0f)
        {
            P3 d = b - a;
            float lungo = d.Lunghezza;
            if (lungo < 1e-4f) return;
            // La scatola sta dritta lungo y: prima si inclina (rx), poi si gira intorno a y, con la matrice di fuori.
            float inclina = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, d.Y / lungo))), gira = (float)Math.Atan2(d.X, d.Z);
            l.Spingi(a.X, a.Y, a.Z, ry: gira);
            l.Spingi(0f, 0f, 0f, rx: inclina);
            l.Scatola(lato, lungo, alto > 0f ? alto : lato, c);
            l.Togli();
            l.Togli();
        }

        /// <summary>Una sagoma sdraiata: il disegno (x, y) diventa la pianta (x, -z), con la base a y.</summary>
        private static void Sdraiata(Legnaiolo l, List<(float X, float Y)> p, float spessore, Rgba c, float x = 0f, float y = 0f, float z = 0f, float gira = 0f)
        {
            l.Spingi(x, y + spessore / 2f, z, ry: gira);
            l.Sagoma(p, spessore, c, rx: -Pi / 2f);
            l.Togli();
        }

        /// <summary>Una macchia dal bordo irregolare (terra, segatura): sempre la stessa per lo stesso seme.</summary>
        private static List<(float X, float Y)> Macchia(float largo, float profondo, int seme, int n = 18, float mosso = 0.14f)
        {
            var caso = new Random(seme);
            var p = new List<(float, float)>();
            for (int i = 0; i < n; i++)
            {
                double a = 2 * Math.PI * i / n;
                // Quasi un rettangolo stondato: riempie la casella.
                double c = Math.Cos(a), s = Math.Sin(a), k = Math.Pow(Math.Pow(Math.Abs(c), 4) + Math.Pow(Math.Abs(s), 4), -0.25);
                double r = k * (1 - caso.NextDouble() * mosso);
                p.Add(((float)(c * r) * largo / 2f, (float)(s * r) * profondo / 2f));
            }

            return p;
        }

        // ---------------------------------------------------------------- il fuoco

        /// <summary>
        /// Una lingua di fuoco tagliata nel legno: panciuta in basso, con la punta che piega di lato. Base a y = 0.
        /// </summary>
        public static List<(float X, float Y)> Lingua(float largo, float alto, float piega)
        {
            float w = largo / 2f;
            var p = new List<(float X, float Y)> { (-w * 0.55f, 0f), (w * 0.55f, 0f) };
            Legnaiolo.Cubica(p, (w * 0.55f, 0f), (w * 1.35f, alto * 0.22f), (w * 0.95f, alto * 0.42f), (w * 0.42f + piega * 0.25f, alto * 0.6f), 7);
            Legnaiolo.Cubica(p, (w * 0.42f + piega * 0.25f, alto * 0.6f), (w * 0.1f + piega * 0.35f, alto * 0.74f), (piega * 0.55f, alto * 0.84f), (piega, alto), 6);
            Legnaiolo.Cubica(p, (piega, alto), (piega * 0.2f - w * 0.35f, alto * 0.84f), (-w * 0.35f, alto * 0.7f), (-w * 0.72f, alto * 0.46f), 7);
            Legnaiolo.Cubica(p, (-w * 0.72f, alto * 0.46f), (-w * 1.2f, alto * 0.28f), (-w * 0.95f, alto * 0.08f), (-w * 0.55f, 0f), 7);
            return p;
        }

        /// <summary>Quante sagome del fuoco si muovono: fumo, rossa, due arancio, gialla.</summary>
        public const int LingueDelFuoco = 5;

        /// <summary>
        /// Una delle sagome del fuoco, da sola: ondeggia intorno alla sua base (l'origine). Indice 0: il ricciolo di fumo in
        /// fondo; 1 la fiamma rossa grande; 2 e 3 le arancio; 4 la gialla davanti.
        /// </summary>
        public static Forma Fuoco(int indice)
        {
            Legnaiolo l = Nuovo(0.009f);
            const float s = 0.032f;
            switch (indice)
            {
                case 0:
                    l.Taglio = Rgba.Hex(0x9C8B77);
                    l.Sagoma(Ricciolo(), 0.028f, Fumo);
                    // Un tocco di pennello piu' chiaro sulla pancia del ricciolo, un filo piu' spesso.
                    l.Taglio = null;
                    l.Smusso = 0f;
                    l.Sagoma(Legnaiolo.Arco(0.05f, 0.016f, 0.4f, 2.6f, 0.12f, 0.42f, 9), 0.034f, FumoChiaro);
                    l.Sagoma(Legnaiolo.Arco(0.034f, 0.013f, 0.9f, 3f, 0.0f, 0.34f, 8), 0.034f, FumoChiaro);
                    break;
                case 1:
                    l.Sagoma(Lingua(0.36f, 0.44f, 0.07f), s, FiammaRossa);
                    l.Sagoma(Lingua(0.17f, 0.27f, -0.05f), s * 0.94f, FiammaRossa.Per(0.93f), -0.15f, 0f, -0.004f);
                    l.Sagoma(Lingua(0.16f, 0.23f, 0.05f), s * 0.94f, FiammaRossa.Per(0.93f), 0.16f, 0f, -0.004f);
                    break;
                case 2:
                    l.Sagoma(Lingua(0.2f, 0.31f, -0.05f), s, FiammaArancio);
                    break;
                case 3:
                    l.Sagoma(Lingua(0.15f, 0.22f, 0.04f), s, FiammaArancio.Per(0.96f));
                    break;
                default:
                    l.Sagoma(Lingua(0.125f, 0.19f, 0.03f), s, FiammaGialla);
                    break;
            }

            return l.Finisci();
        }

        /// <summary>Dove sta la base di ogni sagoma del fuoco (x, z di Unity: davanti e' -z), a strati sfalsati.</summary>
        public static (float X, float Z) PostoDelFuoco(int indice)
        {
            switch (indice)
            {
                case 0: return (0.05f, 0.09f);
                case 1: return (0f, 0.04f);
                case 2: return (-0.055f, 0f);
                case 3: return (0.1f, -0.012f);
                default: return (0.015f, -0.05f);
            }
        }

        /// <summary>La base di brace dove sono piantate le fiamme: tizzoni incrociati e un letto di carboni.</summary>
        public static Forma Brace()
        {
            Legnaiolo l = Nuovo(0.008f);
            l.Taglio = null;
            Sdraiata(l, Macchia(0.46f, 0.26f, 5, 14, 0.2f), 0.03f, Fuliggine);
            foreach ((float x, float z, float g, Rgba c) in new[]
                     {
                         (-0.13f, 0.05f, 0.5f, Fuliggine.Per(1.5f)), (0.12f, 0.06f, -0.6f, Fuliggine.Per(1.3f)), (0f, 0.09f, 1.45f, Fuliggine.Per(1.7f))
                     })
                l.Scatola(0.2f, 0.035f, 0.04f, c, x, 0.024f, z, ry: g);
            foreach ((float x, float z, float g, Rgba c) in new[]
                     {
                         (-0.17f, -0.02f, 0.3f, FiammaRossa), (0.17f, -0.01f, 0.9f, FiammaArancio), (-0.06f, 0.1f, 0.2f, FiammaArancio),
                         (0.08f, 0.1f, 1.2f, FiammaRossa), (-0.11f, -0.07f, 0.7f, FiammaRossa.Per(0.8f)), (0.1f, -0.07f, 0.1f, FiammaRossa.Per(0.8f))
                     })
                l.Scatola(0.05f, 0.032f, 0.04f, c, x, 0.022f, z, ry: g);
            return l.Finisci();
        }

        /// <summary>Il ricciolo di fumo: una colonna che ondeggia e finisce in una voluta.</summary>
        private static List<(float X, float Y)> Ricciolo()
        {
            // Sbuffi uno sull'altro, che si allargano salendo e piegano a destra col vento.
            var p = new List<(float X, float Y)> { (-0.03f, 0f), (0.03f, 0f), (0.035f, 0.09f) };
            Legnaiolo.Cubica(p, (0.035f, 0.09f), (0.13f, 0.08f), (0.14f, 0.2f), (0.075f, 0.21f), 7);
            Legnaiolo.Cubica(p, (0.075f, 0.21f), (0.2f, 0.18f), (0.24f, 0.34f), (0.14f, 0.36f), 7);
            Legnaiolo.Cubica(p, (0.14f, 0.36f), (0.27f, 0.36f), (0.25f, 0.53f), (0.13f, 0.5f), 8);
            Legnaiolo.Cubica(p, (0.13f, 0.5f), (0.08f, 0.58f), (-0.03f, 0.53f), (0.005f, 0.43f), 7);
            Legnaiolo.Cubica(p, (0.005f, 0.43f), (-0.11f, 0.45f), (-0.12f, 0.29f), (-0.025f, 0.28f), 7);
            Legnaiolo.Cubica(p, (-0.025f, 0.28f), (-0.1f, 0.25f), (-0.09f, 0.13f), (-0.025f, 0.13f), 6);
            return p;
        }

        // ---------------------------------------------------------------- il sabotaggio

        /// <summary>Due assi vere inchiodate in croce, verniciate di rosso con le bande bianche; base a y = 0, piatte verso chi guarda.</summary>
        public static Forma Sbarre()
        {
            Legnaiolo l = Nuovo(0.009f);
            const float lungo = 0.54f, alto = 0.085f, s = 0.026f, centro = 0.21f;
            for (int k = 0; k < 2; k++)
            {
                float a = k == 0 ? 0.62f : -0.62f, z = k == 0 ? -0.014f : 0.014f;
                l.Spingi(0f, centro, z, rz: a);
                // L'asse, segata un po' storta alle teste.
                l.Sagoma(Punti(-lungo / 2f, -alto / 2f, lungo / 2f - 0.012f, -alto / 2f, lungo / 2f, alto / 2f, -lungo / 2f + 0.01f, alto / 2f), s, RossoVernice);
                l.Smusso = 0f;
                foreach (float x in new[] { -0.15f, 0f, 0.15f })
                    l.Sagoma(Punti(x - 0.045f, -alto / 2f - 0.001f, x + 0.015f, -alto / 2f - 0.001f, x + 0.045f, alto / 2f + 0.001f, x - 0.015f, alto / 2f + 0.001f), s + 0.003f, BiancoVernice);
                l.Smusso = 0.009f;
                foreach (float x in new[] { -0.225f, 0.225f })
                    foreach (float y in new[] { -0.02f, 0.022f })
                        l.Cilindro(0.007f, 0.009f, 0.008f, Chiodo, x, y, s / 2f - 0.002f, 8, rx: Pi / 2f);
                l.Togli();
            }

            // I chiodi al centro, dove le assi si incrociano.
            foreach ((float x, float y) in new[] { (-0.012f, 0.012f), (0.016f, -0.01f) })
                l.Cilindro(0.008f, 0.01f, 0.01f, Chiodo, x, centro + y, 0.027f, 8, rx: Pi / 2f);
            return l.Finisci();
        }

        // ---------------------------------------------------------------- la festa

        public static readonly Rgba[] ColoriFesta = { Rgba.Hex(0xB93A3A), Rgba.Hex(0xE6B53C), Rgba.Hex(0x3E8E56), Rgba.Hex(0xF5EBD6), Rgba.Hex(0x7A4C8F) };

        /// <summary>Quanto pende lo spago in mezzo.</summary>
        public const float PancciaSpago = 0.17f;

        /// <summary>L'altezza dello spago a una frazione del giro (0 e 1 ai pali), sotto la sua cima.</summary>
        public static float Spago(float u) => -PancciaSpago * 4f * u * (1f - u);

        /// <summary>I due pali torniti e lo spago che pende (lungo x, centrati, base a 0).</summary>
        public static Forma PaliDellaFesta(float mezzo, float quota)
        {
            Legnaiolo l = Nuovo(0.006f);
            foreach (float x in new[] { -mezzo, mezzo })
            {
                l.Tornio(new List<(float, float)>
                {
                    (0f, 0f), (0.05f, 0f), (0.05f, 0.025f), (0.026f, 0.05f), (0.018f, 0.1f), (0.015f, quota * 0.5f), (0.02f, quota * 0.52f), (0.015f, quota * 0.55f),
                    (0.013f, quota - 0.02f), (0.03f, quota + 0.005f), (0.034f, quota + 0.03f), (0.02f, quota + 0.055f), (0f, quota + 0.06f)
                }, Listello, x, 0f, 0f, 12);
                l.Smusso = 0f;
                foreach (float y in new[] { 0.2f, 0.34f }) l.Cilindro(0.0185f, 0.0195f, 0.05f, RossoVernice, x, y * quota / 0.85f, 0f, 12);
                l.Smusso = 0.006f;
            }

            const int tratti = 18;
            l.Smusso = 0f;
            for (int i = 0; i < tratti; i++)
            {
                float u0 = (float)i / tratti, u1 = (float)(i + 1) / tratti;
                Asta(l, new P3(-mezzo + 2f * mezzo * u0, quota + Spago(u0), 0f), new P3(-mezzo + 2f * mezzo * u1, quota + Spago(u1), 0f), 0.009f, Rgba.Hex(0xC9B48A));
            }

            return l.Finisci();
        }

        /// <summary>Una bandierina triangolare tagliata nel compensato; pende dallo spago (l'origine), con la sua striscia.</summary>
        public static Forma Bandierina(int indice)
        {
            Legnaiolo l = Nuovo(0.005f);
            Rgba c = ColoriFesta[indice % ColoriFesta.Length];
            l.Sagoma(Punti(-0.075f, 0f, 0.075f, 0f, 0f, -0.17f), 0.014f, c);
            l.Smusso = 0f;
            l.Sagoma(Punti(-0.058f, -0.022f, 0.058f, -0.022f, 0.046f, -0.048f, -0.046f, -0.048f), 0.016f, indice % ColoriFesta.Length == 3 ? ColoriFesta[0] : BiancoVernice);
            return l.Finisci();
        }

        // ---------------------------------------------------------------- la sede

        /// <summary>L'asta tornita della sede col pomello, alta <paramref name="alto"/> (base a 0).</summary>
        public static Forma AstaDellaSede(float alto)
        {
            Legnaiolo l = Nuovo(0.006f);
            l.Tornio(new List<(float, float)>
            {
                (0f, 0f), (0.075f, 0f), (0.075f, 0.03f), (0.05f, 0.05f), (0.03f, 0.075f), (0.022f, 0.12f), (0.02f, alto * 0.45f), (0.03f, alto * 0.47f), (0.02f, alto * 0.49f),
                (0.017f, alto - 0.07f), (0.026f, alto - 0.055f), (0.018f, alto - 0.04f)
            }, Rgba.Hex(0x7A4E2C), n: 14);
            l.Tornio(new List<(float, float)> { (0.016f, alto - 0.045f), (0.036f, alto - 0.022f), (0.034f, alto - 0.006f), (0.014f, alto + 0.012f), (0f, alto + 0.03f) }, Oro, n: 14);
            return l.Finisci();
        }

        /// <summary>
        /// La bandiera della sede: tagliata e ondulata, dall'asta (l'origine, in alto) verso il davanti (+z della bozza, -z di
        /// Unity), col colore della fazione e due strisce chiare agli orli.
        /// </summary>
        public static Forma BandieraDellaSede(float largo, float alto, Rgba colore)
        {
            Legnaiolo l = Nuovo(0.006f);
            l.Taglio = null;
            void Fascia(float da, float a, float spessore, Rgba c, float da0, float fino)
            {
                const int n = 16;
                var p = new List<(float X, float Y)>();
                float Onda(float u) => 0.045f * (float)Math.Sin(u * 2f * Pi * 1.1f) * (0.25f + u);
                float U(int i) => da0 + (fino - da0) * i / n;
                for (int i = 0; i <= n; i++) p.Add((Onda(U(i)) + spessore / 2f, U(i) * largo));
                for (int i = n; i >= 0; i--) p.Add((Onda(U(i)) - spessore / 2f, U(i) * largo));
                // La pianta ondulata (x, z) tirata su in altezza.
                l.Spingi(0f, (da + a) / 2f, 0f, rx: Pi / 2f);
                l.Sagoma(p, a - da, c);
                l.Togli();
            }

            Fascia(-alto, 0f, 0.026f, colore, 0f, 1f);
            l.Smusso = 0f;
            Fascia(-0.052f, -0.03f, 0.03f, BiancoVernice, 0.012f, 0.985f);
            Fascia(-alto + 0.03f, -alto + 0.052f, 0.03f, BiancoVernice, 0.012f, 0.985f);
            return l.Finisci();
        }

        // ---------------------------------------------------------------- macerie

        /// <summary>Le macerie di una casella: segatura, assi spezzate, un pezzo di muro sbrecciato, due cavalletti con un'asse.</summary>
        public static Forma Macerie(float largo, float profondo)
        {
            Legnaiolo l = Nuovo(0.008f);
            float w = largo / 2f, d = profondo / 2f;
            Rgba? taglio = l.Taglio;
            l.Taglio = Segatura.Per(0.8f);
            Sdraiata(l, Macchia(largo, profondo, 12), 0.014f, Terra);
            Sdraiata(l, Macchia(largo * 0.55f, profondo * 0.5f, 31), 0.01f, Segatura, w * 0.2f, 0.012f, -d * 0.1f);
            l.Taglio = taglio;

            // Il pezzo di muro ancora in piedi, sbrecciato, con i mattoni sotto l'intonaco.
            l.Taglio = Mattone.Per(0.9f);
            l.Sagoma(Punti(-0.2f, 0f, 0.16f, 0f, 0.16f, 0.05f, 0.11f, 0.075f, 0.1f, 0.12f, 0.045f, 0.13f, 0.02f, 0.19f, -0.05f, 0.18f, -0.08f, 0.23f, -0.2f, 0.24f),
                0.05f, Intonaco, -w * 0.35f, 0.012f, -d * 0.62f, ry: 0.12f);
            l.Taglio = null;
            foreach ((float x, float y) in new[] { (-0.13f, 0.055f), (-0.06f, 0.055f), (-0.095f, 0.092f), (0.04f, 0.04f) })
                l.Scatola(0.06f, 0.028f, 0.058f, Mattone.Per(0.92f + (x + 0.2f) * 0.6f), -w * 0.35f + x, y, -d * 0.62f - x * 0.12f, ry: 0.12f);
            // Mattoni caduti.
            foreach ((float x, float z, float g) in new[] { (0.62f, -0.62f, 0.5f), (0.74f, -0.35f, 1.9f), (0.3f, -0.78f, 2.5f), (-0.1f, -0.22f, 0.9f) })
                l.Scatola(0.07f, 0.032f, 0.04f, Mattone.Per(0.85f + g * 0.08f), x * w, 0.014f, z * d, ry: g);
            l.Taglio = taglio;

            // Assi spezzate: la testa rotta a denti.
            foreach ((float x, float z, float g, float lungo, Rgba c, float y, float rz) in new[]
                     {
                         (-0.35f, -0.05f, 0.5f, 0.34f, Rgba.Hex(0x9C6A3A), 0.022f, 0f), (0.25f, -0.28f, -0.35f, 0.3f, Intonaco.Per(0.92f), 0.022f, 0f),
                         (-0.05f, 0.12f, 2.6f, 0.26f, Nudo.Per(0.92f), 0.04f, 0.16f)
                     })
            {
                l.Spingi(x * w, y + 0.01f, z * d, ry: g, rz: rz);
                Sdraiata(l, Punti(-lungo / 2f, -0.03f, lungo / 2f - 0.03f, -0.03f, lungo / 2f - 0.045f, -0.012f, lungo / 2f, -0.004f, lungo / 2f - 0.035f, 0.008f, lungo / 2f - 0.012f, 0.03f,
                    -lungo / 2f, 0.03f), 0.018f, c, 0f, -0.01f, 0f);
                l.Togli();
            }

            // I due cavalletti con l'asse di traverso, davanti.
            float cz = d * 0.66f, alti = 0.12f, passo = largo * 0.3f;
            foreach (float x in new[] { -passo, passo }) Cavalletto(l, x, 0.01f, cz, alti);
            l.Scatola(largo * 0.86f, 0.018f, 0.075f, Nudo, 0f, 0.01f + alti + 0.02f, cz, ry: 0.03f);
            l.Smusso = 0f;
            foreach (float x in new[] { -0.32f, -0.1f, 0.12f, 0.34f }) l.Scatola(0.05f, 0.02f, 0.077f, RossoVernice, x * largo, 0.009f + alti + 0.02f, cz - x * largo * 0.03f, ry: 0.03f);
            return l.Finisci();
        }

        private static void Cavalletto(Legnaiolo l, float x, float y, float z, float alto)
        {
            l.Scatola(0.026f, 0.022f, 0.13f, Listello, x, y + alto, z);
            foreach (int s in new[] { -1, 1 })
            foreach (int k in new[] { -1, 1 })
                Asta(l, new P3(x + k * 0.032f, y, z + s * 0.055f), new P3(x + k * 0.004f, y + alto + 0.006f, z + s * 0.042f), 0.014f, Listello.Per(0.94f));
        }

        // ---------------------------------------------------------------- cantieri

        /// <summary>
        /// Un cantiere: basamento, ponteggio di listelli con le croci e il tavolato, scala a pioli, pila di assi, carrucola.
        /// Con <paramref name="meta"/> si vede l'edificio a meta': il muro in fondo e i fianchi a scala nel suo colore, il
        /// davanti basso, i travetti del tetto ancora nudi.
        /// </summary>
        public static Forma Cantiere(float largo, float profondo, float alto, Rgba muro, bool meta, bool conEdificio = true, bool intorno = false)
        {
            Legnaiolo l = Nuovo(0.007f);
            if (intorno) l.Spingi(0f, -0.012f, 0f); // senza il basamento: tutto appoggia sul lotto
            float w = largo / 2f, d = profondo / 2f;
            bool stretto = largo < 0.95f, minuscolo = largo < 0.4f;
            float palo = minuscolo ? 0.012f : 0.022f;

            l.Taglio = Segatura.Per(0.8f);
            if (!intorno) l.Scatola(largo, 0.016f, profondo, Terra);
            l.Taglio = Taglio;
            if (minuscolo)
            {
                // Sul marciapiede: solo il telaio, due assi e il cavalletto.
                foreach (float x in new[] { -w + 0.02f, w - 0.02f })
                foreach (float z in new[] { -d + 0.02f, d - 0.02f })
                    l.Scatola(palo, alto, palo, Listello, x, 0.012f, z);
                foreach (float z in new[] { -d + 0.02f, d - 0.02f }) l.Scatola(largo - 0.01f, palo * 0.9f, palo * 0.8f, Nudo, 0f, alto - 0.01f, z);
                l.Scatola(largo * 0.6f, 0.02f, 0.05f, Nudo, 0f, 0.014f, 0f, ry: 0.4f);
                l.Scatola(largo * 0.55f, 0.02f, 0.045f, Nudo.Per(0.9f), 0.01f, 0.032f, 0f, ry: -0.3f);
                return l.Finisci();
            }

            // Il telaio di fondazione: quattro travi a mezzo legno.
            float fx = w - 0.1f, fz = d - 0.1f;
            foreach (int s in intorno ? new int[0] : new[] { -1, 1 })
            {
                l.Scatola(2f * fx + 0.06f, 0.035f, 0.045f, Nudo.Per(0.95f), 0f, 0.014f, s * fz);
                l.Scatola(0.045f, 0.03f, 2f * fz - 0.044f, Nudo.Per(0.9f), s * fx, 0.014f, 0f);
            }

            if (conEdificio && meta) MezzoEdificio(l, fx, fz, alto, muro);
            else if (conEdificio)
                for (int i = -1; i < 2; i++) l.Scatola(0.035f, 0.02f, 2f * fz - 0.05f, Nudo.Per(0.85f), i * fx * 0.5f, 0.016f, 0f);

            // Il ponteggio: montanti davanti e dietro, correnti, croci, tavolato.
            int campi = stretto ? 1 : 2;
            float px = w - 0.03f, pz = d - 0.03f, cima = Math.Max(alto, 0.24f) * 1.12f;
            for (int i = 0; i <= campi; i++)
            {
                float x = -px + 2f * px * i / campi;
                foreach (int s in new[] { -1, 1 })
                    l.Scatola(palo, cima + (i % 2) * 0.03f, palo, Listello.Per(0.95f + 0.05f * (i % 2)), x, 0.012f, s * pz);
            }

            foreach (int s in new[] { -1, 1 })
            foreach (float y in new[] { cima * 0.5f, cima - 0.03f })
                l.Scatola(2f * px + 0.05f, palo * 0.8f, palo * 0.75f, Nudo.Per(0.96f), 0f, y, s * (pz + palo * 0.85f));
            foreach (int s in new[] { -1, 1 })
                l.Scatola(palo * 0.75f, palo * 0.8f, 2f * pz + 0.04f, Nudo.Per(0.9f), s * (px - palo * 0.85f), cima - 0.03f - palo * 0.82f, 0f);
            float campo = 2f * px / campi;
            for (int i = 0; i < campi; i++)
            {
                float x0 = -px + campo * i, x1 = x0 + campo;
                Asta(l, new P3(x0, 0.04f, -pz - palo * 1.7f), new P3(x1, cima - 0.05f, -pz - palo * 1.7f), palo * 0.6f, Listello.Per(0.9f));
                if (i == campi - 1) Asta(l, new P3(x1, 0.04f, pz + palo * 1.7f), new P3(x0, cima - 0.05f, pz + palo * 1.7f), palo * 0.6f, Listello.Per(0.9f));
            }

            // Il tavolato davanti: tre assi affiancate, sui correnti di mezzo.
            for (int i = 0; i < 2; i++)
                l.Scatola(2f * px - 0.02f - i * 0.05f, 0.012f, 0.038f, Nudo.Per(1f - i * 0.06f), i * 0.012f, cima * 0.5f + palo * 0.8f, pz + 0.0f - i * 0.041f);

            // La scala a pioli, appoggiata davanti.
            Scala(l, -px * (stretto ? 0.35f : 0.62f), pz + 0.045f, cima * 0.9f);

            // La pila di assi, a strati incrociati, e un sacco di segatura.
            float bx = w - (stretto ? 0.13f : 0.2f);
            for (int i = 0; i < 3; i++)
                l.Scatola(stretto ? 0.15f : 0.26f, 0.016f, 0.036f, (i % 2 == 0 ? Nudo : Listello).Per(1f - i * 0.03f), bx + (i % 2) * 0.012f, 0.014f + i * 0.0165f, d * 0.42f - i * 0.006f, ry: i * 0.06f - 0.05f);
            Sdraiata(l, Macchia(0.2f, 0.13f, 3, 12, 0.25f), 0.012f, Segatura, bx - 0.1f, 0.014f, d * 0.1f);

            // La carrucola in cima, in fondo: braccio, ruota, corda e secchio.
            float gx = px * (stretto ? 0.1f : 0.45f), gy = cima + 0.1f;
            l.Scatola(palo, gy, palo, Listello, gx, 0.012f, -pz + palo * 1.1f);
            l.Scatola(palo * 0.9f, palo * 0.9f, 0.24f, Nudo, gx, gy - 0.01f, -pz + 0.11f);
            Asta(l, new P3(gx, gy - 0.1f, -pz + palo * 1.1f), new P3(gx, gy - 0.008f, -pz + 0.1f), palo * 0.6f, Listello.Per(0.9f));
            l.Cilindro(0.028f, 0.028f, 0.014f, Mattone, gx - 0.007f, gy - 0.035f, -pz + 0.2f, 14, rz: -Pi / 2f);
            l.Smusso = 0f;
            l.Scatola(0.007f, gy * 0.42f, 0.007f, Rgba.Hex(0xC9B48A), gx, gy * 0.58f - 0.035f, -pz + 0.226f);
            l.Smusso = 0.007f;
            l.Cilindro(0.026f, 0.02f, 0.04f, Ghisa.Per(1.5f), gx, gy * 0.58f - 0.07f, -pz + 0.226f, 12);
            return l.Finisci();
        }

        /// <summary>L'edificio a meta': muro in fondo intero, fianchi a scala, davanti basso con il vano della porta, travetti.</summary>
        private static void MezzoEdificio(Legnaiolo l, float fx, float fz, float alto, Rgba muro)
        {
            const float s = 0.03f, y = 0.047f;
            float h = Math.Max(0.16f, alto) * 1.02f;
            l.Taglio = Nudo;
            // In fondo: il muro con due finestre ancora vuote (tagli fino in cima: niente buchi nella sagoma).
            float q = fx * 0.36f, f = Math.Min(0.07f, fx * 0.18f);
            l.Sagoma(Punti(-fx, 0f, fx, 0f, fx, h, q + f, h, q + f, h * 0.4f, q - f, h * 0.4f, q - f, h, -q + f, h, -q + f, h * 0.4f, -q - f, h * 0.4f, -q - f, h, -fx, h),
                s, muro, 0f, y, -fz);
            foreach (int k in new[] { -1, 1 })
                l.Sagoma(Punti(-fz + 0.017f, 0f, fz - 0.017f, 0f, fz - 0.017f, h * 0.3f, fz * 0.4f, h * 0.3f, fz * 0.4f, h * 0.55f, -fz * 0.2f, h * 0.55f, -fz * 0.2f, h * 0.8f, -fz * 0.62f, h * 0.8f,
                    -fz * 0.62f, h - 0.004f, -fz + 0.017f, h - 0.004f), s * 0.94f, muro.Per(0.95f), k * (fx - 0.001f), y, 0f, ry: Pi / 2f);
            // Davanti: basso, col vano della porta, e i montanti nudi.
            float p = Math.Min(0.09f, fx * 0.3f);
            foreach (int k in new[] { -1, 1 })
            {
                float da = p, a = fx - 0.002f;
                l.Sagoma(Punti(k * da, 0f, k * a, 0f, k * a, h * 0.3f, k * (a - (a - da) * 0.45f), h * 0.3f, k * (a - (a - da) * 0.45f), h * 0.42f, k * da, h * 0.42f), s * 0.97f, muro, 0f, y, fz);
                l.Scatola(0.022f, h, 0.022f, Nudo, k * (p - 0.008f), y, fz - 0.03f);
            }

            l.Scatola(2f * p + 0.03f, 0.024f, 0.024f, Nudo.Per(0.95f), 0f, y + h - 0.002f, fz - 0.03f);
            // I travetti del tetto, dal muro in fondo verso il davanti: solo la prima meta'.
            int n = Math.Max(3, (int)Math.Round(fx * 2f / 0.2f));
            for (int i = 0; i < n; i++)
            {
                float x = -fx + 0.03f + (2f * fx - 0.06f) * i / (n - 1);
                l.Scatola(0.02f, 0.024f, i % 3 == 2 ? fz * 1.0f : fz * 1.5f, Nudo.Per(0.93f + 0.04f * (i % 2)), x, y + h + 0.0015f, -fz + (i % 3 == 2 ? fz * 0.5f : fz * 0.75f) - 0.03f);
            }

            l.Taglio = Taglio;
        }

        private static void Scala(Legnaiolo l, float x, float z, float alto)
        {
            const float mezza = 0.035f;
            float piede = 0.05f;
            foreach (int k in new[] { -1, 1 })
                Asta(l, new P3(x + k * mezza, 0f, z + piede), new P3(x + k * mezza * 0.85f, alto + 0.05f, z - 0.02f), 0.013f, Listello);
            int pioli = Math.Max(4, (int)(alto / 0.055f));
            for (int i = 1; i <= pioli; i++)
            {
                float u = i / (pioli + 0.6f);
                l.Cilindro(0.0055f, 0.0055f, 2f * mezza, Nudo, x - mezza, u * (alto + 0.05f), z + piede - u * (piede + 0.02f), 6, rz: -Pi / 2f);
            }
        }

        // ---------------------------------------------------------------- il palazzo dell'investitore

        /// <summary>
        /// Il palazzo dell'investitore: alto e stretto, verniciato lucido, le finestre incise fra lesene e fasce, il
        /// cornicione, l'insegna dorata. Lo stesso legno, ma un po' estraneo.
        /// </summary>
        public static EdificioDiLegno Palazzo(float largo, float profondo)
        {
            Rgba L(int rgb) { Rgba c = Rgba.Hex(rgb); return new Rgba(c.R, c.G, c.B, Legnaiolo.Lucido); }
            Rgba muro = L(0x8E97A3), chiaro = L(0xC7CCD1), vetro = L(0x33404D), tetto = L(0x4F5660), oro = L(0xD9AE3A), acceso = L(0xE9D9A8);
            const float zoccolo = 0.05f, piano = 0.135f;
            float w = largo - 0.05f, d = profondo - 0.05f;

            void Piani(Legnaiolo l, int da, int a)
            {
                float y0 = zoccolo + da * piano, h = (a - da) * piano;
                l.Scatola(w - 0.03f, h, d - 0.03f, vetro, 0f, y0, 0f);
                // Qualche finestra accesa, dentro le lesene.
                l.Smusso = 0f;
                for (int p = da; p < a; p++)
                    foreach (int s in new[] { -1, 1 })
                        l.Scatola((w - 0.06f) / 5f, piano * 0.5f, 0.004f, acceso, ((p * 2 + (s > 0 ? 1 : 3)) % 5 - 2) * (w - 0.03f) / 5f, zoccolo + p * piano + 0.045f, s * (d / 2f - 0.0145f));
                l.Smusso = 0.007f;
                for (int i = 0; i <= 5; i++)
                {
                    float x = -w / 2f + 0.015f + (w - 0.03f) * i / 5f;
                    foreach (int s in new[] { -1, 1 }) l.Scatola(0.024f, h - 0.002f, 0.024f, muro, x, y0 + 0.001f, s * (d / 2f - 0.013f));
                }

                for (int i = 1; i < 5; i++)
                {
                    float z = -d / 2f + 0.013f + (d - 0.026f) * i / 5f;
                    foreach (int s in new[] { -1, 1 }) l.Scatola(0.022f, h - 0.004f, 0.022f, muro.Per(0.96f), s * (w / 2f - 0.013f), y0 + 0.002f, z);
                }

                for (int p = da; p < a; p++) l.Scatola(w + 0.008f, 0.028f, d + 0.008f, chiaro, 0f, zoccolo + p * piano + 0.004f, 0f);
            }

            Legnaiolo basso = Nuovo(0.008f);
            basso.Taglio = null;
            basso.Scatola(largo, zoccolo, profondo, tetto);
            Piani(basso, 0, 2);
            // L'ingresso: pensilina e porta dorata.
            basso.Scatola(0.2f, 0.13f, 0.02f, oro, 0f, zoccolo - 0.002f, d / 2f + 0.006f);
            basso.Scatola(0.075f, 0.105f, 0.024f, vetro, -0.043f, zoccolo + 0.002f, d / 2f + 0.007f);
            basso.Scatola(0.075f, 0.105f, 0.024f, vetro, 0.043f, zoccolo + 0.002f, d / 2f + 0.007f);
            basso.Scatola(0.28f, 0.016f, 0.075f, tetto, 0f, zoccolo + 0.135f, d / 2f - 0.004f);

            void Cornicione(Legnaiolo l, float y)
            {
                l.Scatola(w + 0.015f, 0.03f, d + 0.015f, muro, 0f, y, 0f);
                l.Scatola(w + 0.045f, 0.022f, d + 0.045f, chiaro, 0f, y + 0.029f, 0f);
                l.Scatola(w + 0.01f, 0.018f, d + 0.01f, tetto, 0f, y + 0.05f, 0f);
            }

            void InsegnaDorata(Legnaiolo l, float y)
            {
                l.Scatola(0.24f, 0.02f, 0.07f, tetto, 0f, y - 0.004f, 0f);
                foreach (int s in new[] { -1, 1 }) l.Scatola(0.014f, 0.05f, 0.014f, muro, s * 0.07f, y + 0.012f, 0f);
                // Un brillante tagliato, a zone chiare e scure: ricchezza venuta da fuori.
                l.Sagoma(Punti(0f, 0f, 0.13f, 0.12f, 0.085f, 0.175f, -0.085f, 0.175f, -0.13f, 0.12f), 0.035f, oro, 0f, y + 0.045f, 0f);
                l.Smusso = 0f;
                l.Sagoma(Punti(0f, 0.022f, 0.045f, 0.116f, -0.045f, 0.116f), 0.039f, acceso, 0f, y + 0.045f, 0f);
                l.Sagoma(Punti(-0.075f, 0.128f, 0.075f, 0.128f, 0.055f, 0.16f, -0.055f, 0.16f), 0.039f, acceso, 0f, y + 0.045f, 0f);
                l.Smusso = 0.008f;
            }

            const int piani = 4;
            float su = zoccolo + 2 * piano, cima = zoccolo + piani * piano;
            Legnaiolo alto = Nuovo(0.008f), coperchio = Nuovo(0.008f);
            alto.Taglio = coperchio.Taglio = null;
            Piani(alto, 2, piani);
            Cornicione(alto, cima);
            InsegnaDorata(alto, cima + 0.068f);
            Cornicione(coperchio, su);
            InsegnaDorata(coperchio, su + 0.068f);
            return new EdificioDiLegno
            {
                Basso = basso.Finisci(), Alto = alto.Finisci(), Coperchio = coperchio.Finisci(), Cima = cima + 0.3f, CimaBasso = su,
                Tetto = cima + 0.068f, TettoBasso = su + 0.068f, Largo = largo
            };
        }

        // ---------------------------------------------------------------- bancarella e bottega

        /// <summary>La bancarella: banco, tenda a smerli inclinata, cassette di frutta, la bandierina del padrone.</summary>
        public static Forma Bancarella(Rgba bandiera, bool chiuso)
        {
            Legnaiolo l = Nuovo(0.0055f);
            Rgba C(Rgba c) => chiuso ? EdificiDiLegno.Spento(c) : c;
            Rgba rosa = Rgba.Hex(0xC9486E), panna = Rgba.Hex(0xF7EAD2);
            // Il banco, con le doghe davanti.
            l.Scatola(0.25f, 0.012f, 0.12f, C(Nudo), 0f, 0.068f, 0.02f);
            for (int i = 0; i < 5; i++) l.Scatola(0.043f, 0.066f, 0.014f, C((i % 2 == 0 ? Listello : Nudo).Per(0.94f)), -0.094f + i * 0.047f, 0.002f, 0.062f);
            foreach (int s in new[] { -1, 1 }) l.Scatola(0.014f, 0.066f, 0.08f, C(Listello.Per(0.85f)), s * 0.112f, 0.002f, 0.01f);
            // Quattro pali: dietro piu' alti.
            foreach (int s in new[] { -1, 1 })
            {
                l.Scatola(0.013f, 0.185f, 0.013f, C(Listello), s * 0.116f, 0f, 0.082f);
                l.Scatola(0.013f, 0.235f, 0.013f, C(Listello.Per(0.9f)), s * 0.116f, 0f, -0.082f);
            }

            // La tenda: strisce inclinate verso il davanti, ognuna col suo smerlo che pende.
            const int strisce = 6;
            float passo = 0.27f / strisce, pende = 0.3f;
            for (int i = 0; i < strisce; i++)
            {
                float x = -0.135f + passo * (i + 0.5f);
                Rgba c = C(i % 2 == 0 ? rosa : panna);
                l.Scatola(passo - 0.001f, 0.01f, 0.215f, c, x, 0.206f, 0f, rx: pende);
                var smerlo = new List<(float X, float Y)> { (-passo / 2f + 0.0008f, 0f), (-passo / 2f + 0.0008f, -0.018f) };
                Legnaiolo.Quadratica(smerlo, (-passo / 2f + 0.0008f, -0.018f), (0f, -0.05f), (passo / 2f - 0.0008f, -0.018f), 6);
                smerlo.Add((passo / 2f - 0.0008f, 0f));
                l.Sagoma(smerlo, 0.009f, c.Per(0.96f), x, 0.18f, 0.1f);
            }

            // Le cassette con la frutta (mezze palline tornite), inclinate verso chi compra.
            foreach ((float x, Rgba c) in new[] { (-0.075f, Rgba.Hex(0xB5342F)), (0.005f, Rgba.Hex(0xE3B63B)), (0.082f, Rgba.Hex(0x6E9C43)) })
            {
                l.Scatola(0.068f, 0.022f, 0.06f, C(Listello.Per(0.9f)), x, 0.079f, 0.028f);
                l.Smusso = 0f;
                for (int a = -1; a < 2; a++)
                for (int b = 0; b < 2; b++)
                    l.Tornio(new List<(float, float)> { (0.0095f, 0f), (0.0105f, 0.005f), (0.006f, 0.012f), (0f, 0.014f) }, C(c.Per(0.95f + 0.05f * ((a + b) & 1))), x + a * 0.02f, 0.1f, 0.017f + b * 0.022f, 8);
                l.Smusso = 0.0055f;
            }

            BandierinaDelPadrone(l, 0.105f, -0.07f, 0.33f, bandiera);
            if (chiuso) AsseInCroce(l, 0f, 0.045f, 0.078f, 0.2f);
            return l.Finisci();
        }

        /// <summary>La bottega: tettoia a un dente, banco da lavoro con la morsa, gli attrezzi appesi alla parete di fondo.</summary>
        public static Forma Bottega(Rgba bandiera, bool chiuso)
        {
            Legnaiolo l = Nuovo(0.0055f);
            Rgba C(Rgba c) => chiuso ? EdificiDiLegno.Spento(c) : c;
            Rgba mattone = Rgba.Hex(0xBD7347), acciaio = Rgba.Hex(0x9AA6AB);
            l.Scatola(0.26f, 0.01f, 0.2f, C(Listello.Per(0.75f)));
            l.Scatola(0.25f, 0.2f, 0.018f, C(mattone), 0f, 0.008f, -0.088f);
            // I fianchi a scivolo.
            foreach (int s in new[] { -1, 1 })
                l.Sagoma(Punti(-0.078f, 0f, 0.05f, 0f, 0.05f, 0.03f, -0.02f, 0.19f, -0.078f, 0.19f), 0.014f, C(mattone.Per(0.92f)), s * 0.117f, 0.009f, 0f, ry: -Pi / 2f);
            // La tettoia: tre assi embricate.
            for (int i = 0; i < 3; i++)
                l.Scatola(0.272f - i * 0.006f, 0.011f, 0.068f, C(Rgba.Hex(0x82939B).Per(1f - i * 0.05f)), 0f, 0.208f - i * 0.008f, -0.07f + i * 0.05f, rx: 0.2f);
            // Il banco con la morsa.
            l.Scatola(0.2f, 0.014f, 0.065f, C(Nudo), 0f, 0.07f, 0.045f);
            foreach (float x in new[] { -0.085f, 0.085f })
            foreach (float z in new[] { 0.02f, 0.068f })
                l.Scatola(0.014f, 0.064f, 0.014f, C(Listello), x, 0.008f, z);
            l.Scatola(0.03f, 0.026f, 0.02f, C(acciaio.Per(0.7f)), -0.06f, 0.082f, 0.062f);
            l.Cilindro(0.004f, 0.004f, 0.036f, C(acciaio), -0.06f, 0.094f, 0.07f, 8, rx: Pi / 2f);
            l.Scatola(0.07f, 0.01f, 0.02f, C(Rgba.Hex(0xE8B53F)), 0.035f, 0.083f, 0.045f, ry: 0.4f);
            // Gli attrezzi appesi: martello, sega, squadra.
            l.Smusso = 0.003f;
            l.Scatola(0.007f, 0.06f, 0.008f, C(Nudo), -0.07f, 0.108f, -0.074f);
            l.Scatola(0.032f, 0.016f, 0.012f, C(acciaio.Per(0.7f)), -0.07f, 0.16f, -0.073f);
            l.Taglio = null;
            l.Sagoma(Punti(-0.04f, 0f, 0.03f, -0.004f, 0.03f, 0.024f, -0.04f, 0.012f), 0.007f, C(acciaio.Per(1.15f)), 0.005f, 0.135f, -0.0745f);
            l.Sagoma(Punti(0.03f, -0.008f, 0.052f, -0.004f, 0.05f, 0.028f, 0.03f, 0.024f), 0.01f, C(Listello), 0.005f, 0.135f, -0.0745f);
            l.Sagoma(Punti(0f, 0f, 0.034f, 0f, 0.034f, 0.009f, 0.009f, 0.009f, 0.009f, 0.05f, 0f, 0.05f), 0.007f, C(Rgba.Hex(0xE8B53F)), 0.072f, 0.12f, -0.0745f);
            l.Smusso = 0.0055f;
            BandierinaDelPadrone(l, 0.105f, -0.07f, 0.33f, bandiera);
            if (chiuso) AsseInCroce(l, 0f, 0.045f, 0.088f, 0.2f);
            return l.Finisci();
        }

        private static void BandierinaDelPadrone(Legnaiolo l, float x, float z, float alto, Rgba colore)
        {
            float prima = l.Smusso;
            l.Cilindro(0.006f, 0.007f, alto, Ghisa.Per(1.3f), x, 0f, z, 8);
            l.Smusso = 0.004f;
            Rgba? taglio = l.Taglio;
            l.Taglio = null;
            var p = Punti(0.004f, -0.045f);
            Legnaiolo.Quadratica(p, (0.004f, -0.045f), (0.04f, -0.06f), (0.075f, -0.04f), 5);
            Legnaiolo.Quadratica(p, (0.075f, -0.04f), (0.1f, -0.028f), (0.125f, -0.038f), 5);
            p.Add((0.11f, -0.002f));
            p.Add((0.125f, 0.034f));
            Legnaiolo.Quadratica(p, (0.125f, 0.034f), (0.1f, 0.044f), (0.075f, 0.032f), 5);
            Legnaiolo.Quadratica(p, (0.075f, 0.032f), (0.04f, 0.012f), (0.004f, 0.027f), 5);
            l.Sagoma(p, 0.014f, colore, x, alto - 0.036f, z);
            l.Taglio = taglio;
            l.Smusso = prima;
        }

        private static void AsseInCroce(Legnaiolo l, float x, float y, float z, float lungo)
        {
            foreach (int k in new[] { -1, 1 })
            {
                l.Spingi(x, y, z + k * 0.006f, rz: k * 0.4f);
                l.Scatola(lungo, 0.024f, 0.01f, Rgba.Hex(0xB98D57).Per(1f + k * 0.04f), 0f, -0.012f, 0f);
                l.Togli();
            }
        }

        // ---------------------------------------------------------------- campo, piazza, parco

        /// <summary>Una panchina sagomata, larga <paramref name="largo"/>: guarda verso +z.</summary>
        private static void Panchina(Legnaiolo l, float x, float y, float z, float largo, Rgba c, float gira = 0f)
        {
            l.Spingi(x, y, z, ry: gira);
            foreach (int s in new[] { -1, 1 })
                l.Sagoma(Punti(-0.045f, 0f, -0.025f, 0f, -0.018f, 0.03f, 0.025f, 0.03f, 0.03f, 0f, 0.048f, 0f, 0.042f, 0.052f, -0.03f, 0.05f, -0.052f, 0.115f, -0.068f, 0.11f), 0.018f,
                    Ghisa.Per(1.2f), s * largo * 0.4f, 0f, 0f, ry: -Pi / 2f);
            for (int i = 0; i < 3; i++) l.Scatola(largo, 0.012f, 0.022f, c.Per(1f - i * 0.03f), 0f, 0.051f, 0.032f - i * 0.026f);
            for (int i = 0; i < 2; i++) l.Scatola(largo, 0.02f, 0.01f, c.Per(0.95f), 0f, 0.072f + i * 0.026f, -0.032f - i * 0.008f, rx: -0.25f);
            l.Togli();
        }

        /// <summary>La fontana tornita: vasca a gradino, acqua, calice e pigna.</summary>
        private static void Fontana(Legnaiolo l, float x, float y, float z, float raggio, float alto)
        {
            float r = raggio;
            l.Tornio(new List<(float, float)>
            {
                (0f, 0f), (r, 0f), (r, 0.022f), (r * 0.9f, 0.032f), (r * 0.88f, 0.062f), (r * 0.98f, 0.076f), (r * 0.98f, 0.088f), (r * 0.8f, 0.09f), (r * 0.78f, 0.06f)
            }, Pietra, x, y, z, 24);
            l.Cilindro(r * 0.785f, r * 0.785f, 0.012f, Acqua, x, y + 0.058f, z, 24);
            l.Tornio(new List<(float, float)>
            {
                (r * 0.26f, 0.06f), (r * 0.16f, 0.085f), (r * 0.12f, alto * 0.45f), (r * 0.18f, alto * 0.52f), (r * 0.46f, alto * 0.62f), (r * 0.48f, alto * 0.68f), (r * 0.16f, alto * 0.69f),
                (r * 0.1f, alto * 0.78f), (r * 0.17f, alto * 0.86f), (r * 0.12f, alto * 0.95f), (0f, alto)
            }, Pietra.Per(0.95f), x, y, z, 18);
            l.Cilindro(r * 0.4f, r * 0.4f, 0.008f, Acqua.Per(1.08f), x, y + alto * 0.68f, z, 16);
        }

        /// <summary>Il campo sportivo: prato a fasce, righe dipinte, porte con la rete di listelli, panchine, bandierine d'angolo.</summary>
        public static Forma Campo(float largo, float profondo, bool chiuso)
        {
            Legnaiolo l = Nuovo(0.007f);
            Rgba C(Rgba c) => chiuso ? EdificiDiLegno.Spento(c) : c;
            Rgba prato = Rgba.Hex(0x6E9F56), riga = Rgba.Hex(0xF6EFDC);
            l.Scatola(largo, 0.018f, profondo, C(Nudo));
            float w = largo - 0.05f, d = profondo - 0.05f;
            const int fasce = 8;
            l.Smusso = 0f;
            for (int i = 0; i < fasce; i++)
                l.Scatola(w / fasce, 0.014f, d, C(prato.Per(i % 2 == 0 ? 1f : 0.9f)), -w / 2f + (i + 0.5f) * w / fasce, 0.016f, 0f);
            const float su = 0.0285f, s = 0.016f;
            float rx = w / 2f - 0.05f, rz = d / 2f - 0.04f;
            foreach (int k in new[] { -1, 1 })
            {
                l.Scatola(2f * rx + s, 0.004f, s, C(riga), 0f, su, k * rz);
                l.Scatola(s, 0.0044f, 2f * rz - s, C(riga), k * rx, su, 0f);
                l.Scatola(s, 0.004f, rz * 1.1f, C(riga), k * (rx - 0.2f), su, 0f);
                foreach (int j in new[] { -1, 1 }) l.Scatola(0.2f - s, 0.0036f, s, C(riga), k * (rx - 0.1f), su, j * rz * 0.55f);
            }

            l.Scatola(s, 0.0044f, 2f * rz - s, C(riga), 0f, su, 0f);
            Sdraiata(l, Legnaiolo.Arco(0.105f, s, 0.09f, Pi - 0.09f, passi: 16), 0.004f, C(riga), 0f, su, 0f);
            Sdraiata(l, Legnaiolo.Arco(0.105f, s, Pi + 0.09f, 2f * Pi - 0.09f, passi: 16), 0.004f, C(riga), 0f, su, 0f);

            // Le porte: pali bianchi e la rete di listelli sottili dietro.
            l.Smusso = 0.005f;
            foreach (int k in new[] { -1, 1 })
            {
                float x = k * rx, y = 0.028f;
                foreach (int j in new[] { -1, 1 }) l.Scatola(0.02f, 0.15f, 0.02f, C(riga), x, y, j * 0.15f);
                l.Scatola(0.022f, 0.02f, 0.324f, C(riga), x, y + 0.148f, 0f);
                l.Smusso = 0f;
                for (int i = 1; i < 6; i++) Asta(l, new P3(x + k * 0.012f, y + 0.152f, -0.15f + i * 0.05f), new P3(x + k * 0.055f, y, -0.15f + i * 0.05f), 0.0055f, C(Listello));
                foreach (float u in new[] { 0.25f, 0.5f, 0.75f }) l.Scatola(0.006f, 0.006f, 0.3f, C(Listello), x + k * (0.012f + 0.043f * u), y + 0.152f * (1f - u), 0f);
                l.Smusso = 0.005f;
                foreach (int j in new[] { -1, 1 })
                {
                    l.Cilindro(0.005f, 0.006f, 0.1f, C(Nudo), k * rx, 0.028f, j * rz, 6);
                    l.Sagoma(Punti(0f, 0f, -k * 0.05f, -0.018f, 0f, -0.036f), 0.007f, C(Rgba.Hex(0xE3B23C)), k * rx, 0.128f, j * rz);
                }
            }

            foreach (float x in new[] { -0.28f, 0.28f }) Panchina(l, x, 0.016f, -d / 2f + 0.03f, 0.26f, C(Rgba.Hex(0x9C6A3A)));
            // L'insegna col pallone, su due pali in fondo.
            if (!chiuso)
            {
                foreach (int k in new[] { -1, 1 }) l.Scatola(0.018f, 0.2f, 0.018f, Listello, k * 0.1f, 0.016f, -d / 2f + 0.012f);
                l.Spingi(0f, 0f, -d / 2f + 0.012f, sx: 0.55f, sy: 0.55f, sz: 0.4f);
                EdificiDiLegno.InsegnaSu(l, new EdificiDiLegno.Programma { Insegna = EdificiDiLegno.Insegna.Pallone, Colore = EdificiDiLegno.Verde }, 0.4f);
                l.Togli();
            }
            else AsseInCroce(l, 0f, 0.09f, d / 2f - 0.02f, 0.4f);
            return l.Finisci();
        }

        /// <summary>La piazza: lastre di due toni, la fontana tornita, le panchine, l'obelisco con la punta d'oro in fondo.</summary>
        public static Forma Piazza(float largo, float profondo, float altezzaOpera, bool chiuso)
        {
            Legnaiolo l = Nuovo(0.008f);
            Rgba C(Rgba c) => chiuso ? EdificiDiLegno.Spento(c) : c;
            l.Scatola(largo, 0.02f, profondo, C(PietraScura));
            const int nx = 8, nz = 4;
            float lx = (largo - 0.04f) / nx, lz = (profondo - 0.04f) / nz;
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                l.Scatola(lx - 0.006f, 0.014f, lz - 0.006f, C(Pietra.Per(((i + j) & 1) == 0 ? 1f : 0.88f)), -largo / 2f + 0.02f + (i + 0.5f) * lx, 0.018f, -profondo / 2f + 0.02f + (j + 0.5f) * lz);
            const float y = 0.031f;
            Fontana(l, 0f, y, 0.02f, 0.2f, 0.26f);
            foreach (float x in new[] { -0.52f, 0.52f }) Panchina(l, x, y, profondo / 2f - 0.14f, 0.26f, C(Rgba.Hex(0x9C6A3A)), Pi);
            // L'obelisco: plinto a gradini, fusto rastremato a quattro facce, punta dorata.
            float ox = 0.5f, oz = -profondo / 2f + 0.1f;
            l.Scatola(0.19f, 0.03f, 0.15f, C(PietraScura), ox, y, oz);
            l.Scatola(0.14f, 0.04f, 0.12f, C(Pietra.Per(0.92f)), ox, y + 0.029f, oz);
            float fusto = altezzaOpera - 0.09f - (y + 0.066f);
            l.Cilindro(0.036f, 0.058f, fusto, C(Pietra), ox, y + 0.066f, oz, 4, ry: Pi / 4f);
            l.Cilindro(0f, 0.037f, 0.09f, C(Oro), ox, altezzaOpera - 0.092f, oz, 4, ry: Pi / 4f);
            // Due vasi con l'alloro, in fondo a sinistra.
            foreach (float x in new[] { -0.66f, -0.38f })
            {
                l.Tornio(new List<(float, float)> { (0f, 0f), (0.03f, 0f), (0.045f, 0.05f), (0.05f, 0.06f), (0.036f, 0.062f), (0f, 0.062f) }, C(Rgba.Hex(0xB3623F)), x, y, oz, 12);
                l.Tornio(new List<(float, float)> { (0.012f, 0.058f), (0.06f, 0.09f), (0.066f, 0.13f), (0.04f, 0.19f), (0f, 0.23f) }, C(Foglia), x, y, oz, 12);
            }

            if (chiuso) AsseInCroce(l, 0f, 0.1f, profondo / 2f - 0.03f, 0.4f);
            return l.Finisci();
        }

        /// <summary>Il parco: vialetto, prato, panchina, fontana tornita, tre alberi nelle tre forme del bordo.</summary>
        public static Forma Parco(float largo, float profondo)
        {
            Legnaiolo l = Nuovo(0.008f);
            l.Scatola(largo, 0.014f, profondo, Rgba.Hex(0xE4D3AB));
            l.Taglio = Rgba.Hex(0x86A857);
            float w = largo - 0.12f, d = profondo - 0.12f;
            Sdraiata(l, Macchia(w, d, 7, 26, 0.05f), 0.014f, Rgba.Hex(0x7FA85A), 0f, 0.012f, 0f);
            l.Taglio = Taglio;
            // Il vialetto di sassi tondi, dalla panchina alla fontana.
            for (int i = 0; i < 5; i++)
                l.Cilindro(0.042f, 0.046f, 0.006f, Rgba.Hex(0xE9D9B4).Per(0.95f + 0.05f * (i % 2)), -0.33f + i * 0.092f, 0.025f, 0.2f - i * 0.045f, 10);
            Panchina(l, -0.35f, 0.025f, profondo / 2f - 0.17f, 0.4f, Rgba.Hex(0xA8713F));
            Fontana(l, 0.3f, 0.025f, 0.02f, 0.21f, 0.23f);
            foreach ((float x, int k) in new[] { (-0.63f, 0), (-0.03f, 1), (0.57f, 2) }) Alberello(l, x, 0.024f, -profondo / 2f + 0.21f, k);
            // Un'aiuola bassa davanti a destra.
            foreach ((float x, Rgba c) in new[] { (0.5f, Rgba.Hex(0xF4E3B5)), (0.58f, Rgba.Hex(0xC9486E)), (0.66f, Rgba.Hex(0xE6B53C)) })
            {
                l.Cilindro(0.005f, 0.006f, 0.05f, Foglia, x, 0.024f, profondo / 2f - 0.17f, 6);
                l.Tornio(new List<(float, float)> { (0f, 0f), (0.024f, 0.012f), (0.026f, 0.022f), (0f, 0.03f) }, c, x, 0.07f, profondo / 2f - 0.17f, 8);
            }

            return l.Finisci();
        }

        /// <summary>Un albero basso del parco (al piu' 0.44), in una delle tre forme del bordo: a strati, tondo, a goccia.</summary>
        public static void Alberello(Legnaiolo l, float x, float y, float z, int forma)
        {
            Rgba tronco = TavolaDiLegno.Tronco;
            l.Cilindro(0.018f, 0.026f, 0.16f, tronco, x, y, z, 8);
            switch (forma % 3)
            {
                case 0:
                    foreach ((float r, float h, Rgba c) in new[] { (0.165f, 0.09f, Rgba.Hex(0x41784A)), (0.13f, 0.19f, Rgba.Hex(0x558E52)), (0.09f, 0.29f, Rgba.Hex(0x6DA25C)) })
                        l.Cilindro(0.012f, r, 0.15f, c, x, y + h, z, 14);
                    break;
                case 1:
                    // La chioma tonda: tornita a dischi, non una palla liscia.
                    l.Tornio(new List<(float, float)>
                    {
                        (0f, 0f), (0.09f, 0.012f), (0.14f, 0.055f), (0.128f, 0.075f), (0.165f, 0.115f), (0.165f, 0.15f), (0.135f, 0.185f), (0.142f, 0.2f), (0.1f, 0.255f), (0.045f, 0.285f), (0f, 0.29f)
                    }, Rgba.Hex(0x6F9C4E), x, y + 0.12f, z, 14);
                    break;
                default:
                    l.Tornio(new List<(float, float)> { (0f, 0f), (0.085f, 0.03f), (0.125f, 0.09f), (0.122f, 0.14f), (0.085f, 0.23f), (0.035f, 0.31f), (0f, 0.34f) }, Rgba.Hex(0x4F8650), x, y + 0.09f, z, 14);
                    break;
            }
        }

        /// <summary>Il cantiere del parco: terra smossa, staccionata di listelli, alberelli da piantare coricati, badile.</summary>
        public static Forma CantiereDelParco(float largo, float profondo, float recinto)
        {
            Legnaiolo l = Nuovo(0.006f);
            l.Taglio = Segatura.Per(0.8f);
            l.Scatola(largo, 0.015f, profondo, Terra);
            Sdraiata(l, Macchia(0.5f, 0.32f, 9, 16, 0.2f), 0.035f, Terra.Per(0.86f), 0.25f, 0.012f, -0.08f);
            Sdraiata(l, Macchia(0.3f, 0.2f, 21, 14, 0.2f), 0.03f, Terra.Per(0.95f), 0.27f, 0.045f, -0.07f);
            l.Taglio = Taglio;
            float w = largo / 2f - 0.04f, d = profondo / 2f - 0.04f;
            void Steccato(P3 a, P3 b)
            {
                P3 v = b - a;
                int n = Math.Max(2, (int)Math.Round(v.Lunghezza / 0.17f));
                float gira = (float)Math.Atan2(-v.Z, v.X);
                foreach (float y in new[] { recinto * 0.35f, recinto * 0.72f })
                    l.Scatola(v.Lunghezza, 0.014f, 0.01f, Nudo.Per(0.95f), (a.X + b.X) / 2f, y, (a.Z + b.Z) / 2f, ry: gira);
                for (int i = 0; i < n; i++)
                {
                    P3 q = a + v * ((i + 0.5f) / n);
                    l.Spingi(q.X, 0.01f, q.Z, ry: gira);
                    float h = recinto - 0.012f - (i % 3) * 0.006f;
                    l.Sagoma(Punti(-0.02f, 0f, 0.02f, 0f, 0.02f, h - 0.02f, 0f, h, -0.02f, h - 0.02f), 0.024f, (i % 2 == 0 ? Listello : Nudo).Per(0.97f));
                    l.Togli();
                }
            }

            Steccato(new P3(-w, 0f, d - 0.06f), new P3(w, 0f, d - 0.06f));
            Steccato(new P3(-w, 0f, -d), new P3(w, 0f, -d));
            Steccato(new P3(-w - 0.012f, 0f, -d + 0.02f), new P3(-w - 0.012f, 0f, d - 0.08f));
            Steccato(new P3(w + 0.012f, 0f, -d + 0.02f), new P3(w + 0.012f, 0f, d - 0.08f));
            // Un alberello gia' in piedi, uno coricato, il badile piantato nel mucchio.
            Alberello(l, -0.5f, 0.012f, -0.12f, 0);
            l.Spingi(-0.2f, 0.09f, 0.12f, rz: -Pi / 2f, ry: 0.3f, sx: 0.55f, sy: 0.7f, sz: 0.55f);
            Alberello(l, 0f, 0f, 0f, 2);
            l.Togli();
            Asta(l, new P3(0.3f, 0.06f, -0.06f), new P3(0.36f, 0.25f, -0.09f), 0.012f, Listello);
            l.Scatola(0.045f, 0.012f, 0.012f, Listello.Per(0.85f), 0.361f, 0.246f, -0.09f);
            return l.Finisci();
        }

        // ---------------------------------------------------------------- le mosse del rivale

        /// <summary>L'anello di legno dipinto che si posa sull'isolato: tornito, con il filo chiaro; raggio esterno 1.</summary>
        public static Forma AnelloDellaMossa(Rgba colore)
        {
            Legnaiolo l = Nuovo(0f);
            l.Taglio = null;
            l.Tornio(new List<(float, float)> { (0.9f, 0f), (1f, 0f), (1.006f, 0.02f), (0.992f, 0.05f), (0.972f, 0.058f), (0.928f, 0.058f), (0.908f, 0.05f), (0.894f, 0.02f), (0.9f, 0f) }, colore, n: 56);
            l.Tornio(new List<(float, float)> { (0.965f, 0.05f), (0.962f, 0.0615f), (0.938f, 0.0615f), (0.935f, 0.05f) }, BiancoVernice, n: 56);
            return l.Finisci();
        }

        /// <summary>Un pedone tornito: gli uomini del rivale in marcia.</summary>
        public static Forma Pedone(Rgba colore)
        {
            Legnaiolo l = Nuovo(0f);
            l.Tornio(new List<(float, float)>
            {
                (0f, 0f), (0.085f, 0f), (0.088f, 0.022f), (0.07f, 0.04f), (0.045f, 0.06f), (0.034f, 0.12f), (0.032f, 0.15f), (0.052f, 0.162f), (0.05f, 0.175f), (0.03f, 0.18f)
            }, colore, n: 14);
            l.Tornio(new List<(float, float)> { (0.028f, 0.176f), (0.05f, 0.19f), (0.062f, 0.215f), (0.055f, 0.245f), (0.03f, 0.265f), (0f, 0.27f) }, colore.Per(1.06f), n: 14);
            l.Cilindro(0.0885f, 0.0895f, 0.008f, Fuliggine, 0f, 0.008f, 0f, 14);
            return l.Finisci();
        }

        // ---------------------------------------------------------------- i cartelli degli eventi

        /// <summary>Quale cartello sta sull'isolato: uno solo, il piu' importante.</summary>
        public enum Cartello { Nessuno, Influenza, Sciopero, Elezioni, Traguardo, SiUnisce }

        public const float AltezzaCartello = 0.66f;

        /// <summary>Un cartello di legno piantato sul marciapiede (base a 0), piatto verso chi guarda.</summary>
        public static Forma FormaCartello(Cartello quale)
        {
            Legnaiolo l = Nuovo(0.009f);
            Rgba verde = Rgba.Hex(0x2F8A57), scritto = Rgba.Hex(0x4A3A2E);
            void Palo(float x, float alto, float inclina = 0f)
            {
                l.Scatola(0.032f, alto, 0.024f, Listello, x, 0f, -0.018f, rz: inclina);
            }

            switch (quale)
            {
                case Cartello.Influenza:
                    l.Cilindro(0.07f, 0.09f, 0.03f, Taglio, 0f, 0f, 0f, 12);
                    Palo(0f, 0.6f);
                    // La tavola bianca stondata, l'orlo e la croce verde in rilievo.
                    l.Sagoma(Stondato(0.34f, 0.3f, 0.05f), 0.026f, BiancoVernice, 0f, 0.5f, 0.006f);
                    l.Taglio = verde.Per(0.8f);
                    l.Sagoma(Punti(-0.04f, -0.105f, 0.04f, -0.105f, 0.04f, -0.04f, 0.105f, -0.04f, 0.105f, 0.04f, 0.04f, 0.04f, 0.04f, 0.105f, -0.04f, 0.105f, -0.04f, 0.04f, -0.105f, 0.04f,
                        -0.105f, -0.04f, -0.04f, -0.04f), 0.02f, verde, 0f, 0.5f, 0.022f);
                    l.Taglio = Taglio;
                    foreach (int k in new[] { -1, 1 }) l.Cilindro(0.007f, 0.009f, 0.008f, Chiodo, k * 0.135f, 0.615f, 0.017f, 8, rx: Pi / 2f);
                    break;
                case Cartello.Sciopero:
                    // Tre cartelli piantati un po' storti: il pugno, le righe scritte, il divieto.
                    foreach ((float x, float a, float alto, int k) in new[] { (-0.17f, 0.14f, 0.42f, 0), (0.16f, -0.12f, 0.44f, 2), (0f, 0.02f, 0.5f, 1) })
                    {
                        l.Spingi(x, 0f, k == 1 ? 0.045f : 0f, rz: a);
                        l.Scatola(0.024f, alto, 0.018f, Listello, 0f, 0f, -0.016f);
                        Rgba fondo = k == 0 ? Rgba.Hex(0xE6B53C) : k == 1 ? RossoVernice : BiancoVernice;
                        l.Sagoma(Stondato(0.23f, 0.17f, 0.018f), 0.02f, fondo, 0f, alto, 0f);
                        if (k == 1) l.Sagoma(Pugno(), 0.012f, BiancoVernice, 0f, alto - 0.068f, 0.013f);
                        else
                        {
                            l.Smusso = 0f;
                            for (int r = 0; r < 3; r++)
                                l.Sagoma(Punti(-0.085f, -0.01f, (r == 2 ? 0.03f : 0.085f), -0.008f, (r == 2 ? 0.03f : 0.085f), 0.01f, -0.085f, 0.008f), 0.006f, k == 0 ? scritto : RossoVernice, 0f, alto + 0.045f - r * 0.043f, 0.0115f);
                            l.Smusso = 0.009f;
                        }

                        l.Togli();
                    }

                    break;
                case Cartello.Traguardo:
                    // T71: una stella dorata intagliata su un palo, con la coccarda e una tavoletta di tre tacche (3, 5, 7).
                    l.Cilindro(0.08f, 0.1f, 0.03f, Taglio, 0f, 0f, 0f, 12);
                    Palo(0f, 0.5f);
                    foreach (int k in new[] { -1, 1 })
                        l.Sagoma(Punti(k * 0.005f, 0f, k * 0.03f, -0.17f, k * 0.062f, -0.145f, k * 0.09f, -0.165f, k * 0.075f, 0f), 0.014f, RossoVernice, 0f, 0.46f, 0f);
                    l.Taglio = Rgba.Hex(0xB07A1E);
                    l.Sagoma(Stella(0.17f, 0.075f), 0.03f, Rgba.Hex(0xE9B83A), 0f, 0.52f, 0.012f);
                    l.Sagoma(Stella(0.085f, 0.038f), 0.014f, Rgba.Hex(0xF6D777), 0f, 0.52f, 0.032f);
                    l.Taglio = Taglio;
                    l.Sagoma(Stondato(0.26f, 0.085f, 0.015f), 0.02f, BiancoVernice, 0f, 0.2f, 0.004f);
                    l.Smusso = 0f;
                    for (int k = -1; k <= 1; k++) l.Sagoma(Punti(k * 0.07f - 0.013f, -0.024f, k * 0.07f + 0.013f, -0.024f, k * 0.07f + 0.013f, 0.024f, k * 0.07f - 0.013f, 0.024f), 0.008f, scritto, 0f, 0.2f, 0.0175f);
                    break;
                case Cartello.SiUnisce:
                    // T71: la bandiera del tuo colore, tagliata a onda in un listello, con il segno di spunta bianco.
                    l.Cilindro(0.07f, 0.09f, 0.03f, Taglio, 0f, 0f, 0f, 12);
                    Palo(-0.13f, 0.62f);
                    Rgba tuo = Rgba.Hex(0x3B82F6);
                    l.Taglio = tuo.Per(0.75f);
                    l.Sagoma(Punti(0f, 0f, 0.09f, 0.014f, 0.18f, -0.008f, 0.3f, 0.012f, 0.262f, 0.1f, 0.3f, 0.2f, 0.18f, 0.182f, 0.09f, 0.204f, 0f, 0.19f), 0.026f, tuo, -0.12f, 0.4f, 0f);
                    l.Taglio = Taglio;
                    l.Smusso = 0.004f;
                    l.Sagoma(Punti(-0.055f, 0.004f, -0.014f, -0.04f, 0.066f, 0.04f, 0.046f, 0.06f, -0.014f, 0f, -0.036f, 0.024f), 0.012f, BiancoVernice, 0.01f, 0.495f, 0.019f);
                    break;
                case Cartello.Elezioni:
                    // L'urna col coperchio e la scheda, e dietro la bacheca coi manifesti.
                    foreach (int k in new[] { -1, 1 }) l.Scatola(0.026f, 0.56f, 0.022f, Listello, k * 0.2f, 0f, -0.07f);
                    l.Scatola(0.46f, 0.24f, 0.02f, Nudo, 0f, 0.3f, -0.052f);
                    l.Scatola(0.5f, 0.022f, 0.05f, Taglio, 0f, 0.555f, -0.058f);
                    foreach ((float x, Rgba c, float a) in new[] { (-0.14f, Rgba.Hex(0x7A4C8F), 0.05f), (0f, Rgba.Hex(0xE6B53C), -0.03f), (0.14f, Rgba.Hex(0x3E8E56), 0.04f) })
                    {
                        l.Spingi(x, 0.42f, -0.039f, rz: a);
                        l.Smusso = 0.004f;
                        l.Sagoma(Punti(-0.055f, -0.09f, 0.055f, -0.09f, 0.055f, 0.09f, -0.055f, 0.09f), 0.01f, BiancoVernice);
                        l.Smusso = 0f;
                        l.Sagoma(Legnaiolo.Cerchio(0.03f, 0f, 0.035f, 14), 0.014f, c);
                        foreach (float y in new[] { -0.03f, -0.055f }) l.Sagoma(Punti(-0.035f, y - 0.007f, 0.035f, y - 0.007f, 0.035f, y + 0.007f, -0.035f, y + 0.007f), 0.013f, scritto);
                        l.Smusso = 0.009f;
                        l.Togli();
                    }

                    l.Scatola(0.24f, 0.16f, 0.13f, Rgba.Hex(0xB98A50), 0f, 0f, 0.08f);
                    l.Scatola(0.265f, 0.028f, 0.155f, Rgba.Hex(0x8F5A30), 0f, 0.158f, 0.08f);
                    l.Smusso = 0f;
                    l.Scatola(0.12f, 0.004f, 0.02f, Fuliggine, 0f, 0.1845f, 0.08f);
                    l.Smusso = 0.004f;
                    l.Sagoma(Punti(-0.045f, 0f, 0.045f, 0f, 0.045f, 0.07f, -0.045f, 0.07f), 0.01f, BiancoVernice, 0.005f, 0.17f, 0.08f, rz: 0.08f);
                    l.Smusso = 0f;
                    l.Sagoma(Punti(-0.05f, -0.004f, -0.012f, -0.042f, 0.055f, 0.034f, 0.038f, 0.048f, -0.012f, -0.008f, -0.034f, 0.014f), 0.008f, verde, 0f, 0.08f, 0.147f);
                    break;
            }

            return l.Finisci();
        }

        /// <summary>Una stella a cinque punte, centrata, in senso antiorario.</summary>
        private static List<(float X, float Y)> Stella(float fuori, float dentro)
        {
            var p = new List<(float X, float Y)>();
            for (int i = 0; i < 10; i++)
            {
                float a = Pi / 2f + i * Pi / 5f, r = i % 2 == 0 ? fuori : dentro;
                p.Add(((float)Math.Cos(a) * r, (float)Math.Sin(a) * r));
            }

            return p;
        }

        private static List<(float X, float Y)> Stondato(float largo, float alto, float r)
        {
            var p = new List<(float X, float Y)>();
            float w = largo / 2f - r, h = alto / 2f - r;
            foreach ((float x, float y, float da) in new[] { (w, -h, -Pi / 2f), (w, h, 0f), (-w, h, Pi / 2f), (-w, -h, Pi) })
                for (int i = 0; i <= 4; i++)
                {
                    float a = da + i * Pi / 8f;
                    p.Add((x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r));
                }

            return p;
        }

        /// <summary>Un pugno chiuso stilizzato, per lo sciopero (un segno sul cartello: chi si piega non alza mai le braccia).</summary>
        private static List<(float X, float Y)> Pugno() => Punti(-0.028f, 0f, 0.026f, 0f, 0.03f, 0.045f, 0.05f, 0.066f, 0.05f, 0.118f, 0.03f, 0.13f, 0.022f, 0.122f, 0.008f, 0.134f, -0.004f, 0.124f,
            -0.018f, 0.134f, -0.028f, 0.122f, -0.044f, 0.124f, -0.05f, 0.066f, -0.034f, 0.05f);

        // ---------------------------------------------------------------- il lampeggiante

        /// <summary>La cupola del lampeggiante, in una scatola 1 x 1 x 1 centrata (la mappa la scala come il pezzo di prima).</summary>
        public static Forma Cupola()
        {
            Legnaiolo l = Nuovo(0f);
            l.Tornio(new List<(float, float)> { (0f, -1f), (0.5f, -1f), (0.52f, -0.8f), (0.44f, -0.7f), (0.44f, 0.1f), (0.36f, 0.6f), (0.2f, 0.92f), (0f, 1f) }, new Rgba(1f, 1f, 1f), n: 16);
            return l.Finisci();
        }
    }
}
