using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: la tavola. Ogni isolato e' un piano di assi tinte col mordente di chi lo tiene (una striscia
    /// naturale in fondo, dove stanno gli edifici), due lampioni, le fioriere se e' curato, assi mancanti e storte se e'
    /// trascurato. Intorno strade come binari di legno, un bordo verde con alberi in tre forme, una cornice, e sotto
    /// un tavolo di panno con dadi e pedine. Dalla bozza (<c>p1.js</c>: blocco, orna, terra, albero). Il caso dipende
    /// dall'id dell'isolato, mai dal generatore della partita. [inventata per il gioco]
    /// </summary>
    public static class TavolaDiLegno
    {
        /// <summary>Le altezze, uguali al blocco di oggi: la gente sta in piedi sulle assi.</summary>
        public const float CimaBase = 0.3f, CimaMordente = 0.34f, CimaAssi = 0.4f;

        /// <summary>
        /// Il fondo: la cima del prato, delle strade e degli incroci, e quella del panno del tavolo. Come nella bozza
        /// (<c>terra</c>): il prato sotto, le strade 8 centesimi sopra, gli incroci appena sopra le strade; mai due facce alla
        /// stessa altezza, che con lo zoom si vedrebbero a strisce. Isolati e alberi stanno sul prato.
        /// </summary>
        public const float CimaPrato = 0f, CimaStrada = 0.08f, CimaIncrocio = 0.09f, CimaPanno = -0.23f;

        public const int Righe = 9;

        /// <summary>Quanto e' piu' spessa un'asse storta del trascurato (il doppio nelle righe dispari).</summary>
        public const float SollevataStorta = 0.004f;

        /// <summary>Le misure della mappa (uguali a quelle di <c>Mappa</c>; un test lo controlla), per provarla senza Unity.</summary>
        public const float LatoBlocco = 4.5f, Strada = 1f, LarghezzaBordo = 1.6f, LatoLotto = PostiPersone.LatoLotto, Passo = LatoBlocco + Strada;

        public const float MezzaMappa = (Rete.Lato * LatoBlocco + (Rete.Lato - 1) * Strada) / 2f;

        /// <summary>Le righe in fondo (verso gli edifici), di legno naturale.</summary>
        public const int RigheNaturali = 3;

        public static readonly Rgba Base = Rgba.Hex(0xB98A50), Naturale = Rgba.Hex(0xD3AC70), Nessuno = Rgba.Hex(0xC39A64),
            Tuo = Rgba.Hex(0x7BA7D8), DelRivale = Rgba.Hex(0xE3935F), Binario = Rgba.Hex(0xE2BF86), Solco = Rgba.Hex(0xB88A50),
            Incrocio = Rgba.Hex(0xE7C790), Prato = Rgba.Hex(0x7F9F5C), Cornice = Rgba.Hex(0x8F5A30), CorniceScura = Rgba.Hex(0x7A4A26),
            Panno = Rgba.Hex(0x255A58), Dado = Rgba.Hex(0xF3DFB8), Puntino = Rgba.Hex(0x5A3218), Tronco = Rgba.Hex(0x8B5A30),
            Palo = Rgba.Hex(0x6B4326), PaloSpento = Rgba.Hex(0x57483C), LuceAccesa = Rgba.Hex(0xFFF0BF), LuceSpenta = Rgba.Hex(0x6E655A);

        public static readonly Rgba TuoConLaPaura = Rgba.Hex(0x4F79AE), DelRivaleConLaPaura = Rgba.Hex(0xB65A3E);

        /// <summary>Il mordente di chi tiene l'isolato; piu' scuro se lo tiene con la paura (piu' piegati che seguaci).</summary>
        public static Rgba Mordente(IdFazione? padrone, bool conLaPaura = false) =>
            padrone == IdFazione.Giocatore ? (conLaPaura ? TuoConLaPaura : Tuo)
            : padrone == IdFazione.Rivale ? (conLaPaura ? DelRivaleConLaPaura : DelRivale) : Nessuno;

        /// <summary>Un'asse: dove sta (spazio dell'isolato, z di Unity), quanto e' larga, il colore, se manca o e' storta.</summary>
        public readonly struct Asse
        {
            public Asse(int riga, float x, float z, float largo, float profondo, Rgba colore, float storta, bool manca)
            {
                Riga = riga;
                X = x;
                Z = z;
                Largo = largo;
                Profondo = profondo;
                Colore = colore;
                Storta = storta;
                Manca = manca;
            }

            public int Riga { get; }
            public float X { get; }
            public float Z { get; }
            public float Largo { get; }
            public float Profondo { get; }
            public Rgba Colore { get; }
            public float Storta { get; }
            public bool Manca { get; }
        }

        /// <summary>Le assi di un isolato (<c>assi</c> della bozza): 9 righe da due, con il taglio che cambia riga per riga.</summary>
        public static List<Asse> Assi(int isolato, IdFazione? padrone, StatoAspetto aspetto, bool conLaPaura = false)
        {
            var caso = new Random(isolato * 53 + 11);
            bool trascurato = aspetto == StatoAspetto.Trascurato;
            Rgba tinta = Mordente(padrone, conLaPaura);
            float lato = LatoLotto, passo = lato / Righe, mezzo = lato / 2f;
            var assi = new List<Asse>();
            for (int i = 0; i < Righe; i++)
            {
                // Riga 0 in fondo (z grande, verso gli edifici), come le prime righe della bozza.
                float z = mezzo - passo / 2f - i * passo;
                float taglio = new[] { 0f, 0.6f, -0.52f }[i % 3];
                foreach ((float x, float w) in new[] { ((-mezzo + taglio) / 2f, mezzo + taglio), ((mezzo + taglio) / 2f, mezzo - taglio) })
                {
                    double a = caso.NextDouble(), k = caso.NextDouble(), q = caso.NextDouble();
                    Rgba c = (i < RigheNaturali ? Naturale : tinta).Per(0.93f + (float)k * 0.12f);
                    if (trascurato) c = EdificiDiLegno.Spento(c).Per(1.25f);
                    bool vecchia = trascurato && i >= RigheNaturali;
                    assi.Add(new Asse(i, x, z, w - 0.025f, passo - 0.03f, c, vecchia ? (float)(q - 0.5) * 0.05f : 0f, vecchia && a < 0.22));
                }
            }

            return assi;
        }

        /// <summary>
        /// Le assi di un isolato (tutte, o una riga sola centrata sul suo asse, per rivoltarla). Lo spazio della bozza ha
        /// z rovesciata: qui si scrive -z perche' dopo Finisci torni z.
        /// </summary>
        public static Forma FormaAssi(int isolato, IdFazione? padrone, StatoAspetto aspetto, bool conLaPaura, int riga = -1)
        {
            var l = new Legnaiolo();
            float meta = (CimaAssi - CimaMordente) / 2f;
            foreach (Asse a in Assi(isolato, padrone, aspetto, conLaPaura))
            {
                if (a.Manca || (riga >= 0 && a.Riga != riga)) continue;
                // Un'asse storta sporge sulla riga accanto: e' un poco piu' spessa (appoggiata, con la cima piu' su), di piu'
                // nelle righe dispari, cosi' due assi che si toccano non hanno mai la cima alla stessa altezza.
                float su = a.Storta != 0f ? SollevataStorta * (1 + a.Riga % 2) : 0f;
                if (riga >= 0) l.Scatola(a.Largo, 2f * meta + su, a.Profondo, a.Colore, a.X, -meta, 0f, ry: a.Storta);
                else l.Scatola(a.Largo, 2f * meta + su, a.Profondo, a.Colore, a.X, CimaMordente, -a.Z, ry: a.Storta);
            }

            return l.Finisci();
        }

        /// <summary>Dove sta il centro di una riga di assi (z di Unity) e a che altezza ruota.</summary>
        public static (float Z, float Y) CentroRiga(int riga)
        {
            float passo = LatoLotto / Righe;
            return (LatoLotto / 2f - passo / 2f - riga * passo, (CimaAssi + CimaMordente) / 2f);
        }

        /// <summary>
        /// L'isolato senza le assi: base, mordente, lampioni (accesi con le luci nuove; spenti e storti se trascurato),
        /// fioriere se curato.
        /// </summary>
        public static Forma Isolato(IdFazione? padrone, StatoAspetto aspetto, bool luci, bool conLaPaura = false)
        {
            var l = new Legnaiolo();
            float lato = LatoBlocco, lotto = LatoLotto;
            l.Scatola(lato, CimaBase, lato, Base);
            l.Scatola(lotto + 0.1f, CimaMordente - CimaBase, lotto + 0.1f, Mordente(padrone, conLaPaura).Per(0.55f), 0f, CimaBase, 0f);

            bool trascurato = aspetto == StatoAspetto.Trascurato;
            float bordo = lotto / 2f + 0.12f;
            // Due lampioni agli angoli davanti, come la bozza (orna).
            foreach ((float x, float z) in new[] { (-bordo, -lotto * 0.1f), (bordo, -bordo) })
            {
                l.Cilindro(0.03f, 0.045f, 0.72f, trascurato ? PaloSpento : Palo, x, CimaBase, -z, 8, rz: trascurato ? 0.22f : 0f);
                if (!trascurato) l.Palla(0.1f, luci ? LuceAccesa : LuceSpenta, x, CimaBase + 0.79f, -z, 10, 8);
            }

            if (aspetto == StatoAspetto.Curato)
                foreach ((float x, float z, bool lungo) in Fioriere(lotto))
                {
                    l.Scatola(lungo ? 0.6f : 0.22f, 0.12f, lungo ? 0.22f : 0.6f, Cornice, x, CimaBase, -z);
                    for (int i = -1; i < 2; i++)
                    {
                        float a = x + (lungo ? i * 0.18f : 0f), c = z + (lungo ? 0f : i * 0.18f);
                        l.Cilindro(0.018f, 0.018f, 0.14f, Rgba.Hex(0x4F8650), a, CimaBase + 0.12f, -c, 6);
                        l.Palla(0.075f, new[] { Rgba.Hex(0xFFF0CC), Rgba.Hex(0xD9506C), Rgba.Hex(0xEFB93C) }[i + 1], a, CimaBase + 0.3f, -c, 8, 6);
                    }
                }

            return l.Finisci();
        }

        /// <summary>Le fioriere dell'isolato curato, sul bordo davanti e ai lati (dove non stanno gli edifici).</summary>
        private static IEnumerable<(float X, float Z, bool Lungo)> Fioriere(float lotto)
        {
            float b = lotto / 2f + 0.12f;
            yield return (-b, 0.2f, false);
            yield return (-b, -1.3f, false);
            yield return (b, 0.1f, false);
            yield return (b, -1.1f, false);
            yield return (-1.1f, -b, true);
            yield return (0.4f, -b, true);
            yield return (1.5f, -b, true);
        }

        /// <summary>Un albero in una delle tre forme (<c>albero</c> della bozza): coni impilati, palla, goccia.</summary>
        public static void Albero(Legnaiolo l, float x, float z, float s, float y = 0f)
        {
            int k = Math.Abs((int)Math.Round(x * 7 + z * 3)) % 3;
            l.Cilindro(0.05f * s, 0.06f * s, 0.3f * s, Tronco, x, y, z, 8);
            if (k == 1)
            {
                l.Palla(0.27f * s, Rgba.Hex(0x6F9C4E), x, y + 0.52f * s, z, 12, 9);
                return;
            }

            if (k == 2)
            {
                var p = new List<(float, float)> { (0f, 0f), (0.17f * s, 0.06f * s), (0.2f * s, 0.24f * s), (0.12f * s, 0.52f * s), (0f, 0.66f * s) };
                l.Tornio(p, Rgba.Hex(0x4F8650), x, y + 0.22f * s, z, 12);
                return;
            }

            foreach ((float r, float h, Rgba c) in new[] { (0.28f, 0.2f, Rgba.Hex(0x41784A)), (0.22f, 0.42f, Rgba.Hex(0x558E52)), (0.15f, 0.62f, Rgba.Hex(0x6DA25C)) })
                l.Cilindro(0.02f, r * s, 0.3f * s, c, x, y + h * s, z, 12);
        }

        /// <summary>
        /// Tutto quello che sta intorno agli isolati: strade a binari, incroci, bordo verde con gli alberi, cornice,
        /// tavolo di panno con dadi e pedine. Non dipende dalla partita.
        /// </summary>
        public static Forma Fondo()
        {
            var l = new Legnaiolo();
            float mezza = MezzaMappa, strada = Strada, bordo = LarghezzaBordo;
            float fuori = mezza + strada, tutto = fuori + bordo;

            // Il tavolo, la cornice e il prato.
            // Il piede scuro finisce dove comincia la cornice: niente facce sovrapposte sul fianco.
            const float piede = -0.22f;
            l.Scatola(2f * tutto + 1f, piede + 0.55f, 2f * tutto + 1f, CorniceScura, 0f, -0.55f, 0f);
            foreach (int s in new[] { -1, 1 })
            {
                l.Scatola(2f * tutto + 1f, 0.32f, 0.5f, Cornice, 0f, piede, s * (tutto + 0.25f));
                l.Scatola(0.5f, 0.32f, 2f * tutto, Cornice, s * (tutto + 0.25f), piede, 0f);
            }

            // Il prato poggia sul piede, dentro la cornice.
            l.Scatola(2f * tutto, CimaPrato - piede, 2f * tutto, Prato, 0f, piede, 0f);

            // Le strade come binari: un listello chiaro con due solchi, largo quanto la strada (tra gli isolati non resta
            // prato), e gli incroci appena piu' alti.
            var linee = new float[Rete.Lato + 1];
            for (int i = 0; i <= Rete.Lato; i++) linee[i] = -mezza - strada / 2f + i * Passo;
            foreach (float v in linee)
                for (int e = 0; e < Rete.Lato; e++)
                {
                    float c = -mezza + LatoBlocco / 2f + e * Passo, L = LatoBlocco;
                    foreach (bool lungoX in new[] { false, true })
                    {
                        float x = lungoX ? c : v, z = lungoX ? v : c;
                        l.Scatola(lungoX ? L : strada, CimaStrada - CimaPrato, lungoX ? strada : L, Binario, x, CimaPrato, z);
                        foreach (float s in new[] { -0.27f, 0.27f })
                            l.Scatola(lungoX ? L : 0.07f, 0.006f, lungoX ? 0.07f : L, Solco, lungoX ? x : x + s, CimaStrada, lungoX ? z + s : z);
                    }
                }

            foreach (float x in linee)
            foreach (float z in linee)
            {
                l.Scatola(strada * 1.02f, CimaIncrocio - CimaPrato, strada * 1.02f, Incrocio, x, CimaPrato, z);
                l.Cilindro(0.2f, 0.2f, 0.006f, Solco, x, CimaIncrocio, z, 16);
            }

            // Gli alberi sul bordo verde: stesse regole di oggi (seme fisso), tre forme.
            var caso = new Random(41);
            float giro = fuori + bordo / 2f;
            for (int i = 0; i < 40; i++)
            {
                float u = -giro + (float)caso.NextDouble() * 2f * giro;
                float w = giro + ((float)caso.NextDouble() - 0.5f) * 0.4f;
                (float x, float z) = (i % 4) switch { 0 => (u, -w), 1 => (u, w), 2 => (-w, u), _ => (w, u) };
                Albero(l, x, z, 0.95f + (float)caso.NextDouble() * 0.45f);
            }

            // Sul tavolo: tre dadi e due pile di pedine, fuori dalla tavola.
            float sotto = CimaPanno;
            foreach ((float x, float z, float ry) in new[] { (-(tutto + 3.4f), 3f, 0.4f), (-(tutto + 2.2f), 5.1f, 1.1f), (tutto + 3.2f, -4.2f, 0.7f) })
            {
                l.Spingi(x, sotto, z, ry: ry);
                l.Scatola(1.1f, 1.1f, 1.1f, Dado);
                foreach ((float a, float b) in new[] { (-0.25f, -0.25f), (0.25f, 0.25f), (0f, 0f) }) l.Cilindro(0.09f, 0.09f, 0.02f, Puntino, a, 1.095f, b, 10);
                foreach ((float a, float b) in new[] { (-0.25f, 0.3f), (0.25f, 0.8f) })
                {
                    l.Cilindro(0.09f, 0.09f, 0.02f, Puntino, a, b, 0.54f, 10, rx: (float)(Math.PI / 2));
                    l.Cilindro(0.09f, 0.09f, 0.02f, Puntino, -0.56f, b, a, 10, rz: -(float)(Math.PI / 2));
                }

                // Le facce che la bozza non mostrava (si vedono girando la telecamera): 5 dietro, 6 a destra.
                foreach ((float a, float b) in new[] { (-0.27f, 0.28f), (0.27f, 0.28f), (0f, 0.55f), (-0.27f, 0.82f), (0.27f, 0.82f) })
                    l.Cilindro(0.09f, 0.09f, 0.02f, Puntino, a, b, -0.54f, 10, rx: -(float)(Math.PI / 2));
                foreach (float a in new[] { -0.25f, 0.25f })
                foreach (float b in new[] { 0.25f, 0.55f, 0.85f })
                    l.Cilindro(0.09f, 0.09f, 0.02f, Puntino, 0.56f, b, a, 10, rz: (float)(Math.PI / 2));

                l.Togli();
            }

            foreach ((float x, float z, Rgba c, int n) in new[]
                     {
                         (-3.5f, -(tutto + 3f), Rgba.Hex(0x2A6CB8), 4), (-1.9f, -(tutto + 3.4f), Rgba.Hex(0x2A6CB8), 2),
                         (4f, tutto + 2.8f, Rgba.Hex(0xE4701C), 3), (5.6f, tutto + 2.4f, Rgba.Hex(0xE4701C), 1)
                     })
                for (int i = 0; i < n; i++)
                    l.Cilindro(0.62f, 0.62f, 0.2f, c.Per(1f - i % 2 * 0.12f), x + i % 2 * 0.06f, sotto + i * 0.2f, z, 24);

            return l.Finisci();
        }

        /// <summary>Il panno del tavolo: un piano molto largo, sotto tutto.</summary>
        public static Forma Tavolo(float lato)
        {
            var l = new Legnaiolo();
            l.Scatola(lato, 0.02f, lato, Panno, 0f, CimaPanno - 0.02f, 0f);
            return l.Finisci();
        }
    }
}
