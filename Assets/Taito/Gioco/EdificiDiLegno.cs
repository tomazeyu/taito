using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un edificio di legno: il piano terra, i piani di sopra (si tolgono se coprono la gente) e il coperchio che li sostituisce.</summary>
    public sealed class EdificioDiLegno
    {
        public Forma Basso;

        /// <summary>I piani di sopra, il tetto e l'insegna; null se l'edificio ha un piano solo.</summary>
        public Forma Alto;

        /// <summary>Al posto dei piani di sopra tolti: un tetto piatto e l'insegna, sul piano terra.</summary>
        public Forma Coperchio;

        /// <summary>La cima di tutto l'edificio (con l'insegna) e quella del piano terra, nello spazio del lotto.</summary>
        public float Cima, CimaBasso;

        /// <summary>Il tetto senza insegna: con tutti i piani e col coperchio (dove si posa il lampeggiante).</summary>
        public float Tetto, TettoBasso;

        /// <summary>Dove va il centro della forma nel lotto (z), e la sua larghezza.</summary>
        public float Z, Largo;

        /// <summary>Gia' fatto stretto (il piccolo): la mappa non deve schiacciarlo un'altra volta.</summary>
        public bool GiaStretto;
    }

    /// <summary>
    /// Paese di legno: gli edifici come blocchi di legno impilati con l'insegna, dal programma della bozza
    /// (<c>edif.js</c>, <c>corpo</c> di <c>p1.js</c>), adattati alla pianta di oggi (<see cref="EdificiSullaMappa"/>):
    /// stessa larghezza e profondita', quindi dentro il lotto. Gli stati senza un programma (cantiere, lavori, macerie,
    /// bancarelle, campo, piazza, palazzo) diventano blocchi di legno con le forme di oggi. [inventata per il gioco]
    /// </summary>
    public static class EdificiDiLegno
    {
        /// <summary>L'altezza della bozza, schiacciata: un piano e' poco piu' alto di mezza persona.</summary>
        public const float ScalaAltezza = 0.62f;

        public enum Tetto { Piano, Falda, Volta, Denti }

        public enum Insegna { Nessuna, Croce, Libro, Megafono, Borsa, Carrello, Ingranaggio, Sirena, Occhio, Pentola, Pallone }

        /// <summary>Il programma di un edificio, come <c>PR</c> della bozza.</summary>
        public sealed class Programma
        {
            public float W, D;
            public Tetto Tetto;
            public int Denti = 1;
            public Rgba Muro, Colore;
            public Insegna Insegna;
            public int Finestre;
            public bool Tenda, Scacchi, Sbarrato, Camino;
            public int Piani = 1;
        }

        // I colori della bozza (pal di p1.js).
        public static readonly Rgba Bianco = Rgba.Hex(0xF6EAD2), Verde = Rgba.Hex(0x3B8A5C), Rosso = Rgba.Hex(0x8C3142), Paglia = Rgba.Hex(0xE9C57C),
            Teal = Rgba.Hex(0x2B7F80), Lilla = Rgba.Hex(0xCDB5CF), Viola = Rgba.Hex(0x74488C), Crema = Rgba.Hex(0xEFD5A8), Rosa = Rgba.Hex(0xC33D5F),
            Mattone = Rgba.Hex(0xBD7347), Acciaio = Rgba.Hex(0x82939B), Ferro = Rgba.Hex(0x66737A), Scuro = Rgba.Hex(0x30363D), Nero = Rgba.Hex(0x5A4A42),
            Buio = Rgba.Hex(0x2C2524), Vetro = Rgba.Hex(0x5B4A3C), LegnoScuro = Rgba.Hex(0x9C6A3A), Piatto = Rgba.Hex(0xF0DCB4), Prato = Rgba.Hex(0x86A857),
            Luce = Rgba.Hex(0xFFF0BF), Scuri = Rgba.Hex(0x5F8A68), Comignolo = Rgba.Hex(0xA8593A), Panna = Rgba.Hex(0xFFF3D9), Oro = Rgba.Hex(0xEFB93C);

        public static Programma Di(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Clinica:
                    return new Programma { W = 1.85f, D = 1.1f, Tetto = Tetto.Piano, Muro = Bianco, Colore = Verde, Insegna = Insegna.Croce, Finestre = 4, Piani = 2 };
                case TipoEdificio.Scuola:
                    return new Programma { W = 1.9f, D = 1f, Tetto = Tetto.Falda, Muro = Paglia, Colore = Teal, Insegna = Insegna.Libro, Finestre = 5, Piani = 2 };
                case TipoEdificio.CentroSociale:
                    return new Programma { W = 1.75f, D = 1.05f, Tetto = Tetto.Volta, Muro = Lilla, Colore = Viola, Insegna = Insegna.Megafono, Finestre = 3 };
                case TipoEdificio.Polizia:
                    return new Programma { W = 1.05f, D = 0.85f, Tetto = Tetto.Piano, Muro = Ferro, Colore = Scuro, Insegna = Insegna.Sirena, Finestre = 2, Scacchi = true, Piani = 2 };
                case TipoEdificio.Covo:
                    return new Programma { W = 1.6f, D = 1.05f, Tetto = Tetto.Falda, Muro = Nero, Colore = Buio, Insegna = Insegna.Occhio, Finestre = 2, Sbarrato = true, Piani = 2 };
                case TipoEdificio.Mensa:
                    return new Programma { W = 1.7f, D = 1.05f, Tetto = Tetto.Falda, Muro = Crema, Colore = Rosso, Insegna = Insegna.Pentola, Finestre = 3 };
                case TipoEdificio.Poliambulatorio:
                    return new Programma { W = 3.9f, D = 1.15f, Tetto = Tetto.Piano, Muro = Bianco, Colore = Verde, Insegna = Insegna.Croce, Finestre = 7, Piani = 2 };
                case TipoEdificio.MercatoCoperto:
                    return new Programma { W = 3.9f, D = 1.1f, Tetto = Tetto.Volta, Muro = Paglia, Colore = Teal, Insegna = Insegna.Carrello, Finestre = 7, Tenda = true };
                case TipoEdificio.Ambulatorio:
                    return new Programma { W = 1.25f, D = 1f, Tetto = Tetto.Piano, Muro = Bianco, Colore = Verde, Insegna = Insegna.Croce, Finestre = 2 };
                default:
                    return null; // parco, campo, piazza: le forme di oggi, in legno
            }
        }

        /// <summary>Le attivita' su una casella: livello 2 negozio o bottega, livello 3 supermercato o officina.</summary>
        public static Programma DiAttivita(Ramo ramo, int livello)
        {
            if (livello <= 1) return null; // bancarella e bottega sul marciapiede: le forme di oggi
            if (ramo == Ramo.Commercio)
                return livello >= 3
                    ? new Programma { W = 4f, D = 1.15f, Tetto = Tetto.Piano, Muro = Crema, Colore = Rosa, Insegna = Insegna.Carrello, Finestre = 8, Tenda = true }
                    : new Programma { W = 1.6f, D = 1.05f, Tetto = Tetto.Piano, Muro = Crema, Colore = Rosa, Insegna = Insegna.Borsa, Finestre = 2, Tenda = true, Piani = 2 };
            return livello >= 3
                ? new Programma { W = 1.85f, D = 1.15f, Tetto = Tetto.Denti, Denti = 3, Muro = Mattone, Colore = Acciaio, Insegna = Insegna.Ingranaggio, Finestre = 3, Camino = true }
                : new Programma { W = 1.15f, D = 0.9f, Tetto = Tetto.Denti, Denti = 1, Muro = Mattone, Colore = Acciaio, Insegna = Insegna.Ingranaggio, Finestre = 1, Piani = 2 };
        }

        /// <summary>Un'attivita' su una casella, nella pianta del suo corpo di oggi.</summary>
        public static EdificioDiLegno DellAttivita(Programma o, Ramo ramo, int livello, bool chiuso, Rgba bandiera)
        {
            (float largo, float davanti, float dietro, _) = EdificiSullaMappa.CorpoAttivita(ramo, livello);
            EdificioDiLegno e = Costruisci(o, largo, dietro - davanti, false, chiuso, bandiera);
            e.Z = (davanti + dietro) / 2f;
            return e;
        }

        /// <summary>Un edificio vero (non un'attivita'), nella pianta di oggi; null se non ha un programma.</summary>
        public static EdificioDiLegno DelTipo(TipoEdificio tipo, bool piccolo, bool chiuso)
        {
            Programma o = Di(tipo);
            if (o == null) return null;
            (float largo, float davanti, float dietro) = EdificiSullaMappa.Pianta(tipo);
            EdificioDiLegno e = Costruisci(o, largo * (piccolo ? EdificiSullaMappa.ScalaPiccolo : 1f), dietro - davanti, piccolo, chiuso);
            e.Z = (davanti + dietro) / 2f;
            return e;
        }

        /// <summary>
        /// L'edificio di un programma dentro una pianta (larghezza e profondita' sul lotto, centrata in x e z = 0).
        /// <paramref name="piccolo"/>: largo la meta' senza schiacciarlo (meno finestre). <paramref name="chiuso"/>: colori
        /// spenti, assi sulla porta, niente insegna. <paramref name="bandiera"/>: il colore del padrone su un'asta in cima.
        /// </summary>
        public static EdificioDiLegno Costruisci(Programma o, float largo, float profondo, bool piccolo, bool chiuso, Rgba? bandiera = null)
        {
            float w = o.W, d = o.D;
            int finestre = o.Finestre;
            if (piccolo)
            {
                w = o.W * 0.55f;
                finestre = Math.Max(1, o.Finestre / 2);
            }

            // Lo sporto del tetto (0.1 per parte) resta dentro la pianta di oggi.
            float sx = largo / (w + 0.12f), sz = profondo / (d + 0.22f), sy = ScalaAltezza * Math.Min(1.15f, Math.Max(0.8f, sx));
            int n = o.Piani;
            const float P = 0.56f;
            float h0 = 0.05f + (P + 0.02f);
            float H = 0.05f + n * (P + 0.02f);

            Legnaiolo Nuovo()
            {
                var l = new Legnaiolo { Smusso = 0.02f }; // T70
                l.Spingi(0f, 0f, 0f, sx: sx, sy: sy, sz: sz);
                return l;
            }

            Rgba C(Rgba c) => chiuso ? Spento(c) : c;

            // ---- piano terra
            Legnaiolo basso = Nuovo();
            basso.Scatola(w + 0.08f, 0.05f, d + 0.08f, C(LegnoScuro));
            Piano(basso, o, w, d, finestre, 0, P, C);
            if (o.Tenda)
            {
                int q = Math.Max(1, (int)Math.Round(w / 0.5f));
                foreach (int s in new[] { 1, -1 })
                    for (int i = 0; i < q; i++)
                        basso.Scatola(w / q * 0.76f, 0.32f, 0.02f, C(Luce), -w / 2f + (i + 0.5f) * w / q, 0.13f, s * (d / 2f + 0.006f));
                Tende(basso, w, d, 0.53f, C);
            }

            basso.Scatola(0.25f, 0.435f, 0.05f, C(o.Colore), 0f, 0.05f, d / 2f + 0.01f);
            basso.Palla(0.022f, C(Oro), 0.075f, 0.24f, d / 2f + 0.045f, 8, 6);
            if (o.Scacchi)
            {
                // La fascia sporge un filo anche sui fianchi: i fianchi delle caselle in fondo non stanno su quelli del muro.
                float fascia = w + 0.02f;
                for (int i = 0; i < 10; i++)
                    basso.Scatola(fascia / 10f, 0.08f, d + 0.03f, C(i % 2 == 1 ? Scuro : Bianco), -fascia / 2f + (i + 0.5f) * fascia / 10f, 0.52f, 0f);
            }
            if (o.Sbarrato || chiuso)
                foreach (float x in o.Sbarrato ? new[] { -0.5f, 0.5f } : new[] { 0f })
                foreach (float a in new[] { 0.5f, -0.5f })
                    basso.Scatola(0.46f, 0.07f, 0.04f, Rgba.Hex(0xB98D57), x * Math.Min(1f, w / 1.6f), 0.3f, d / 2f + 0.04f, rz: a);

            var fatto = new EdificioDiLegno { Basso = basso.Finisci(), CimaBasso = h0 * sy };

            // ---- di sopra: piani, balcone, tetto, comignolo, insegna, bandiera
            Legnaiolo alto = n > 1 ? Nuovo() : basso;
            for (int p = 1; p < n; p++) Piano(alto, o, w, d, finestre, p, P, C);
            if (n > 1 && !o.Scacchi && !o.Sbarrato && !chiuso)
            {
                float x = -w / 2f + 0.4f;
                alto.Scatola(0.62f, 0.05f, 0.24f, C(LegnoScuro), x, 0.62f, d / 2f + 0.11f);
                for (int i = 0; i < 5; i++) alto.Cilindro(0.018f, 0.018f, 0.16f, C(LegnoScuro), x - 0.26f + i * 0.13f, 0.66f, d / 2f + 0.2f, 8);
                alto.Scatola(0.62f, 0.03f, 0.03f, C(LegnoScuro), x, 0.82f, d / 2f + 0.2f);
            }

            float cima = TettoSu(alto, o, w, d, H, C);
            fatto.Tetto = cima * sy;
            fatto.TettoBasso = (h0 + 0.08f) * sy;
            fatto.Largo = largo;
            fatto.GiaStretto = piccolo;
            if (o.Camino || o.Tetto == Tetto.Falda)
            {
                float x = w / 2f - 0.26f;
                alto.Scatola(0.17f, o.Camino ? 0.62f : 0.4f, 0.17f, C(Comignolo), x, H + 0.05f, -0.24f);
                alto.Scatola(0.22f, 0.06f, 0.22f, C(Bianco), x, H + (o.Camino ? 0.66f : 0.44f), -0.24f);
                cima = Math.Max(cima, H + (o.Camino ? 0.72f : 0.5f));
            }

            if (!chiuso) cima = Math.Max(cima, InsegnaSu(alto, o, cima - 0.02f));
            if (bandiera.HasValue) cima = Math.Max(cima, Bandiera(alto, w, d, cima, bandiera.Value));

            if (n == 1) fatto.TettoBasso = fatto.Tetto;
            if (n > 1)
            {
                fatto.Alto = alto.Finisci();
                // Il coperchio: un tetto piatto sul piano terra, con l'insegna.
                Legnaiolo coperchio = Nuovo();
                coperchio.Scatola(w + 0.1f, 0.06f, d + 0.1f, C(o.Colore), 0f, h0, 0f);
                coperchio.Scatola(w - 0.06f, 0.03f, d - 0.06f, C(Piatto), 0f, h0 + 0.05f, 0f);
                if (!chiuso) InsegnaSu(coperchio, o, h0 + 0.08f);
                if (bandiera.HasValue) Bandiera(coperchio, w, d, h0 + 0.08f, bandiera.Value);
                fatto.Coperchio = coperchio.Finisci();
            }
            else
            {
                fatto.Basso = basso.Finisci();
            }

            fatto.Cima = cima * sy;
            return fatto;
        }

        /// <summary>Un piano: il blocco, la lastra scura tra un piano e l'altro, le finestre.</summary>
        private static void Piano(Legnaiolo l, Programma o, float w, float d, int finestre, int p, float P, Func<Rgba, Rgba> C)
        {
            float y = 0.05f + p * (P + 0.02f);
            if (p > 0) l.Scatola(w - 0.04f, 0.03f, d - 0.04f, C(o.Muro.Per(0.45f)), 0f, y - 0.025f, 0f);
            l.Scatola(w, P, d, C(o.Muro.Per(1f - p * 0.05f)), 0f, y, 0f);
            if (p > 0 || !o.Tenda) Finestre(l, w, d, finestre, y + 0.17f, 0.24f, p > 0, C);
        }

        private static void Finestre(Legnaiolo l, float w, float d, int n, float y, float h, bool senzaPorta, Func<Rgba, Rgba> C)
        {
            for (int i = 0; i < n; i++)
                foreach (int s in new[] { 1, -1 })
                {
                    float x = -w / 2f + (i + 0.5f) * w / n;
                    if (s > 0 && Math.Abs(x) < 0.17f && !senzaPorta) continue;
                    float z = s * (d / 2f + 0.012f), fw = Math.Min(0.3f, w / n * 0.6f);
                    l.Scatola(fw * 0.66f, h, 0.02f, C(Luce), x, y, z);
                    // Il montante un filo piu' corto del vetro: cima e fondo non sullo stesso piano.
                    l.Scatola(0.02f, h - 0.004f, 0.026f, C(Vetro), x, y + 0.002f, z);
                    foreach (int k in new[] { -1, 1 }) l.Scatola(fw * 0.2f, h, 0.035f, C(Scuri), x + k * fw * 0.46f, y, z);
                    l.Scatola(fw, 0.035f, 0.07f, C(LegnoScuro), x, y - 0.035f, z);
                }
        }

        /// <summary>Le tende sul davanti (verso la gente); dietro non servono e uscirebbero dal lotto.</summary>
        private static void Tende(Legnaiolo l, float w, float d, float y, Func<Rgba, Rgba> C)
        {
            foreach (int s in new[] { 1 })
            {
                int n = Math.Max(5, (int)Math.Round(w / 0.22f) | 1);
                for (int i = 0; i < n; i++)
                    l.Scatola(w / n - 0.002f, 0.045f, 0.34f, C(i % 2 == 1 ? Bianco : Rosa), -w / 2f + (i + 0.5f) * w / n, y, s * (d / 2f + 0.13f), rx: s * 0.5f);
            }
        }

        /// <summary>Il tetto (<c>tetto</c> della bozza); restituisce dove poggia l'insegna.</summary>
        private static float TettoSu(Legnaiolo l, Programma o, float w, float d, float y, Func<Rgba, Rgba> C)
        {
            Rgba c = C(o.Colore);
            switch (o.Tetto)
            {
                case Tetto.Piano:
                    l.Scatola(w + 0.1f, 0.1f, d + 0.1f, c, 0f, y, 0f);
                    l.Scatola(w - 0.06f, 0.04f, d - 0.06f, C(Piatto), 0f, y + 0.09f, 0f);
                    return y + 0.13f;
                case Tetto.Falda:
                    LungoX(l, new List<(float, float)> { (-d / 2f - 0.1f, 0f), (d / 2f + 0.1f, 0f), (0f, 0.42f) }, w + 0.14f, c, y);
                    return y + 0.36f;
                case Tetto.Volta:
                {
                    var p = new List<(float, float)>();
                    for (int i = 0; i <= 10; i++)
                    {
                        double a = Math.PI * i / 10;
                        p.Add(((float)Math.Cos(a) * (d / 2f + 0.08f), (float)Math.Sin(a) * 0.4f));
                    }

                    LungoX(l, p, w + 0.12f, c, y);
                    return y + 0.36f;
                }
                default:
                {
                    float s = w / o.Denti;
                    for (int i = 0; i < o.Denti; i++)
                    {
                        float x = -w / 2f + i * s;
                        l.Sagoma(new List<(float, float)> { (0f, 0f), (s, 0f), (s, 0.36f) }, d, c, x, y, 0f);
                        l.Scatola(0.03f, 0.24f, d * 0.8f, C(Vetro), x + s + 0.004f, y + 0.05f, 0f);
                    }

                    return y + 0.18f;
                }
            }
        }

        /// <summary>Una sagoma nel piano (z, y) estrusa lungo x (<c>lungoX</c> della bozza).</summary>
        private static void LungoX(Legnaiolo l, List<(float A, float B)> punti, float lungo, Rgba c, float y)
        {
            var p = new List<(float, float)>();
            foreach ((float a, float b) in punti) p.Add((-a, b));
            l.Sagoma(p, lungo, c, 0f, y, 0f, ry: (float)(Math.PI / 2));
        }

        /// <summary>L'insegna: un'asse e il simbolo del tipo sopra (<c>insegna</c> della bozza). Restituisce la cima.</summary>
        internal static float InsegnaSu(Legnaiolo l, Programma o, float y)
        {
            if (o.Insegna == Insegna.Nessuna) return y;
            l.Scatola(0.56f, 0.07f, 0.2f, LegnoScuro, 0f, y - 0.02f, 0f);
            const float scala = 0.62f, spessore = 0.2f;
            // T70: il simbolo e' tagliato da un pannello: davanti il colore, sul taglio il legno.
            Rgba? prima = l.Taglio;
            l.Taglio = PezziIntagliati.Taglio;
            foreach (SimboloPersona.Pezzo pezzo in PezziInsegna(o.Insegna, o.Colore))
                l.Sagoma(pezzo.Punti, spessore * scala * pezzo.Spessore, pezzo.Colore, 0f, y + 0.42f, pezzo.Avanti * spessore * scala, scala: scala);
            l.Taglio = prima;
            return y + 0.42f + 0.5f * scala;
        }

        private static float Bandiera(Legnaiolo l, float w, float d, float y, Rgba colore)
        {
            // Sventola verso l'interno, per restare dentro la pianta.
            float x = w / 2f - 0.1f, z = -d / 2f + 0.12f;
            l.Cilindro(0.025f, 0.025f, 0.55f, Ferro, x, y - 0.1f, z, 8);
            l.Sagoma(new List<(float, float)> { (0f, -0.12f), (-0.36f, 0f), (0f, 0.12f) }, 0.04f, colore, x, y + 0.3f, z);
            return y + 0.45f;
        }

        /// <summary>I pezzi del simbolo dell'insegna, nei colori della bozza.</summary>
        public static List<SimboloPersona.Pezzo> PezziInsegna(Insegna insegna, Rgba colore)
        {
            var p = new List<SimboloPersona.Pezzo>();
            Rgba chiaro = Panna;
            switch (insegna)
            {
                case Insegna.Croce:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)>
                    {
                        (-0.17f, -0.5f), (0.17f, -0.5f), (0.17f, -0.17f), (0.5f, -0.17f), (0.5f, 0.17f), (0.17f, 0.17f), (0.17f, 0.5f),
                        (-0.17f, 0.5f), (-0.17f, 0.17f), (-0.5f, 0.17f), (-0.5f, -0.17f), (-0.17f, -0.17f)
                    }, 1f, colore));
                    break;
                case Insegna.Libro:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.52f, -0.3f), (0f, -0.4f), (0f, 0.26f), (-0.52f, 0.38f) }, 1f, colore));
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (0.52f, -0.3f), (0f, -0.4f), (0f, 0.26f), (0.52f, 0.38f) }, 1f, chiaro));
                    break;
                case Insegna.Megafono:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.46f, -0.12f), (-0.12f, -0.14f), (0.34f, -0.42f), (0.34f, 0.42f), (-0.12f, 0.16f), (-0.46f, 0.14f) }, 1f, colore));
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.26f, -0.16f), (-0.1f, -0.16f), (-0.06f, -0.48f), (-0.22f, -0.48f) }, 1f, chiaro));
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (0.42f, -0.12f), (0.5f, -0.12f), (0.5f, 0.14f), (0.42f, 0.14f) }, 1f, chiaro));
                    break;
                case Insegna.Borsa:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.42f, -0.45f), (0.42f, -0.45f), (0.36f, 0.2f), (-0.36f, 0.2f) }, 1f, colore));
                    p.Add(new SimboloPersona.Pezzo(Legnaiolo.Arco(0.19f, 0.1f, 0f, (float)Math.PI, 0f, 0.2f), 1f, chiaro));
                    break;
                case Insegna.Carrello:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.4f, 0.32f), (0.52f, 0.32f), (0.38f, -0.18f), (-0.26f, -0.18f) }, 1f, colore));
                    p.Add(new SimboloPersona.Pezzo(Rett(-0.65f, 0.34f, -0.35f, 0.43f), 1f, chiaro));
                    foreach (float x in new[] { -0.16f, 0.28f }) p.Add(new SimboloPersona.Pezzo(Legnaiolo.Cerchio(0.1f, x, -0.38f, 12), 1f, chiaro));
                    break;
                case Insegna.Ingranaggio:
                {
                    var g = new List<(float, float)>();
                    for (int i = 0; i < 32; i++)
                    {
                        double a = i / 32.0 * Math.PI * 2;
                        float r = i % 4 < 2 ? 0.5f : 0.37f;
                        g.Add(((float)Math.Cos(a) * r, (float)Math.Sin(a) * r));
                    }

                    p.Add(new SimboloPersona.Pezzo(g, 1f, Rgba.Hex(0xE8B53F)));
                    p.Add(new SimboloPersona.Pezzo(Legnaiolo.Cerchio(0.16f, 0f, 0f, 14), 1.25f, chiaro));
                    break;
                }
                case Insegna.Sirena:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.36f, -0.12f), (0.36f, -0.12f), (0.26f, 0.3f), (0.1f, 0.42f), (-0.1f, 0.42f), (-0.26f, 0.3f) }, 1f, Rgba.Hex(0xC8322A)));
                    p.Add(new SimboloPersona.Pezzo(Rett(-0.48f, -0.36f, 0.48f, -0.16f), 1f, chiaro));
                    break;
                case Insegna.Occhio:
                {
                    var o = new List<(float, float)>();
                    Legnaiolo.Quadratica(o, (-0.55f, 0f), (0f, 0.62f), (0.55f, 0f));
                    Legnaiolo.Quadratica(o, (0.55f, 0f), (0f, -0.62f), (-0.55f, 0f));
                    p.Add(new SimboloPersona.Pezzo(o, 1f, Rgba.Hex(0xD8442F)));
                    p.Add(new SimboloPersona.Pezzo(Legnaiolo.Cerchio(0.17f, 0f, 0f, 14), 1.3f, chiaro));
                    break;
                }
                case Insegna.Pentola:
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.36f, -0.38f), (0.36f, -0.38f), (0.4f, 0.12f), (-0.4f, 0.12f) }, 1f, colore));
                    p.Add(new SimboloPersona.Pezzo(new List<(float, float)> { (-0.46f, 0.16f), (0.46f, 0.16f), (0.3f, 0.3f), (0.08f, 0.34f), (0.08f, 0.44f), (-0.08f, 0.44f), (-0.08f, 0.34f), (-0.3f, 0.3f) }, 1f, chiaro));
                    foreach (int s in new[] { -1, 1 }) p.Add(new SimboloPersona.Pezzo(Rett(s * 0.47f - 0.07f, -0.1f, s * 0.47f + 0.07f, -0.01f), 1f, colore));
                    break;
                case Insegna.Pallone:
                {
                    p.Add(new SimboloPersona.Pezzo(Legnaiolo.Cerchio(0.42f, 0f, 0f, 18), 1f, chiaro));
                    var c = new List<(float, float)>();
                    for (int i = 0; i < 5; i++) c.Add(((float)Math.Sin(i * 1.2566) * 0.19f, (float)Math.Cos(i * 1.2566) * 0.19f));
                    p.Add(new SimboloPersona.Pezzo(c, 1.2f, Rgba.Hex(0x33393F)));
                    break;
                }
            }

            return p;
        }

        private static List<(float X, float Y)> Rett(float x0, float y0, float x1, float y1) =>
            new List<(float, float)> { (x0, y0), (x1, y0), (x1, y1), (x0, y1) };

        /// <summary>Spento come <c>spegni</c> della bozza: meta' grigio, piu' scuro.</summary>
        public static Rgba Spento(Rgba c)
        {
            float l = c.R * 0.3f + c.G * 0.55f + c.B * 0.15f;
            const float f = 0.7f;
            return new Rgba((l + (c.R - l) * 0.5f) * f, (l + (c.G - l) * 0.5f) * f, (l + (c.B - l) * 0.5f) * f, c.A);
        }

        // ---------------------------------------------------------------- T70: i pezzi intagliati al loro posto

        /// <summary>Una forma bassa, tutta di un pezzo, col centro a <paramref name="z"/> nel lotto.</summary>
        private static EdificioDiLegno Pezzo(Forma f, float largo, float z, float? tetto = null, bool stretto = false)
        {
            float cima = f.Limiti().Max.Y;
            return new EdificioDiLegno
            {
                Basso = f, Cima = cima, CimaBasso = cima, Tetto = tetto ?? cima, TettoBasso = tetto ?? cima, Largo = largo, Z = z, GiaStretto = stretto
            };
        }

        /// <summary>Il parco pronto o in cantiere, sul suo posto nel lotto 0 (la x e' dentro la forma, come i pezzi di prima).</summary>
        public static EdificioDiLegno DelParco(bool cantiere)
        {
            float largo = ParcoSullaMappa.Destra - ParcoSullaMappa.Sinistra, profondo = ParcoSullaMappa.Dietro - ParcoSullaMappa.Davanti;
            Forma f = cantiere ? PezziIntagliati.CantiereDelParco(largo, profondo, ParcoSullaMappa.AltezzaRecinto) : PezziIntagliati.Parco(largo, profondo);
            for (int i = 0; i < f.Posti.Count; i++) f.Posti[i] = f.Posti[i] + new P3(ParcoSullaMappa.CentroX, 0f, 0f);
            return Pezzo(f, largo, ParcoSullaMappa.CentroZ);
        }

        /// <summary>I tipi senza un programma di blocchi: campo sportivo e piazza.</summary>
        public static EdificioDiLegno Intagliato(TipoEdificio tipo, bool piccolo, bool chiuso)
        {
            (float largo, float davanti, float dietro) = EdificiSullaMappa.Pianta(tipo);
            largo -= 0.06f;
            davanti += 0.03f;
            float w = piccolo ? largo * EdificiSullaMappa.ScalaPiccolo : largo, d = dietro - davanti;
            Forma f = tipo == TipoEdificio.Piazza ? PezziIntagliati.Piazza(w, d, EdificiSullaMappa.AltezzaOpera, chiuso) : PezziIntagliati.Campo(w, d, chiuso);
            return Pezzo(f, w, (davanti + dietro) / 2f, 0.03f, piccolo);
        }

        private const float AltoCantiere = 0.3f;

        /// <summary>Il cantiere di un edificio, nella sua pianta; <paramref name="meta"/>: si vede mezzo edificio.</summary>
        public static EdificioDiLegno InCantiere(TipoEdificio tipo, bool piccolo, bool meta)
        {
            (float largo, float davanti, float dietro) = EdificiSullaMappa.Pianta(tipo);
            Programma o = Di(tipo);
            float w = (largo - 0.02f) * (piccolo ? EdificiSullaMappa.ScalaPiccolo : 1f), d = dietro - davanti - 0.05f;
            return Pezzo(PezziIntagliati.Cantiere(w, d, AltoCantiere, o != null ? o.Muro : Bianco, meta, o != null), w, (davanti + dietro) / 2f, stretto: piccolo);
        }

        /// <summary>Il cantiere di un'attivita'.</summary>
        public static EdificioDiLegno InCantiere(Ramo ramo, int livello, bool meta)
        {
            (float largo, float davanti, float dietro, float alto) = EdificiSullaMappa.CorpoAttivita(ramo, livello);
            Programma o = DiAttivita(ramo, livello);
            float d = dietro - davanti - (livello <= 1 ? 0f : 0.02f);
            return Pezzo(PezziIntagliati.Cantiere(largo, d, livello <= 1 ? alto : AltoCantiere, o != null ? o.Muro : Crema, meta, o != null), largo, (davanti + dietro) / 2f);
        }

        /// <summary>I lavori intorno a un edificio che intanto funziona: solo il ponteggio, le assi e la carrucola.</summary>
        public static EdificioDiLegno LavoriIntorno(TipoEdificio tipo)
        {
            (float largo, float davanti, float dietro) = EdificiSullaMappa.Pianta(tipo);
            float w = largo + 0.04f, d = dietro - davanti - 0.02f;
            return Pezzo(PezziIntagliati.Cantiere(w, d, AltoCantiere, Bianco, false, false, true), w, (davanti + dietro) / 2f);
        }

        public static EdificioDiLegno MacerieNelLotto() => Pezzo(PezziIntagliati.Macerie(EdificiSullaMappa.LargoMeta / 2f - 0.1f, 0.8f), EdificiSullaMappa.LargoMeta / 2f, 1.45f);

        public static EdificioDiLegno PalazzoNelLotto()
        {
            const float davanti = 1.12f, dietro = 1.84f; // come EdificiSullaMappa.Palazzo
            EdificioDiLegno e = PezziIntagliati.Palazzo(EdificiSullaMappa.LargoMeta / 2f - 0.1f, dietro - davanti);
            e.Z = (davanti + dietro) / 2f;
            return e;
        }

        /// <summary>Bancarella (commercio) e bottega (artigianato), sul marciapiede.</summary>
        public static EdificioDiLegno SulMarciapiede(Ramo ramo, bool chiuso, Rgba bandiera) =>
            Pezzo(ramo == Ramo.Commercio ? PezziIntagliati.Bancarella(bandiera, chiuso) : PezziIntagliati.Bottega(bandiera, chiuso), 0.26f, 0f, 0.21f);

        /// <summary>
        /// I pezzi di oggi in legno: ogni scatola un blocco, ogni cilindro un tondo; il lampeggiante resta fuori (lo
        /// accende la mappa). Coordinate come i pezzi (lo spazio del lotto).
        /// </summary>
        public static EdificioDiLegno DaiPezzi(IEnumerable<EdificiSullaMappa.Pezzo> pezzi, Insegna insegna = Insegna.Nessuna, Rgba? colore = null)
        {
            var l = new Legnaiolo { Smusso = 0.008f };
            float cima = 0f, x0 = float.MaxValue, x1 = float.MinValue, zc = 0f;
            int n = 0;
            foreach (EdificiSullaMappa.Pezzo p in pezzi)
            {
                if (p.Lampeggiante) continue;
                Rgba c = Rgba.Hex(p.Colore);
                float alto = Math.Max(0.004f, p.Cima - p.Base);
                // In legno lo spazio della bozza ha z rovesciata: -Z qui diventa Z dopo Finisci.
                if (p.Tondo) l.Cilindro(p.Largo / 2f, p.Largo / 2f, alto, c, p.X, p.Base, -p.Z, 14);
                else l.Scatola(p.Largo, alto, p.Profondo, c, p.X, p.Base, -p.Z);
                cima = Math.Max(cima, p.Cima);
                x0 = Math.Min(x0, p.Sinistra);
                x1 = Math.Max(x1, p.Destra);
                zc += p.Z;
                n++;
            }

            if (insegna != Insegna.Nessuna && n > 0)
            {
                l.Spingi((x0 + x1) / 2f, 0f, -zc / n, sx: 0.7f, sy: 0.7f, sz: 0.7f);
                float y = InsegnaSu(l, new Programma { Insegna = insegna, Colore = colore ?? Verde }, cima / 0.7f + 0.06f);
                l.Togli();
                cima = Math.Max(cima, y * 0.7f);
            }

            return new EdificioDiLegno { Basso = l.Finisci(), Cima = cima, CimaBasso = cima, Tetto = cima, TettoBasso = cima, Largo = x1 - x0 };
        }
    }
}
