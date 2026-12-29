using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 1.0, 1.0b, 1b: le 4 caselle del fondo, i piccoli (lo stesso edificio largo la meta', con gli stessi segni),
    /// le macerie (terra smossa, detriti bassi, una rete: ben diverse da un cantiere) e le attivita' (negozi con la tenda a
    /// righe rosa, artigianato con il tetto a denti di sega, piu' grandi a ogni livello, con la bandierina del padrone).
    /// Bancarella e bottega stanno sul marciapiede, ai lati del fondo e dietro. Con le caselle spente restano i 2 lotti.
    /// [inventata per il gioco]
    /// </summary>
    public static partial class EdificiSullaMappa
    {
        /// <summary>Le caselle del fondo nella partita disegnata (2: i lotti di prima). La mappa lo imposta.</summary>
        public static int Caselle { get; set; } = 2;

        /// <summary>Il piccolo e' largo la meta' dell'intero.</summary>
        public const float ScalaPiccolo = 0.5f;

        /// <summary>La larghezza di una meta' (un lotto di prima).</summary>
        public static float LargoMeta => ParcoSullaMappa.Destra - ParcoSullaMappa.Sinistra;

        /// <summary>
        /// Il centro in x (dal centro dell'isolato) di cio' che parte dalla casella ed e' largo cosi': un intero sta al centro
        /// della sua meta', un piccolo al centro della sua casella, cio' che prende tutto al centro.
        /// </summary>
        public static float CentroDi(int casella, int larghezza)
        {
            if (Caselle <= 2) return larghezza >= 2 ? 0f : CentroLotto(Math.Max(0, Math.Min(1, casella)));
            if (larghezza >= Caselle) return 0f;
            if (larghezza == 2) return CentroLotto(casella / 2);
            return CentroLotto(casella / 2) + (casella % 2 == 0 ? -1f : 1f) * LargoMeta / 4f;
        }

        /// <summary>La meta' (il lotto di prima) di una casella.</summary>
        public static int MetaDi(int casella) => Caselle > 2 ? Math.Max(0, casella) / 2 : Math.Max(0, Math.Min(1, casella));

        /// <summary>Quante caselle si disegnano (con le caselle spente al massimo 2 lotti).</summary>
        public static int CaselleDisegnate(int caselle) => Math.Min(caselle, Caselle <= 2 ? 2 : Caselle);

        /// <summary>La zona di una casella in pianta, dal centro dell'isolato: per il clic e la cornice.</summary>
        public static (float MinX, float MaxX, float MinZ, float MaxZ) ZonaCasella(int casella)
        {
            if (Caselle <= 2) return ZonaLotto(casella);
            (float minX, float maxX, float minZ, float maxZ) = ZonaLotto(casella / 2);
            float mezzo = (minX + maxX) / 2f;
            return casella % 2 == 0 ? (minX, mezzo, minZ, maxZ) : (mezzo, maxX, minZ, maxZ);
        }

        /// <summary>La casella sotto un punto (dal centro dell'isolato), o -1.</summary>
        public static int CasellaSotto(float x, float z, int caselle)
        {
            for (int c = 0; c < CaselleDisegnate(caselle); c++)
            {
                (float minX, float maxX, float minZ, float maxZ) = ZonaCasella(c);
                if (x >= minX - 0.05f && x <= maxX + 0.05f && z >= minZ && z <= maxZ + 0.05f) return c;
            }

            return -1;
        }

        /// <summary>I lavori dell'ampliamento: pali e mattoni sulla meta' intera, intorno al piccolo che funziona.</summary>
        public static List<Pezzo> LavoriAmpliamento(TipoEdificio tipo)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(tipo);
            var pezzi = new List<Pezzo>();
            Pali(pezzi, largo, davanti, dietro, alto, conTraverse: true);
            pezzi.Add(new Pezzo(largo / 2f - 0.15f, davanti + 0.1f, 0.16f, 0.1f, 0f, 0.07f, Mattone));
            return pezzi;
        }

        // ---------------------------------------------------------------- macerie

        private const int Terra = 0x8A7458, Detrito = 0x9C968C, DetritoScuro = 0x6F6A63, Rete = 0xC8C2B6, PaloRete = 0x8C877F;

        /// <summary>Le macerie di una casella: terra smossa, qualche detrito basso, una rete sul davanti. Niente numero.</summary>
        public static List<Pezzo> Macerie()
        {
            float largo = LargoMeta / 2f - 0.12f;
            const float davanti = 1.05f, dietro = 1.85f;
            var pezzi = new List<Pezzo>
            {
                new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, 0.015f, Terra),
                new Pezzo(-0.15f, 1.35f, 0.16f, 0.12f, 0.015f, 0.06f, Detrito),
                new Pezzo(0.12f, 1.6f, 0.2f, 0.1f, 0.015f, 0.045f, DetritoScuro),
                new Pezzo(0.05f, 1.3f, 0.08f, 0.08f, 0.015f, 0.08f, Detrito),
                new Pezzo(-0.1f, 1.7f, 0.12f, 0.14f, 0.015f, 0.05f, DetritoScuro)
            };
            // La rete: pali bassi e una fascia chiara sul davanti, aperta (non un recinto pieno).
            foreach (float x in new[] { -largo / 2f + 0.03f, 0f, largo / 2f - 0.03f })
                pezzi.Add(new Pezzo(x, davanti + 0.02f, 0.025f, 0.025f, 0f, 0.12f, PaloRete));
            pezzi.Add(new Pezzo(0f, davanti + 0.02f, largo - 0.06f, 0.01f, 0.05f, 0.11f, Rete));
            return pezzi;
        }

        // ---------------------------------------------------------------- T64: il palazzo dell'investitore

        private const int MuroPalazzo = 0xA7B1BB, FinestrePalazzo = 0xDDE6EE, TettoPalazzo = 0x69727B;

        /// <summary>Il palazzo dell'investitore: un blocco alto e freddo, con file di finestre sul davanti. Niente numero.</summary>
        public static List<Pezzo> Palazzo()
        {
            float largo = LargoMeta / 2f - 0.14f;
            const float davanti = 1.12f, dietro = 1.84f, alto = 0.62f;
            var pezzi = new List<Pezzo>
            {
                new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, alto, MuroPalazzo),
                new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.04f, dietro - davanti + 0.04f, alto, alto + 0.03f, TettoPalazzo)
            };
            foreach (float y in new[] { 0.16f, 0.3f, 0.44f })
                pezzi.Add(new Pezzo(0f, davanti - 0.005f, largo - 0.1f, 0.01f, y, y + 0.06f, FinestrePalazzo));
            return pezzi;
        }

        // ---------------------------------------------------------------- attivita'

        private const int RosaTenda = 0xE07FA6, BiancoTenda = 0xF7EEF2, Muro = 0xEDE3D3, Vetrina = 0xB9D3DA, VetrinaSpenta = 0x4C5157;
        private const int MuroOfficina = 0xB7ADA0, TettoOfficina = 0x5B5752, Lucernario = 0xD8E2E4, Ciminiera = 0x7E7770;
        private const int Legno = 0x9A7350, Insegna = 0xC45C88, Ferro = 0x55514C;

        /// <summary>La bandierina di un'attivita' indipendente.</summary>
        public const int BandieraNessuno = 0xD6D3D1;

        /// <summary>Le misure del corpo di un'attivita': larghezza, davanti, dietro, altezza (piu' grandi a ogni livello).</summary>
        /// <summary>Il corpo di un'attivita' su una casella (paese di legno: la pianta dell'edificio di legno).</summary>
        public static (float Largo, float Davanti, float Dietro, float Alto) CorpoAttivita(Ramo ramo, int livello)
        {
            switch (livello)
            {
                case 2: return (0.72f, 1.2f, 1.82f, 0.22f);
                case 3: return ramo == Ramo.Commercio ? (3.4f, 1.15f, 1.88f, 0.3f) : (1.55f, 1.15f, 1.88f, 0.27f);
                default: return (0.26f, -0.11f, 0.11f, 0.17f); // bancarella e bottega, sul marciapiede (dal loro centro)
            }
        }

        /// <summary>
        /// I pezzi di un'attivita' in uno stato. <paramref name="bandiera"/>: il colore del padrone (azzurro, arancio) o -1
        /// per un indipendente (bandierina chiara). <paramref name="vetrinaSpenta"/>: soffocata dal supermercato o in sciopero.
        /// </summary>
        public static List<Pezzo> Attivita(Ramo ramo, int livello, Stato stato, int bandiera, bool vetrinaSpenta = false)
        {
            (float largo, float davanti, float dietro, float alto) = CorpoAttivita(ramo, livello);
            if (stato == Stato.Cantiere) return CantiereAttivita(largo, davanti, dietro, alto);
            var pezzi = new List<Pezzo>();
            if (livello <= 1)
            {
                if (ramo == Ramo.Commercio) Bancarella(pezzi);
                else Bottega(pezzi);
            }
            else if (ramo == Ramo.Commercio)
            {
                Negozio(pezzi, largo, davanti, dietro, alto, livello, vetrinaSpenta);
            }
            else
            {
                Laboratorio(pezzi, largo, davanti, dietro, alto, livello, vetrinaSpenta);
            }

            // La bandierina del padrone, in fondo a destra: l'unico colore di fazione su un edificio.
            float bx = livello <= 1 ? 0.1f : largo / 2f - 0.08f, bz = livello <= 1 ? 0.07f : dietro - 0.1f;
            float palo = livello <= 1 ? 0.32f : alto + 0.28f;
            pezzi.Add(new Pezzo(bx, bz, 0.02f, 0.02f, 0f, palo, Ferro, tondo: true));
            pezzi.Add(new Pezzo(bx + 0.065f, bz, 0.11f, 0.015f, palo - 0.08f, palo, bandiera >= 0 ? bandiera : BandieraNessuno));

            if (stato == Stato.Aperto) return pezzi;
            var chiusi = new List<Pezzo>();
            foreach (Pezzo p in pezzi)
                chiusi.Add(new Pezzo(p.X, p.Z, p.Largo, p.Profondo, p.Base, p.Cima, p.Colore == bandiera ? p.Colore : Spento(p.Colore), p.Tondo));
            float x = livello <= 1 ? 0f : -largo / 4f;
            foreach (float quota in new[] { 0.04f, 0.09f })
                chiusi.Add(new Pezzo(x, davanti - 0.03f, 0.2f, 0.02f, quota - 0.015f, quota + 0.015f, Asse));
            return chiusi;
        }

        private static void Bancarella(List<Pezzo> pezzi)
        {
            // Banco di legno, quattro pali, tetto a righe rosa.
            pezzi.Add(new Pezzo(0f, 0f, 0.24f, 0.14f, 0f, 0.07f, Legno));
            foreach (float x in new[] { -0.11f, 0.11f })
            foreach (float z in new[] { -0.08f, 0.08f })
                pezzi.Add(new Pezzo(x, z, 0.015f, 0.015f, 0f, 0.16f, Legno));
            for (int i = 0; i < 4; i++)
                pezzi.Add(new Pezzo(-0.105f + i * 0.07f, 0f, 0.07f, 0.2f, 0.16f, 0.18f, i % 2 == 0 ? RosaTenda : BiancoTenda));
        }

        private static void Bottega(List<Pezzo> pezzi)
        {
            // Una casetta bassa con un dente di sega e la porta.
            pezzi.Add(new Pezzo(0f, 0f, 0.24f, 0.2f, 0f, 0.12f, MuroOfficina));
            pezzi.Add(new Pezzo(0f, 0.04f, 0.26f, 0.12f, 0.12f, 0.15f, TettoOfficina));
            pezzi.Add(new Pezzo(0f, -0.05f, 0.26f, 0.02f, 0.12f, 0.17f, Lucernario));
            pezzi.Add(new Pezzo(-0.05f, -0.105f, 0.07f, 0.02f, 0f, 0.09f, Porta));
        }

        private static void Negozio(List<Pezzo> pezzi, float largo, float davanti, float dietro, float alto, int livello, bool spenta)
        {
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, alto, Muro));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.04f, dietro - davanti, alto, alto + 0.025f, Tetto));
            // Vetrina e porta sul davanti.
            pezzi.Add(new Pezzo(largo * 0.15f, davanti - 0.01f, largo * 0.5f, 0.02f, 0.03f, alto * 0.6f, spenta ? VetrinaSpenta : Vetrina));
            pezzi.Add(new Pezzo(-largo * 0.32f, davanti - 0.01f, Math.Min(0.14f, largo * 0.2f), 0.02f, 0f, alto * 0.65f, Porta));
            // La tenda a righe rosa sopra la vetrina.
            int righe = Math.Max(4, (int)Math.Round(largo / 0.09f));
            float riga = largo / righe;
            for (int i = 0; i < righe; i++)
                pezzi.Add(new Pezzo(-largo / 2f + riga * (i + 0.5f), davanti - 0.06f, riga, 0.1f, alto * 0.62f, alto * 0.62f + 0.035f,
                    i % 2 == 0 ? RosaTenda : BiancoTenda));
            if (livello < 3) return;
            // Il supermercato: l'insegna lunga sul tetto, verso il fondo, e un secondo corpo dietro.
            pezzi.Add(new Pezzo(0f, dietro - 0.25f, largo * 0.5f, 0.05f, alto + 0.025f, alto + 0.13f, Insegna));
        }

        private static void Laboratorio(List<Pezzo> pezzi, float largo, float davanti, float dietro, float alto, int livello, bool spenta)
        {
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, alto, MuroOfficina));
            pezzi.Add(new Pezzo(-largo * 0.2f, davanti - 0.01f, largo * 0.3f, 0.02f, 0f, alto * 0.75f, Porta)); // il portone
            pezzi.Add(new Pezzo(largo * 0.25f, davanti - 0.01f, largo * 0.25f, 0.02f, alto * 0.35f, alto * 0.7f, spenta ? VetrinaSpenta : Lucernario));
            // Il tetto a denti di sega: ogni dente sale verso il fondo e ha il vetro sul lato ripido.
            int denti = livello >= 3 ? 4 : 2;
            float passo = (dietro - davanti) / denti;
            for (int i = 0; i < denti; i++)
            {
                float z0 = davanti + passo * i;
                // I gradini finiscono dove comincia il vetro: niente due facce alla stessa quota una sull'altra (sfarfallavano).
                float tetto = passo - 0.02f;
                for (int g = 0; g < 3; g++)
                {
                    float z = z0 + tetto * g / 3f;
                    pezzi.Add(new Pezzo(0f, z + tetto / 6f, largo, tetto / 3f, alto, alto + 0.03f * (g + 1), TettoOfficina));
                }

                pezzi.Add(new Pezzo(0f, z0 + passo - 0.01f, largo, 0.02f, alto, alto + 0.09f, Lucernario));
            }

            if (livello < 3) return;
            // L'officina: la ciminiera in fondo a sinistra.
            pezzi.Add(new Pezzo(-largo / 2f + 0.12f, dietro - 0.12f, 0.08f, 0.08f, alto, alto + 0.32f, Ciminiera, tondo: true));
        }

        private static List<Pezzo> CantiereAttivita(float largo, float davanti, float dietro, float alto)
        {
            var pezzi = new List<Pezzo>
            {
                new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, 0.03f, Cemento),
                new Pezzo(largo / 2f - Math.Min(0.15f, largo / 4f), davanti + 0.06f, Math.Min(0.16f, largo / 3f), 0.08f, 0.03f, 0.08f, Mattone)
            };
            Pali(pezzi, largo, davanti, dietro, alto, conTraverse: true);
            return pezzi;
        }

        /// <summary>
        /// Dove sta una bancarella o una bottega (dal centro dell'isolato): sul marciapiede, a sinistra e a destra del fondo,
        /// poi dietro. Al massimo tre per isolato (due tue, una indipendente).
        /// </summary>
        public static (float X, float Z) PostoSulMarciapiede(int indice)
        {
            float bordo = (LatoBlocco + PostiPersone.LatoLotto) / 4f; // a meta' del marciapiede
            switch (indice % 3)
            {
                case 0: return (-bordo, 1.35f);
                case 1: return (bordo, 1.35f);
                default: return (1.2f, bordo);
            }
        }

        /// <summary>La quota del marciapiede rispetto al blocco (i pezzi delle bancarelle partono da li').</summary>
        public static float SottoIlBlocco => AltezzaMarciapiede - AltezzaBlocco;

        // Le stesse misure di Mappa (che vive solo in Unity): il blocco con il marciapiede, le quote.
        private const float LatoBlocco = 4.5f, AltezzaMarciapiede = 0.3f, AltezzaBlocco = 0.4f;
    }
}
