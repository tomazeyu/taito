using System.Collections.Generic;
using NUnit.Framework;
using Taito.Gioco;

namespace Taito.Gioco.Tests
{
    /// <summary>I posti dei fumetti (T25): niente sovrapposizioni, la reazione con il numero ha la precedenza.</summary>
    public sealed class PostiDeiFumettiTests
    {
        private static readonly Riquadro[] Niente = new Riquadro[0];
        private static readonly List<(float X, float Y)> NessunaTesta = new List<(float, float)>();

        private static FumettoDaMettere Fumetto(int persona, float x, float y, float larga = 90f, float alta = 24f,
            bool precedenza = false, bool puntini = false) =>
            new FumettoDaMettere { Persona = persona, X = x, Y = y, Larga = larga, Alta = alta, Precedenza = precedenza, Puntini = puntini };

        private static List<int> Scegli(List<FumettoDaMettere> fumetti, IReadOnlyList<Riquadro> ostacoli = null,
            IReadOnlyList<Riquadro> targhe = null, List<(float X, float Y)> teste = null)
        {
            var esito = new List<int>();
            PostiDeiFumetti.Scegli(fumetti, ostacoli ?? Niente, targhe ?? Niente, () => teste ?? NessunaTesta, esito);
            return esito;
        }

        private static void NessunoSiTocca(List<FumettoDaMettere> fumetti, List<int> posti, IReadOnlyList<Riquadro> ostacoli)
        {
            for (int i = 0; i < fumetti.Count; i++)
            {
                if (posti[i] < 0) continue;
                Riquadro a = PostiDeiFumetti.Posto(fumetti[i], posti[i]);
                foreach (Riquadro o in ostacoli) Assert.IsFalse(a.Tocca(o), $"fumetto {i} {a} sopra l'ostacolo {o}");
                for (int j = i + 1; j < fumetti.Count; j++)
                {
                    if (posti[j] < 0) continue;
                    Riquadro b = PostiDeiFumetti.Posto(fumetti[j], posti[j]);
                    Assert.IsFalse(a.Tocca(b), $"fumetti {i} {a} e {j} {b} sovrapposti");
                }
            }
        }

        [Test]
        public void DueFumettiVicini_NonSiCoprono()
        {
            // "Hai sentito?" e "Puo' darsi." su due teste a 20 pixel: uno a destra, l'altro a sinistra o piu' su.
            var fumetti = new List<FumettoDaMettere> { Fumetto(1, 500f, 500f), Fumetto(2, 520f, 505f) };
            List<int> posti = Scegli(fumetti);
            Assert.That(posti, Has.All.GreaterThanOrEqualTo(0));
            NessunoSiTocca(fumetti, posti, Niente);
        }

        [Test]
        public void ReazioniDegliIsolatiEBandierine_SonoOstacoli_AncheMentreSvaniscono()
        {
            // La reazione dell'isolato a destra della testa, la bandierina a sinistra: il fumetto va su un piano piu' su.
            var ostacoli = new[] { new Riquadro(490f, 470f, 160f, 40f), new Riquadro(400f, 470f, 20f, 40f) };
            var fumetti = new List<FumettoDaMettere> { Fumetto(1, 500f, 500f) };
            List<int> posti = Scegli(fumetti, ostacoli);
            Assert.GreaterOrEqual(posti[0], 0);
            Assert.Greater(PostiDeiFumetti.Posti[posti[0]].Piani, 0);
            NessunoSiTocca(fumetti, posti, ostacoli);
        }

        [Test]
        public void SenzaPosto_IlFumettoNonSiMostra_LaReazioneSi()
        {
            // Tutto intorno alla testa e' occupato.
            var ostacoli = new[] { new Riquadro(300f, 300f, 400f, 200f) };
            var fumetti = new List<FumettoDaMettere>
            {
                Fumetto(1, 500f, 500f),
                Fumetto(2, 540f, 500f, puntini: true),
                Fumetto(3, 460f, 500f, precedenza: true)
            };
            List<int> posti = Scegli(fumetti, ostacoli);
            Assert.AreEqual(-1, posti[0], "la frase senza posto non si mostra");
            Assert.AreEqual(-1, posti[1], "i puntini senza posto non si mostrano");
            Assert.GreaterOrEqual(posti[2], 0, "la reazione con il numero si mostra sempre");
        }

        [Test]
        public void LaReazione_HaLaPrecedenza_SulPostoDiUnFumetto()
        {
            // Il fumetto stava a destra della sua testa; la reazione della persona accanto arriva dopo e vuole lo stesso
            // spazio: lo prende lei, il fumetto cerca un altro posto o sparisce.
            var fumetto = Fumetto(1, 500f, 500f);
            fumetto.PostoPrima = 0;
            var reazione = Fumetto(2, 510f, 500f, larga: 110f, alta: 44f, precedenza: true);
            var fumetti = new List<FumettoDaMettere> { fumetto, reazione };
            List<int> posti = Scegli(fumetti);
            Assert.GreaterOrEqual(posti[1], 0);
            NessunoSiTocca(fumetti, posti, Niente);
        }

        [Test]
        public void SceglieIlPostoCheCopreMenoTeste_UnaTargaValeTre()
        {
            // Tre teste sopra a destra, una sopra a sinistra.
            var teste = new List<(float X, float Y)> { (520f, 470f), (560f, 480f), (580f, 465f), (440f, 470f) };
            var reazione = Fumetto(1, 500f, 500f, larga: 110f, alta: 44f, precedenza: true);
            int posto = Scegli(new List<FumettoDaMettere> { reazione }, teste: teste)[0];
            Assert.AreEqual(3, PostiDeiFumetti.Copre(PostiDeiFumetti.Posto(reazione, 0), teste, Niente), "a destra 3 teste");
            Assert.AreEqual(PrimoMigliore(reazione, teste, Niente), posto);
            Assert.AreEqual(0, PostiDeiFumetti.Copre(PostiDeiFumetti.Posto(reazione, posto), teste, Niente));

            // Una targa proprio li' (vale 3): si sposta nel primo posto che copre meno.
            Riquadro dove = PostiDeiFumetti.Posto(reazione, posto);
            var targa = new[] { new Riquadro(dove.X + 20f, dove.Y + 10f, 60f, 20f) };
            int conTarga = Scegli(new List<FumettoDaMettere> { reazione }, targhe: targa, teste: teste)[0];
            Assert.AreNotEqual(posto, conTarga);
            Assert.AreEqual(PrimoMigliore(reazione, teste, targa), conTarga);
        }

        private static int PrimoMigliore(FumettoDaMettere f, List<(float X, float Y)> teste, IReadOnlyList<Riquadro> targhe)
        {
            int meglio = -1, costo = int.MaxValue;
            for (int p = 0; p < PostiDeiFumetti.Posti.Length; p++)
            {
                int c = PostiDeiFumetti.Copre(PostiDeiFumetti.Posto(f, p), teste, targhe);
                if (c < costo)
                {
                    costo = c;
                    meglio = p;
                }
            }

            return meglio;
        }

        [Test]
        public void IlPostoDelFotogrammaPrima_RestaSeELibero()
        {
            var f = Fumetto(1, 500f, 500f);
            f.PostoPrima = 3;
            Assert.AreEqual(3, Scegli(new List<FumettoDaMettere> { f })[0], "non salta da un posto all'altro");
        }

        [Test]
        public void NonAncoraMisurato_NonSiMostra()
        {
            Assert.AreEqual(-1, Scegli(new List<FumettoDaMettere> { Fumetto(1, 500f, 500f, larga: 0f, alta: 0f) })[0]);
        }
    }
}
