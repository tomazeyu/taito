using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Rivale vivo 6: le tre opere del quartiere. Il segno piu' alto della mappa sta in fondo (obelisco, insegna con la croce,
    /// palo con lo stendardo): si riconosce da lontano e non copre le persone. Mai azzurro ne' arancio. [inventata per il gioco]
    /// </summary>
    public static partial class EdificiSullaMappa
    {
        private const int Pietra = 0xCFC6B4, Oro = 0xD9B43B, PietraScura = 0xA89F8C;

        /// <summary>Quanto e' alto il segno dell'opera: piu' di ogni altro edificio.</summary>
        public const float AltezzaOpera = 0.68f;

        private const float FondoSegno = 1.83f;

        /// <summary>Piazza: il selciato, la fontana al centro, le panchine, l'obelisco in fondo.</summary>
        private static void Piazza(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Piazza);
            float z = (davanti + dietro) / 2f;
            pezzi.Add(new Pezzo(0f, z, largo, dietro - davanti, 0f, alto, Pietra));
            pezzi.Add(new Pezzo(0f, z, largo - 0.1f, 0.03f, alto, alto + 0.004f, PietraScura));
            pezzi.Add(new Pezzo(0f, z, 0.03f, dietro - davanti - 0.1f, alto, alto + 0.004f, PietraScura));
            pezzi.Add(new Pezzo(0f, z, 0.36f, 0.36f, alto, alto + 0.06f, PietraScura, tondo: true));
            pezzi.Add(new Pezzo(0f, z, 0.3f, 0.3f, alto, alto + 0.065f, VerdeAcqua, tondo: true));
            pezzi.Add(new Pezzo(0f, z, 0.06f, 0.06f, alto, alto + 0.14f, Pietra, tondo: true));
            foreach (float x in new[] { -0.55f, 0.55f })
                pezzi.Add(new Pezzo(x, davanti + 0.12f, 0.24f, 0.06f, alto, alto + 0.05f, Asse));
            // L'obelisco in fondo, con la punta dorata.
            pezzi.Add(new Pezzo(0.5f, FondoSegno - 0.03f, 0.2f, 0.14f, alto, alto + 0.08f, PietraScura));
            pezzi.Add(new Pezzo(0.5f, FondoSegno, 0.09f, 0.09f, alto + 0.08f, AltezzaOpera - 0.08f, Pietra));
            pezzi.Add(new Pezzo(0.5f, FondoSegno, 0.06f, 0.06f, AltezzaOpera - 0.08f, AltezzaOpera, Oro));
        }

        /// <summary>Poliambulatorio: tre piani bianchi a gradini verso il fondo, fasce verdi, l'insegna con la croce in alto.</summary>
        private static void Poliambulatorio(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.Poliambulatorio);
            Muri(pezzi, TipoEdificio.Poliambulatorio, Bianco);
            pezzi.Add(new Pezzo(0f, davanti - 0.01f, largo, 0.02f, 0.2f, 0.23f, Verde));
            foreach (float x in new[] { 0f, 0.3f, 0.6f })
                pezzi.Add(new Pezzo(x, davanti - 0.01f, 0.14f, 0.02f, 0.08f, 0.17f, Finestra));
            pezzi.Add(new Pezzo(0f, (davanti + dietro) / 2f, largo + 0.06f, dietro - davanti, alto, alto + 0.03f, Tetto));
            float quota = alto + 0.03f;
            foreach ((float da, float largoPiano, float piano) in new[] { (1.45f, 1.4f, 0.15f), (1.62f, 1.1f, 0.07f) })
            {
                float cima = quota + piano;
                pezzi.Add(new Pezzo(0f, (da + dietro - 0.02f) / 2f, largoPiano, dietro - 0.02f - da, quota, cima, Bianco));
                pezzi.Add(new Pezzo(0f, da - 0.01f, largoPiano, 0.02f, cima - 0.06f, cima - 0.03f, Verde));
                pezzi.Add(new Pezzo(0f, (da + dietro - 0.02f) / 2f, largoPiano + 0.04f, dietro - 0.02f - da, cima, cima + 0.025f, Tetto));
                quota = cima + 0.025f;
            }

            // L'insegna con la croce, sul tetto in fondo.
            pezzi.Add(new Pezzo(0f, FondoSegno + 0.03f, 0.04f, 0.04f, quota, AltezzaOpera - 0.14f, Palo));
            pezzi.Add(new Pezzo(0f, FondoSegno + 0.015f, 0.3f, 0.03f, AltezzaOpera - 0.26f, AltezzaOpera, Bianco));
            Croce(pezzi, 0f, FondoSegno, AltezzaOpera - 0.23f, AltezzaOpera - 0.03f);
        }

        /// <summary>Mercato coperto: una sala lunga con il tetto a volta verde acqua, le bancarelle davanti, lo stendardo.</summary>
        private static void MercatoCoperto(List<Pezzo> pezzi)
        {
            (float largo, float davanti, float dietro, float alto) = Corpo(TipoEdificio.MercatoCoperto);
            Muri(pezzi, TipoEdificio.MercatoCoperto, Crema);
            foreach (float x in new[] { -0.05f, 0.25f, 0.55f })
                pezzi.Add(new Pezzo(x, davanti - 0.01f, 0.18f, 0.02f, 0.06f, 0.17f, Finestra));
            // La volta: tre strati sempre piu' stretti, come la scuola ma in lungo.
            float z = (davanti + dietro) / 2f, profondo = dietro - davanti + 0.06f, quota = alto;
            foreach (float parte in new[] { 1f, 0.8f, 0.55f, 0.3f })
            {
                pezzi.Add(new Pezzo(0f, z, largo + 0.06f, profondo * parte, quota, quota + 0.035f, VerdeAcqua));
                quota += 0.035f;
            }

            // Due tende a righe davanti.
            foreach (float x in new[] { -0.55f, 0.55f })
                for (int i = 0; i < 3; i++)
                    pezzi.Add(new Pezzo(x - 0.1f + 0.1f * i, davanti - 0.04f, 0.1f, 0.06f, 0.18f, 0.21f, i % 2 == 0 ? Giallo : Righe));
            // Lo stendardo in fondo.
            pezzi.Add(new Pezzo(-0.55f, FondoSegno, 0.04f, 0.04f, 0f, AltezzaOpera, Palo));
            pezzi.Add(new Pezzo(-0.42f, FondoSegno, 0.24f, 0.02f, AltezzaOpera - 0.22f, AltezzaOpera - 0.02f, Giallo));
            pezzi.Add(new Pezzo(-0.42f, FondoSegno - 0.012f, 0.24f, 0.005f, AltezzaOpera - 0.14f, AltezzaOpera - 0.1f, Verde));
        }
    }
}
