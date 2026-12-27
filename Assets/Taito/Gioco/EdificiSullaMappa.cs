using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4 (T40): gli edifici sulla mappa, solo C#: forme, posti e colori. Come il parco (T35) stanno nel terzo in
    /// fondo del lotto: il lotto 0 e' la meta' di sinistra vista dal davanti (-x), il lotto 1 quella di destra.
    /// Coordinate dal centro del lotto in x, dal centro dell'isolato in z (verso il fondo), quote sopra il blocco.
    /// Nessuna forma copre le persone nelle 4 viste: con la telecamera inclinata di 30 gradi una forma alta h la copre
    /// solo se il suo lato davanti sta a meno di h / tan 30 dal fondo delle persone. Per questo i corpi sono bassi davanti
    /// e le parti alte (piano sopra, torretta, lampeggiante) stanno verso il fondo.
    /// Tre stati ben distinti: cantiere (soletta grigia, pali e mattoni), aperto (colori pieni), chiuso (colori spenti e
    /// assi sulla porta). Mai azzurro ne' arancio: sono i colori delle fazioni.
    /// [inventata per il gioco]
    /// </summary>
    public static partial class EdificiSullaMappa
    {
        public enum Stato { Cantiere, Aperto, Chiuso }

        /// <summary>Un pezzo: centro (X dal centro del lotto, Z), misure, quote della base e della cima, colore, forma.</summary>
        public readonly struct Pezzo
        {
            public readonly float X, Z, Largo, Profondo, Base, Cima;
            public readonly int Colore;
            public readonly bool Tondo, Lampeggiante;

            public Pezzo(float x, float z, float largo, float profondo, float @base, float cima, int colore, bool tondo = false,
                bool lampeggiante = false)
            {
                X = x;
                Z = z;
                Largo = largo;
                Profondo = profondo;
                Base = @base;
                Cima = cima;
                Colore = colore;
                Tondo = tondo;
                Lampeggiante = lampeggiante;
            }

            public float Davanti => Z - Profondo / 2f;
            public float Dietro => Z + Profondo / 2f;
            public float Sinistra => X - Largo / 2f;
            public float Destra => X + Largo / 2f;
        }

        /// <summary>Il centro del lotto in x, dal centro dell'isolato: -1 (sinistra) e +1 (destra).</summary>
        public static float CentroLotto(int lotto) => lotto == 0 ? ParcoSullaMappa.CentroX : -ParcoSullaMappa.CentroX;

        /// <summary>Quanto si sposta il parco nel lotto 1 (le sue forme sono disegnate nel lotto 0).</summary>
        public static float SpostamentoLotto(int lotto) => CentroLotto(lotto) - CentroLotto(0);

        /// <summary>La zona del lotto in pianta, dal centro dell'isolato: per il clic e per la cornice.</summary>
        public static (float MinX, float MaxX, float MinZ, float MaxZ) ZonaLotto(int lotto)
        {
            float sposta = SpostamentoLotto(lotto);
            return (ParcoSullaMappa.Sinistra + sposta, ParcoSullaMappa.Destra + sposta, ParcoSullaMappa.Davanti, ParcoSullaMappa.Dietro);
        }

        /// <summary>Il lotto sotto un punto (dal centro dell'isolato), o -1.</summary>
        public static int LottoSotto(float x, float z, int lotti)
        {
            for (int lotto = 0; lotto < lotti && lotto < 2; lotto++)
            {
                (float minX, float maxX, float minZ, float maxZ) = ZonaLotto(lotto);
                if (x >= minX - 0.1f && x <= maxX + 0.1f && z >= minZ && z <= maxZ + 0.05f) return lotto;
            }

            return -1;
        }

        // ---------------------------------------------------------------- colori

        private const int Bianco = 0xF2EFE8, Verde = 0x2E9E4F, Porta = 0x3A3430, Finestra = 0x4A5560, Tetto = 0xD9D4CA;
        private const int Crema = 0xE8D9B5, VerdeAcqua = 0x3E9C88, Orologio = 0xF7F5EF, Lancette = 0x1E1B18;
        private const int Scuro = 0x30343A, ScacchoChiaro = 0xF4F4F4, ScacchoScuro = 0x151515, Rosso = 0xD23B3B;
        private const int Cemento = 0x9A958C, Palo = 0xC9B07A, Mattone = 0x8E4B3A, Asse = 0x7A5A3E;
        private const int Grigio = 0x76716B;

        // Fermento 2: centro sociale, campo sportivo, mensa, covo.
        private const int Sabbia = 0xD8C3A5, Giallo = 0xE3B23C, Prato = 0x4C9A4A, Righe = 0xF4F2EA, Mensa_ = 0xEFE6D2;
        private const int Lamiera = 0x8A8F96, Capanno = 0x4A4038, TettoScuro = 0x2B2622;

        /// <summary>Chiuso: lo stesso colore spento, mescolato con il grigio.</summary>
        public static int Spento(int rgb)
        {
            int r = (rgb >> 16) & 0xFF, g = (rgb >> 8) & 0xFF, b = rgb & 0xFF;
            int gr = (Grigio >> 16) & 0xFF, gg = (Grigio >> 8) & 0xFF, gb = Grigio & 0xFF;
            const float quota = 0.6f;
            int Mescola(int a, int c) => (int)Math.Round(a + (c - a) * quota);
            return (Mescola(r, gr) << 16) | (Mescola(g, gg) << 8) | Mescola(b, gb);
        }

        // ---------------------------------------------------------------- forme

        /// <summary>Le misure del corpo di ogni edificio: larghezza, davanti, dietro, altezza.</summary>
        private static (float Largo, float Davanti, float Dietro, float Alto) Corpo(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Clinica: return (1.6f, 1.16f, 1.9f, 0.27f);
                case TipoEdificio.Scuola: return (1.4f, 1.2f, 1.86f, 0.24f);
                case TipoEdificio.Polizia: return (1.2f, 1.2f, 1.86f, 0.27f);
                case TipoEdificio.CampoSportivo: return (1.5f, 1.16f, 1.9f, 0.02f);
                case TipoEdificio.Covo: return (1.0f, 1.3f, 1.86f, 0.2f);
                case TipoEdificio.Piazza: return (1.6f, 1.16f, 1.9f, 0.03f); // rivale vivo 6
                case TipoEdificio.Poliambulatorio: return (1.6f, 1.16f, 1.9f, 0.27f);
                case TipoEdificio.MercatoCoperto: return (1.6f, 1.16f, 1.9f, 0.22f);
                default: return (1.2f, 1.2f, 1.86f, 0.27f);
            }
        }

        /// <summary>I pezzi di un edificio in uno stato.</summary>
        public static List<Pezzo> Di(TipoEdificio tipo, Stato stato)
        {
            if (stato == Stato.Cantiere) return Cantiere(tipo);
            var pezzi = new List<Pezzo>();
            switch (tipo)
            {
                case TipoEdificio.Clinica: Clinica(pezzi); break;
                case TipoEdificio.Scuola: Scuola(pezzi); break;
                case TipoEdificio.Polizia: Polizia(pezzi); break;
                case TipoEdificio.CentroSociale: CentroSociale(pezzi); break;
                case TipoEdificio.CampoSportivo: CampoSportivo(pezzi); break;
                case TipoEdificio.Mensa: Mensa(pezzi); break;
                case TipoEdificio.Covo: Covo(pezzi); break;
                case TipoEdificio.Piazza: Piazza(pezzi); break; // rivale vivo 6
                case TipoEdificio.Poliambulatorio: Poliambulatorio(pezzi); break;
                case TipoEdificio.MercatoCoperto: MercatoCoperto(pezzi); break;
                default: Ambulatorio(pezzi); break;
            }

            if (stato == Stato.Aperto) return pezzi;

            // Chiuso: colori spenti, niente lampeggiante, tre assi sulla porta.
            var chiusi = new List<Pezzo>();
            foreach (Pezzo p in pezzi)
                chiusi.Add(new Pezzo(p.X, p.Z, p.Largo, p.Profondo, p.Base, p.Cima, Spento(p.Colore), p.Tondo));
            (_, float davanti, _, _) = Corpo(tipo);
            float x = PortaX(tipo);
            foreach (float quota in new[] { 0.04f, 0.09f, 0.14f })
                chiusi.Add(new Pezzo(x, davanti - 0.03f, 0.22f, 0.02f, quota - 0.015f, quota + 0.015f, Asse));
            return chiusi;
        }

        /// <summary>
        /// L'ingrandimento in clinica in cantiere: pali e mattoni intorno all'ambulatorio, che intanto funziona.
        /// </summary>
        public static List<Pezzo> LavoriClinica()
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Clinica);
            var pezzi = new List<Pezzo>();
            Pali(pezzi, largo, davanti, dietro, alto, conTraverse: false);
            pezzi.Add(new Pezzo(largo / 2f - 0.12f, davanti + 0.1f, 0.14f, 0.1f, 0f, 0.06f, Mattone));
            return pezzi;
        }

        private static float PortaX(TipoEdificio tipo) => tipo == TipoEdificio.Clinica ? -0.45f : -0.3f;

        private static void Muri(List<Pezzo> pezzi, TipoEdificio tipo, int colore)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(tipo);
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, alto, colore));
            // Porta e due finestre sul davanti.
            float fronte = davanti - 0.01f;
            pezzi.Add(new Pezzo(PortaX(tipo), fronte, 0.16f, 0.02f, 0f, 0.17f, Porta));
        }

        private static void Ambulatorio(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Ambulatorio);
            Muri(pezzi, TipoEdificio.Ambulatorio, Bianco);
            // Tetto piatto appena piu' largo, con la croce verde sopra.
            float z = (davanti + dietro) / 2f + 0.01f;
            pezzi.Add(new Pezzo(0f, z, largo + 0.06f, dietro - davanti, alto, alto + 0.03f, Tetto));
            Croce(pezzi, 0.25f, davanti - 0.01f, 0.08f, 0.24f);
            pezzi.Add(new Pezzo(0f, z, 0.36f, 0.1f, alto + 0.03f, alto + 0.036f, Verde));
            pezzi.Add(new Pezzo(0f, z, 0.1f, 0.36f, alto + 0.03f, alto + 0.036f, Verde));
            pezzi.Add(new Pezzo(-0.05f, davanti - 0.01f, 0.14f, 0.02f, 0.1f, 0.18f, Finestra));
        }

        /// <summary>Una croce verde sul davanti: asta verticale da basso a alto.</summary>
        private static void Croce(List<Pezzo> pezzi, float x, float fronte, float basso, float alto)
        {
            float mezzo = (basso + alto) / 2f, braccio = (alto - basso) / 2.4f;
            pezzi.Add(new Pezzo(x, fronte - 0.01f, 0.05f, 0.02f, basso, alto, Verde));
            pezzi.Add(new Pezzo(x, fronte - 0.01f, (alto - basso), 0.02f, mezzo - braccio / 2f, mezzo + braccio / 2f, Verde));
        }

        private static void Clinica(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Clinica);
            Muri(pezzi, TipoEdificio.Clinica, Bianco);
            // Due fasce verdi sul davanti.
            foreach (float quota in new[] { 0.1f, 0.2f })
                pezzi.Add(new Pezzo(0f, davanti - 0.01f, largo, 0.02f, quota - 0.015f, quota + 0.015f, Verde));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.06f, dietro - davanti, alto, alto + 0.03f, Tetto));
            // Il piano sopra, piu' indietro, con la croce.
            const float sopraDavanti = 1.5f, sopraAlto = 0.46f;
            pezzi.Add(new Pezzo(0.1f, (sopraDavanti + dietro - 0.02f) / 2f, 1.1f, dietro - 0.02f - sopraDavanti, alto + 0.03f, sopraAlto, Bianco));
            pezzi.Add(new Pezzo(0.1f, (sopraDavanti + dietro - 0.02f) / 2f, 1.16f, dietro - 0.02f - sopraDavanti, sopraAlto, sopraAlto + 0.025f, Tetto));
            pezzi.Add(new Pezzo(0.1f, sopraDavanti - 0.01f, 1.1f, 0.02f, 0.37f, 0.4f, Verde));
            Croce(pezzi, 0.45f, sopraDavanti - 0.01f, 0.32f, 0.44f);
        }

        private static void Scuola(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Scuola);
            Muri(pezzi, TipoEdificio.Scuola, Crema);
            foreach (float x in new[] { 0.05f, 0.3f, 0.55f })
                pezzi.Add(new Pezzo(x, davanti - 0.01f, 0.14f, 0.02f, 0.09f, 0.18f, Finestra));
            // Tetto verde acqua a gradini, sempre piu' stretto verso il colmo.
            float z = (davanti + dietro) / 2f;
            float profondo = dietro - davanti + 0.06f;
            float quota = alto;
            foreach (float parte in new[] { 1f, 0.66f, 0.33f })
            {
                pezzi.Add(new Pezzo(0f, z, largo + 0.06f, profondo * parte, quota, quota + 0.04f, VerdeAcqua));
                quota += 0.04f;
            }

            // La torretta dell'orologio, in fondo.
            const float torreDavanti = 1.6f, torreDietro = 1.78f, torreAlto = 0.5f;
            pezzi.Add(new Pezzo(0f, (torreDavanti + torreDietro) / 2f, 0.22f, torreDietro - torreDavanti, alto, torreAlto, Crema));
            pezzi.Add(new Pezzo(0f, (torreDavanti + torreDietro) / 2f, 0.28f, torreDietro - torreDavanti + 0.06f, torreAlto, torreAlto + 0.04f, VerdeAcqua));
            pezzi.Add(new Pezzo(0f, torreDavanti - 0.01f, 0.15f, 0.02f, 0.34f, 0.47f, Orologio));
            pezzi.Add(new Pezzo(0f, torreDavanti - 0.025f, 0.015f, 0.01f, 0.405f, 0.46f, Lancette));
            pezzi.Add(new Pezzo(0.025f, torreDavanti - 0.025f, 0.05f, 0.01f, 0.4f, 0.41f, Lancette));
        }

        private static void Polizia(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Polizia);
            Muri(pezzi, TipoEdificio.Polizia, Scuro);
            // La fascia a scacchi sul davanti.
            const int quadri = 10;
            float lato = largo / quadri;
            for (int i = 0; i < quadri; i++)
            {
                float x = -largo / 2f + lato * (i + 0.5f);
                pezzi.Add(new Pezzo(x, davanti - 0.01f, lato, 0.02f, 0.18f, 0.21f, i % 2 == 0 ? ScacchoChiaro : ScacchoScuro));
                pezzi.Add(new Pezzo(x, davanti - 0.01f, lato, 0.02f, 0.21f, 0.24f, i % 2 == 0 ? ScacchoScuro : ScacchoChiaro));
            }

            pezzi.Add(new Pezzo(0.25f, davanti - 0.01f, 0.18f, 0.02f, 0.07f, 0.15f, Finestra));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.06f, dietro - davanti, alto, alto + 0.03f, ScacchoScuro));
            // Il lampeggiante sul tetto, verso il fondo.
            const float z = 1.62f;
            pezzi.Add(new Pezzo(0f, z, 0.12f, 0.12f, alto + 0.03f, alto + 0.07f, ScacchoScuro));
            pezzi.Add(new Pezzo(0f, z, 0.1f, 0.1f, alto + 0.07f, alto + 0.15f, Rosso, tondo: true, lampeggiante: true));
        }

        /// <summary>Fermento 2a: muri color sabbia, una striscia dipinta (giallo, verde, rosso) sul davanti, tetto piatto.</summary>
        private static void CentroSociale(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.CentroSociale);
            Muri(pezzi, TipoEdificio.CentroSociale, Sabbia);
            float terzo = (largo - 0.4f) / 3f;
            int[] colori = { Giallo, Verde, Rosso };
            for (int i = 0; i < 3; i++)
                pezzi.Add(new Pezzo(-0.1f + terzo * (i + 0.5f), davanti - 0.01f, terzo, 0.02f, 0.06f, 0.2f, colori[i]));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.06f, dietro - davanti, alto, alto + 0.03f, Tetto));
            // Un piano sopra piu' indietro, con la stessa striscia.
            const float sopraDavanti = 1.5f, sopraAlto = 0.42f;
            pezzi.Add(new Pezzo(-0.15f, (sopraDavanti + dietro - 0.02f) / 2f, 0.8f, dietro - 0.02f - sopraDavanti, alto + 0.03f, sopraAlto, Sabbia));
            pezzi.Add(new Pezzo(-0.15f, sopraDavanti - 0.01f, 0.8f, 0.02f, 0.33f, 0.37f, Giallo));
            pezzi.Add(new Pezzo(-0.15f, (sopraDavanti + dietro - 0.02f) / 2f, 0.86f, dietro - 0.02f - sopraDavanti, sopraAlto, sopraAlto + 0.025f, Tetto));
        }

        /// <summary>Fermento 2a: un prato con le righe bianche e due porte; niente muri.</summary>
        private static void CampoSportivo(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.CampoSportivo);
            float z = (davanti + dietro) / 2f, profondo = dietro - davanti;
            pezzi.Add(new Pezzo(0f, z, largo, profondo, 0f, alto, Prato));
            const float riga = 0.025f, sopra = 0.004f;
            pezzi.Add(new Pezzo(0f, davanti + 0.06f, largo - 0.1f, riga, alto, alto + sopra, Righe));
            pezzi.Add(new Pezzo(0f, dietro - 0.06f, largo - 0.1f, riga, alto, alto + sopra, Righe));
            pezzi.Add(new Pezzo(-largo / 2f + 0.06f, z, riga, profondo - 0.1f, alto, alto + sopra, Righe));
            pezzi.Add(new Pezzo(largo / 2f - 0.06f, z, riga, profondo - 0.1f, alto, alto + sopra, Righe));
            pezzi.Add(new Pezzo(0f, z, riga, profondo - 0.1f, alto, alto + sopra, Righe));
            pezzi.Add(new Pezzo(0f, z, 0.16f, 0.16f, alto, alto + sopra, Righe, tondo: true));
            pezzi.Add(new Pezzo(0f, z, 0.12f, 0.12f, alto, alto + sopra * 2, Prato, tondo: true));
            // Le due porte, basse, sui lati corti.
            foreach (float x in new[] { -largo / 2f + 0.08f, largo / 2f - 0.08f })
            {
                pezzi.Add(new Pezzo(x, z - 0.15f, 0.03f, 0.03f, 0f, 0.14f, Righe));
                pezzi.Add(new Pezzo(x, z + 0.15f, 0.03f, 0.03f, 0f, 0.14f, Righe));
                pezzi.Add(new Pezzo(x, z, 0.03f, 0.33f, 0.12f, 0.14f, Righe));
            }
        }

        /// <summary>Fermento 2a: muri chiari, una tenda a righe rosse e bianche sopra la porta, un comignolo in fondo.</summary>
        private static void Mensa(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Mensa);
            Muri(pezzi, TipoEdificio.Mensa, Mensa_);
            const int strisce = 8;
            float lato = largo / strisce;
            for (int i = 0; i < strisce; i++)
                pezzi.Add(new Pezzo(-largo / 2f + lato * (i + 0.5f), davanti - 0.04f, lato, 0.06f, 0.19f, 0.23f, i % 2 == 0 ? Rosso : Righe));
            foreach (float x in new[] { 0.1f, 0.35f })
                pezzi.Add(new Pezzo(x, davanti - 0.01f, 0.14f, 0.02f, 0.07f, 0.16f, Finestra));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.06f, dietro - davanti, alto, alto + 0.03f, Tetto));
            pezzi.Add(new Pezzo(0.35f, 1.7f, 0.1f, 0.1f, alto + 0.03f, alto + 0.2f, Mattone));
        }

        /// <summary>Fermento 2a: un capanno scuro e basso, la serranda di lamiera, il tetto scuro.</summary>
        private static void Covo(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Covo);
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, alto, Capanno));
            pezzi.Add(new Pezzo(0f, davanti - 0.01f, 0.5f, 0.02f, 0f, 0.16f, Lamiera));
            for (int i = 1; i < 5; i++)
                pezzi.Add(new Pezzo(0f, davanti - 0.022f, 0.5f, 0.005f, 0.032f * i - 0.003f, 0.032f * i + 0.003f, Capanno));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.06f, dietro - davanti + 0.04f, alto, alto + 0.03f, TettoScuro));
        }

        private static List<Pezzo> Cantiere(TipoEdificio tipo)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(tipo);
            alto = Math.Max(alto, 0.24f); // il campo sportivo e' piatto: i pali del cantiere no
            var pezzi = new List<Pezzo>
            {
                new Pezzo(0f, (davanti + dietro) / 2f, largo, dietro - davanti, 0f, 0.03f, Cemento),
                // Un mucchio di mattoni davanti a destra e un muretto appena cominciato in fondo.
                new Pezzo(largo / 2f - 0.15f, davanti + 0.1f, 0.16f, 0.1f, 0.03f, 0.09f, Mattone),
                new Pezzo(0f, dietro - 0.06f, largo - 0.1f, 0.06f, 0.03f, 0.1f, Mattone)
            };
            Pali(pezzi, largo, davanti, dietro, alto, conTraverse: true);
            return pezzi;
        }

        /// <summary>Quattro pali agli angoli e, se serve, le traverse in cima davanti e dietro.</summary>
        private static void Pali(List<Pezzo> pezzi, float largo, float davanti, float dietro, float alto, bool conTraverse)
        {
            const float palo = 0.035f;
            foreach (float x in new[] { -largo / 2f + 0.03f, largo / 2f - 0.03f })
            foreach (float z in new[] { davanti + 0.03f, dietro - 0.03f })
                pezzi.Add(new Pezzo(x, z, palo, palo, 0f, alto, Palo));
            if (!conTraverse) return;
            foreach (float z in new[] { davanti + 0.03f, dietro - 0.03f })
                pezzi.Add(new Pezzo(0f, z, largo - 0.06f, 0.025f, alto - 0.025f, alto, Palo));
        }

        /// <summary>Il punto piu' alto di un edificio pronto: per il collider e il segno sopra.</summary>
        public static float Altezza(TipoEdificio tipo)
        {
            float cima = 0f;
            foreach (Pezzo p in Di(tipo, Stato.Aperto)) cima = Math.Max(cima, p.Cima);
            return cima;
        }

        /// <summary>La pianta dell'edificio (dal centro del lotto): per il collider.</summary>
        public static (float Largo, float Davanti, float Dietro) Pianta(TipoEdificio tipo)
        {
            (float largo, float davanti, float dietro, _) = Corpo(tipo);
            return (largo + 0.06f, davanti - 0.03f, dietro);
        }

        /// <summary>Lo stato da disegnare: cantiere finche' non e' pronto, poi aperto o chiuso.</summary>
        public static Stato StatoDi(Edificio e, int settimana) =>
            !e.Pronto(settimana) ? Stato.Cantiere : e.Aperto(settimana) ? Stato.Aperto : Stato.Chiuso;
    }
}
