using NUnit.Framework;
using UnityEngine;

namespace Taito.Gioco.Tests
{
    /// <summary>Le misure della mappa che dipendono da Unity (T22): anelli, marciapiede, staccionata, tratteggio.</summary>
    public class MappaTests
    {
        /// <summary>Da fermi, gli anelli gialli di due vicini non si sovrappongono; archi e anelli escono dal corpo.</summary>
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        [TestCase(13)]
        [TestCase(14)]
        public void Anelli_DaFermi_NonSiSovrappongono(int quante)
        {
            (float X, float Z)[] posti = PostiPersone.Di(quante);
            for (int i = 0; i < posti.Length; i++)
                for (int j = i + 1; j < posti.Length; j++)
                {
                    float d = Vector2.Distance(new Vector2(posti[i].X, posti[i].Z), new Vector2(posti[j].X, posti[j].Z));
                    Assert.That(d, Is.GreaterThanOrEqualTo(2f * Mappa.RaggioAnelloFuori - 1e-4f));
                }

            Assert.That(Mappa.RaggioArcoDentro, Is.GreaterThan(Omino.RaggioCorpo));
            Assert.That(Mappa.RaggioAnelloDentro, Is.GreaterThan(Mappa.RaggioArcoFuori));
        }

        /// <summary>Lotto dentro il marciapiede; staccionata sul marciapiede; tratteggio sul lotto, fuori dalle persone.</summary>
        [Test]
        public void Bordi_OgnunoAlSuoPosto()
        {
            Assert.That(Mappa.Passo, Is.EqualTo(5.5f));
            Assert.That(Mappa.LatoLotto, Is.LessThan(Mappa.LatoBlocco));
            foreach (float staccionata in new[] { Mappa.StaccionataTua, Mappa.StaccionataRivale })
            {
                Assert.That(staccionata, Is.GreaterThan(Mappa.LatoLotto / 2f));
                Assert.That(staccionata, Is.LessThan(Mappa.LatoBlocco / 2f));
            }

            (float minX, float maxX, _, _) = PostiPersone.Zona;
            float tratteggioDentro = Mappa.LatoLotto / 2f - Mappa.RientroTratteggio - Mappa.LarghezzaTratteggio / 2f;
            Assert.That(tratteggioDentro, Is.GreaterThanOrEqualTo(maxX - 1e-4f));
            Assert.That(-tratteggioDentro, Is.LessThanOrEqualTo(minX + 1e-4f));
        }

        /// <summary>Il contorno dei divisi ha lo stesso spessore tutto intorno: fianchi, spalle e cima (T22).</summary>
        [Test]
        public void Contorno_SpessoreUgualeTuttoIntorno()
        {
            var profilo = new System.Collections.Generic.List<Vector2>();
            foreach (var (raggio, altezza) in Omino.Profilo) profilo.Add(new Vector2(raggio, altezza));
            var fuori = FormeMappa.Allargato(profilo, Omino.SpessoreContorno);

            // Dalla seconda all'ultima: la base scende sotto il lotto, quindi non si conta.
            for (int i = 1; i < fuori.Count; i++)
            {
                float vicino = float.MaxValue;
                for (int k = 0; k < profilo.Count - 1; k++)
                    vicino = Mathf.Min(vicino, DistanzaDalTratto(fuori[i], profilo[k], profilo[k + 1]));
                Assert.That(vicino, Is.EqualTo(Omino.SpessoreContorno).Within(0.15f * Omino.SpessoreContorno), $"punto {i}");
            }
        }

        /// <summary>Oltre lo zoom delle misure la targa si rimpicciolisce con la mappa, ma non sotto il minimo (T22).</summary>
        [Test]
        public void Targhe_ScalanoConLoZoom()
        {
            Assert.That(Interfaccia.ScalaTarga(Telecamera.ZoomMinimo), Is.EqualTo(1f));
            Assert.That(Interfaccia.ScalaTarga(Telecamera.ZoomIniziale) * Telecamera.ZoomIniziale,
                Is.EqualTo(Interfaccia.ZoomDelleTarghe).Within(1e-4f), "nella vista iniziale copre lo stesso pezzo di mappa");
            Assert.That(Interfaccia.ScalaTarga(Telecamera.ZoomMassimo), Is.GreaterThanOrEqualTo(Interfaccia.ScalaMinimaTarga));
        }

        private static float DistanzaDalTratto(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
