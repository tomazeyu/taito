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
    }
}
