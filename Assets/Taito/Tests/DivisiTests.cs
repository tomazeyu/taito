using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Varianti sui divisi, spente per difetto: C (le idee pesano anche a 100) e D (si segue chi convince di piu').
    /// Valgono solo contro l'attivista rivale.
    /// </summary>
    public class DivisiTests
    {
        private const double Tolleranza = 1e-9;

        private static ParametriSimulazione Con(char variante) => new ParametriSimulazione
        {
            IdeePesanoAncheA100 = variante == 'C',
            SiSegueChiConvinceDiPiu = variante == 'D'
        };

        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static void Sostegni(Partita p, int id, double tuo, double suo)
        {
            A(p, id).Imposta(Grandezza.Sostegno, Io, tuo);
            A(p, id).Imposta(Grandezza.Sostegno, Lui, suo);
        }

        // --- Variante C (e D, che la contiene) ---

        [Test]
        public void Parlare_A100DaTutteEDue_LAltroPerdeMetaDellaSpinta()
        {
            foreach (char v in new[] { 'C', 'D' })
            {
                Partita p = VuotaCon(Con(v), TipoRivale.AttivistaRivale);
                Sostegni(p, 5, 100, 100);
                p.Esegui(Azione.Parlare(Io, 5));
                Assert.AreEqual(100, A(p, 5).Sostegno(Io), Tolleranza, v.ToString());
                // Schierato con il rivale: un terzo di 12, per 0,8 di testardaggine (50) = 3,2; meta' = 1,6.
                Assert.AreEqual(100 - 1.6, A(p, 5).Sostegno(Lui), Tolleranza, v.ToString());
                Assert.AreEqual(Causa.IdeeInConcorrenza, p.Cause.Di(5).Single().Causa);
            }

            Partita oggi = VuotaCon(new ParametriSimulazione(), TipoRivale.AttivistaRivale);
            Sostegni(oggi, 5, 100, 100);
            oggi.Esegui(Azione.Parlare(Io, 5));
            Assert.AreEqual(100, A(oggi, 5).Sostegno(Lui), "spenta: a 100 non toglie niente");
            Assert.That(oggi.Cause.Di(5), Is.Empty);
        }

        [Test]
        public void Parlare_A100DaUnaParte_LAltroPerdeMetaDellaSpintaPiena()
        {
            Partita p = VuotaCon(Con('C'), TipoRivale.AttivistaRivale);
            Sostegni(p, 5, 100, 30);
            p.Esegui(Azione.Parlare(Io, 5));
            Assert.AreEqual(30 - 9.6 / 2, A(p, 5).Sostegno(Lui), Tolleranza); // 12 x 0,8, non schierato

            // Sotto 100 l'aumento vero e' la spinta fino al limite; l'altro perde comunque meta' della spinta.
            Partita vicino = VuotaCon(Con('C'), TipoRivale.AttivistaRivale);
            Sostegni(vicino, 5, 95, 30);
            vicino.Esegui(Azione.Parlare(Io, 5));
            Assert.AreEqual(100, A(vicino, 5).Sostegno(Io), Tolleranza);
            Assert.AreEqual(30 - 4.8, A(vicino, 5).Sostegno(Lui), Tolleranza);
        }

        [Test]
        public void TestardaggineMassima_LaSpintaEDopoLaTestardaggine()
        {
            Partita p = VuotaCon(Con('C'), TipoRivale.AttivistaRivale, tratti: id => (50, 100, 50));
            Sostegni(p, 5, 100, 30);
            p.Esegui(Azione.Parlare(Io, 5));
            Assert.AreEqual(30 - 12 * 0.6 / 2, A(p, 5).Sostegno(Lui), Tolleranza);

            // L'aiuto non passa dalla testardaggine: meta' di SostegnoAiuto.
            Partita aiuto = VuotaCon(Con('C'), TipoRivale.AttivistaRivale, tratti: id => (50, 100, 50));
            Sostegni(aiuto, 5, 100, 30);
            aiuto.Esegui(Azione.Aiutare(Io, 5));
            Assert.AreEqual(30 - aiuto.Parametri.SostegnoAiuto / 2, A(aiuto, 5).Sostegno(Lui), Tolleranza);
        }

        [Test]
        public void Contagio_RestaComeOggi()
        {
            Partita p = VuotaCon(Con('C'), TipoRivale.AttivistaRivale, legami: new[] { (5, 6), (5, 7) });
            Sostegni(p, 5, 100, 30);
            A(p, 6).Imposta(Grandezza.Sostegno, Io, 100);
            A(p, 7).Imposta(Grandezza.Sostegno, Io, 100);
            p.AvanzaScatto();
            Assert.That(p.Cause.Di(5).Where(v => v.Causa == Causa.IdeeInConcorrenza), Is.Empty, "a 100 il contagio non toglie niente");
        }

        [Test]
        public void ControLaBanda_NienteCambia()
        {
            foreach (char v in new[] { 'C', 'D' })
            {
                Partita p = VuotaCon(Con(v), TipoRivale.BandaDelMercato);
                Sostegni(p, 5, 100, 70);
                p.Esegui(Azione.Parlare(Io, 5));
                Assert.AreEqual(70, A(p, 5).Sostegno(Lui), v.ToString());
                Assert.That(p.Cause.Di(5), Is.Empty);
                Sostegni(p, 6, 100, 60);
                Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 6)).Tipo, v.ToString());
            }
        }

        // --- Variante D ---

        [Test]
        public void Distanza14_Diviso_Distanza15_Segue()
        {
            Partita p = VuotaCon(Con('D'), TipoRivale.AttivistaRivale);
            Sostegni(p, 1, 74, 60);
            Sostegni(p, 2, 75, 60);
            Sostegni(p, 3, 60, 75);
            Sostegni(p, 4, 60, 74);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 1)).Tipo);
            Assert.IsTrue(p.PosizioneDi(A(p, 2)).Segue(Io));
            Assert.IsTrue(p.PosizioneDi(A(p, 3)).Segue(Lui));
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 4)).Tipo);

            Partita spenta = VuotaCon(Con('C'), TipoRivale.AttivistaRivale);
            Sostegni(spenta, 2, 75, 60);
            Assert.AreEqual(TipoPosizione.Diviso, spenta.PosizioneDi(A(spenta, 2)).Tipo, "solo la D cambia le posizioni");
        }

        [Test]
        public void Sostegno100_DaUnaParteEDaTutteEDue()
        {
            Partita p = VuotaCon(Con('D'), TipoRivale.AttivistaRivale);
            Sostegni(p, 1, 100, 100);
            Sostegni(p, 2, 100, 85);
            Sostegni(p, 3, 100, 86);
            Sostegni(p, 4, 100, 59);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 1)).Tipo);
            Assert.IsTrue(p.PosizioneDi(A(p, 2)).Segue(Io));
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 3)).Tipo);
            Assert.IsTrue(p.PosizioneDi(A(p, 4)).Segue(Io), "sotto 60 verso l'altro: segue come oggi");
        }

        [Test]
        public void PauraInsiemeAlSostegno()
        {
            Partita p = VuotaCon(Con('D'), TipoRivale.AttivistaRivale);
            // Segue te e teme il rivale (sostegno verso di lui sotto 60): diviso come oggi.
            Sostegni(p, 1, 100, 10);
            A(p, 1).Imposta(Grandezza.Paura, Lui, 80);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 1)).Tipo);

            // Sostegno almeno 60 verso tutti e due, 20 punti in piu' verso di te: segue te, anche se teme il rivale.
            Sostegni(p, 2, 90, 70);
            A(p, 2).Imposta(Grandezza.Paura, Lui, 80);
            Assert.IsTrue(p.PosizioneDi(A(p, 2)).Segue(Io));

            // Solo paura verso il rivale: si piega come oggi.
            A(p, 3).Imposta(Grandezza.Paura, Lui, 80);
            Assert.IsTrue(p.PosizioneDi(A(p, 3)).SiPiega(Lui));
        }

        [Test]
        public void RivaleFuoriScena_NonConta()
        {
            Partita p = VuotaCon(Con('D'), TipoRivale.AttivistaRivale);
            p.Fazione(Lui).InScena = false;
            Sostegni(p, 1, 70, 100);
            Sostegni(p, 2, 100, 100);
            Assert.IsTrue(p.PosizioneDi(A(p, 1)).Segue(Io));
            Assert.IsTrue(p.PosizioneDi(A(p, 2)).Segue(Io));
        }

        [Test]
        public void Anteprima_UgualeAllEsito()
        {
            foreach (char v in new[] { 'C', 'D' })
            {
                Partita p = VuotaCon(Con(v), TipoRivale.AttivistaRivale);
                Sostegni(p, 5, 100, 86); // con la D: diviso (14), dopo Parlare 84,4 (15,6) ti segue
                Anteprima anteprima = p.Anteprima(Azione.Parlare(Io, 5));
                EsitoAzione esito = p.Esegui(Azione.Parlare(Io, 5));
                CollectionAssert.AreEqual(esito.Variazioni, anteprima.Variazioni, v.ToString());
                if (v == 'D')
                {
                    Assert.IsTrue(p.PosizioneDi(A(p, 5)).Segue(Io));
                    Assert.AreEqual(5, anteprima.Cambi.Single().IdAbitante);
                }
                else Assert.That(anteprima.Cambi, Is.Empty);
            }
        }

        // --- Il rivale attivista parla e aiuta anche i divisi, dopo gli indecisi ---

        /// <summary>Isolato 8 (di partenza del rivale): 80 e 81 indecisi, 85 e 86 divisi con il vantaggio del rivale piu' alto.</summary>
        private static Partita ConDivisiNellIsolatoDelRivale(ParametriSimulazione par, bool conIndecisi)
        {
            Partita p = VuotaCon(par, TipoRivale.AttivistaRivale);
            p.Comportamento = new ComportamentoRivale();
            for (int id = 80; id < 90; id++) Sostegni(p, id, 100, 100);
            if (conIndecisi)
            {
                Sostegni(p, 80, 0, 0);
                Sostegni(p, 81, 0, 0);
            }

            Sostegni(p, 85, 90, 100);
            Sostegni(p, 86, 95, 100);
            return p;
        }

        private static List<int> DelRivale(Partita p, TipoAzione tipo) =>
            p.Azioni.Where(a => a.Fatta && a.Azione.Chi == Lui && a.Azione.Tipo == tipo).Select(a => a.Azione.Bersaglio).ToList();

        [Test]
        public void Rivale_ParlaPrimaAgliIndecisiPoiAiDivisi()
        {
            Partita p = ConDivisiNellIsolatoDelRivale(Con('C'), conIndecisi: true);
            Avanza(p, 2); // la prima settimana annuncia l'isolato, la seconda ci parla
            CollectionAssert.AreEqual(new[] { 80, 81, 85, 86 }, DelRivale(p, TipoAzione.Parlare));

            Partita oggi = ConDivisiNellIsolatoDelRivale(new ParametriSimulazione(), conIndecisi: true);
            Avanza(oggi, 2);
            CollectionAssert.AreEqual(new[] { 80, 81 }, DelRivale(oggi, TipoAzione.Parlare));
        }

        [Test]
        public void Rivale_SenzaIndecisi_AiutaIlDivisoPiuVicino()
        {
            Partita p = ConDivisiNellIsolatoDelRivale(Con('D'), conIndecisi: false);
            Avanza(p, 1);
            Assert.AreEqual(85, DelRivale(p, TipoAzione.Aiutare).First());

            Partita oggi = ConDivisiNellIsolatoDelRivale(new ParametriSimulazione(), conIndecisi: false);
            Avanza(oggi, 1);
            Assert.That(DelRivale(oggi, TipoAzione.Aiutare), Is.Empty);
        }

        // --- Partite intere ---

        /// <summary>Copione e rivale -> impronta delle 30 partite con le regole di oggi, misurata sul commit 2e6b741.</summary>
        private static readonly Dictionary<string, string> Oggi = new Dictionary<string, string>
        {
            { "SoloA1/BandaDelMercato", "f50142a5a9a230b0" },
            { "SoloA1/AttivistaRivale", "d5c30ad7e7e72684" },
            { "A1A2A4/BandaDelMercato", "ce651cd06fdd052c" },
            { "A1A2A4/AttivistaRivale", "1f4ebd6bcae23cf1" },
            { "SoloBanda/BandaDelMercato", "538d76d6b1b4ce1a" },
            { "SoloBanda/AttivistaRivale", "7634f55d3893e74d" },
            { "Misto/BandaDelMercato", "1e3ac314083f8ca0" },
            { "Misto/AttivistaRivale", "e79c17fca4520338" },
            { "BandaPrudente/BandaDelMercato", "1ea70c3678bf25e9" },
            { "BandaPrudente/AttivistaRivale", "76c4b7704d604edd" },
            { "AttivistaFurbo/BandaDelMercato", "2586b07ff2e28773" },
            { "AttivistaFurbo/AttivistaRivale", "9cd5a4362c6b4e7a" },
            { "BandaFurba/BandaDelMercato", "d1b6df3c5afb4145" },
            { "BandaFurba/AttivistaRivale", "905ee845afc68b02" },
            { "AttivistaFurboDivisi/BandaDelMercato", "2586b07ff2e28773" },
            { "AttivistaFurboDivisi/AttivistaRivale", "9cd5a4362c6b4e7a" },
            { "AttivistaFurboConParchi/BandaDelMercato", "46dcfbfa726b9681" },
            { "AttivistaFurboConParchi/AttivistaRivale", "e632dc696df6e0a7" },
            { "BandaFurbaConParchi/BandaDelMercato", "1bc30328730ec54d" },
            { "BandaFurbaConParchi/AttivistaRivale", "03f8ade47b19f070" },
            { "AttivistaParchiAlConfine/BandaDelMercato", "46dcfbfa726b9681" },
            { "AttivistaParchiAlConfine/AttivistaRivale", "e632dc696df6e0a7" },
        };

        [Test]
        public void ConLeVariantiSpente_LePartiteSonoQuelleDiOggi()
        {
            var diverse = new List<string>();
            foreach (KeyValuePair<string, string> attesa in Oggi)
            {
                string[] parti = attesa.Key.Split('/');
                var copione = (Copione)System.Enum.Parse(typeof(Copione), parti[0]);
                var rivale = (TipoRivale)System.Enum.Parse(typeof(TipoRivale), parti[1]);
                string trovata = ImprontaDiOggiTests.Impronta(copione, rivale, new ParametriSimulazione());
                if (trovata != attesa.Value) diverse.Add($"{attesa.Key}: {trovata}");
            }

            Assert.That(diverse, Is.Empty);
        }

        [Test]
        public void ControLaBandaRivale_LeVariantiNonCambianoLePartite()
        {
            var diverse = new List<string>();
            foreach (Copione copione in new[] { Copione.AttivistaFurbo, Copione.AttivistaFurboConParchi, Copione.BandaFurba, Copione.BandaFurbaConParchi })
            {
                string attesa = Oggi[$"{copione}/{TipoRivale.BandaDelMercato}"];
                foreach (char v in new[] { 'C', 'D' })
                {
                    string trovata = ImprontaDiOggiTests.Impronta(copione, TipoRivale.BandaDelMercato, Con(v));
                    if (trovata != attesa) diverse.Add($"{copione}, variante {v}: {trovata}");
                }
            }

            Assert.That(diverse, Is.Empty);
        }
    }
}
