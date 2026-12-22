using NUnit.Framework;
using UnityEngine;

namespace Taito.Gioco.Tests
{
    public class MappaTests
    {
        /// <summary>Le pedine coprono tutto il blocco, centrate, senza toccarsi e senza uscire, con 10-14 abitanti.</summary>
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        [TestCase(13)]
        [TestCase(14)]
        public void PostiPedine_CentratiSuTuttoIlBlocco(int quante)
        {
            Vector2[] posti = Mappa.PostiPedine(quante);

            Assert.That(posti.Length, Is.EqualTo(quante));
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (Vector2 p in posti)
            {
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }

            // Centrate: tanto spazio davanti quanto in fondo, a destra quanto a sinistra.
            Assert.That(maxX + minX, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(maxY + minY, Is.EqualTo(0f).Within(1e-4f));

            // Su tutto il blocco: la prima e l'ultima fila a non piu' di un passo dal bordo del lato occupato.
            float bordo = Mappa.LatoOccupato / 2f;
            Assert.That(maxX, Is.GreaterThanOrEqualTo(bordo - Mappa.PassoPedine));
            Assert.That(maxY, Is.GreaterThanOrEqualTo(bordo - Mappa.PassoPedine));

            // Dentro il blocco anche passeggiando.
            float margine = Mappa.LatoBlocco / 2f - Mappa.RaggioPasseggio - Mappa.DiametroPedina / 2f;
            Assert.That(Mathf.Max(maxX, maxY), Is.LessThanOrEqualTo(margine));

            for (int i = 0; i < posti.Length; i++)
                for (int j = i + 1; j < posti.Length; j++)
                    Assert.That(Vector2.Distance(posti[i], posti[j]), Is.GreaterThanOrEqualTo(Mappa.PassoPedine - 1e-4f));
        }
    }
}
