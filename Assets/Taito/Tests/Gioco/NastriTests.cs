using System.Collections.Generic;
using NUnit.Framework;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco.Tests
{
    /// <summary>Archi a nastro e fumetti crema (T26): geometria, tempi, contrasto dei numeri.</summary>
    public sealed class NastriTests
    {
        [Test]
        public void Frazioni_DaZeroAUno_EPuntoSullaSpezzata()
        {
            var punti = new List<Vector2> { new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 30) };
            var frazioni = new List<float>();
            Assert.AreEqual(40f, Nastri.Frazioni(punti, frazioni), 1e-4f);
            Assert.AreEqual(new[] { 0f, 0.25f, 1f }, frazioni.ToArray());

            Vector2 meta = Nastri.Punto(punti, frazioni, 0.5f, out Vector2 verso);
            Assert.AreEqual(10f, meta.x, 1e-4f);
            Assert.AreEqual(10f, meta.y, 1e-4f);
            Assert.AreEqual(Vector2.up, verso);
            Assert.AreEqual(Vector2.zero, Nastri.Punto(punti, frazioni, 0f, out _));
            Assert.AreEqual(new Vector2(10, 30), Nastri.Punto(punti, frazioni, 1f, out _));
        }

        [Test]
        public void Tempi_SiDisegnaRestaSiRitira()
        {
            Assert.AreEqual(0.45f, ArchiEFumetti.SecondiDisegno, 1e-6f);
            Assert.AreEqual(1.05f, ArchiEFumetti.FinoA, 1e-6f);
            Assert.AreEqual(1.65f, ArchiEFumetti.VitaArco, 1e-5f);
            Assert.Less(Nastri.LargaPartenza, Nastri.LargaArrivo, "piu' largo verso chi riceve");
        }

        [TestCase(Grandezza.Sostegno)]
        [TestCase(Grandezza.Paura)]
        [TestCase(Grandezza.Rancore)]
        public void NumeriSulCrema_ContrastoAlmeno45(Grandezza grandezza)
        {
            Assert.GreaterOrEqual(Contrasto(Colori.DellaGrandezzaSulChiaro(grandezza), Colori.CremaFumetto), 4.5f);
            Assert.GreaterOrEqual(Contrasto(Colori.TestoFumetto, Colori.CremaFumetto), 4.5f);
        }

        private static float Contrasto(Color a, Color b)
        {
            float la = Luminanza(a), lb = Luminanza(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        private static float Luminanza(Color c)
        {
            static float Lineare(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Lineare(c.r) + 0.7152f * Lineare(c.g) + 0.0722f * Lineare(c.b);
        }
    }
}
