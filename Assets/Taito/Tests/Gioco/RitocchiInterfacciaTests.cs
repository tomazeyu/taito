using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using GruppoBarra = Taito.Gioco.ElencoAzioni.GruppoBarra;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Ritocchi dell'interfaccia (T48), la parte in C# puro: la barra con tutte le azioni nel loro posto, l'aspetto
    /// trascurato fatto di mucchi sul marciapiede, la frase dell'aspetto nella scheda e la legenda, niente piu' «···».
    /// </summary>
    public sealed class RitocchiInterfacciaTests
    {
        // ---------------------------------------------------------------- la barra

        [Test]
        public void Barra_OgniAzioneAccesaHaIlSuoPulsante()
        {
            var par = new ParametriSimulazione();
            List<ElencoAzioni.PostoBarra> posti = ElencoAzioni.PostiDellaBarra(par);
            foreach (TipoAzione tipo in ElencoAzioni.DellaBarra(par))
            {
                // I parchi, con le caselle, stanno nel menu delle caselle.
                if (Array.IndexOf(ElencoAzioni.Parchi, tipo) >= 0 && MenuDelLotto.ConLotti(par)) continue;
                Assert.That(posti.Count(x => x.Tipo == tipo), Is.EqualTo(tipo == TipoAzione.ChiedereUnPrestito ? 2 : 1), tipo.ToString());
            }

            Assert.That(posti.Select(x => x.Tipo).Distinct().Count(), Is.EqualTo(30), "30 azioni (rivale vivo 2: piu' Sabotare; 3: piu' Ascoltare)");
            Assert.That(posti.Count, Is.EqualTo(31), "31 pulsanti: il prestito e' due");
            CollectionAssert.AreEqual(new TipoPrestito?[] { TipoPrestito.Banca, TipoPrestito.Strozzino },
                posti.Where(x => x.Tipo == TipoAzione.ChiedereUnPrestito).Select(x => x.Prestito));
        }

        [Test]
        public void Barra_LaFilaStaNellaLarghezza()
        {
            var par = new ParametriSimulazione();
            int pulsanti = ElencoAzioni.PostiDellaBarra(par).Count;
            int gruppi = ElencoAzioni.Gruppi.Count(g => ElencoAzioni.DelGruppo(par, g).Count > 0);
            Assert.That(ElencoAzioni.LarghezzaFila(pulsanti, gruppi, ElencoAzioni.LatoPulsante), Is.LessThanOrEqualTo(ElencoAzioni.LarghezzaPannello));
            Assert.That(ElencoAzioni.LarghezzaFila(pulsanti, gruppi, ElencoAzioni.LatoPulsanteStretto), Is.LessThanOrEqualTo(ElencoAzioni.LarghezzaPannello));
            // Rivale vivo 7: in 16:10 il pannello e' largo 1728; tutte le icone, senza "···".
            Assert.That(ElencoAzioni.LarghezzaFilaStretta(pulsanti, gruppi), Is.LessThanOrEqualTo(ElencoAzioni.LarghezzaPannello1610));
        }

        [Test]
        public void Barra_PostoFisso_NonDipendeDallaPartita()
        {
            // Con una regola spenta sparisce solo quel pulsante: gli altri restano nello stesso ordine.
            var tutte = new ParametriSimulazione();
            var senza = new ParametriSimulazione { FarIncontrarePossibile = false };
            foreach (GruppoBarra g in ElencoAzioni.Gruppi)
            {
                var prima = ElencoAzioni.DelGruppo(tutte, g).Select(x => x.ToString()).Where(x => x != nameof(TipoAzione.FarIncontrare)).ToList();
                CollectionAssert.AreEqual(prima, ElencoAzioni.DelGruppo(senza, g).Select(x => x.ToString()), g.ToString());
            }

            // Gli uomini stanno a vista anche senza uomini (prima c'era solo Reclutare).
            Assert.That(ElencoAzioni.DelGruppo(tutte, GruppoBarra.Uomini).Count, Is.EqualTo(10)); // rivale vivo 2: piu' Sabotare
        }

        [Test]
        public void Guida_NienteAltroNeTrePunti()
        {
            var par = new ParametriSimulazione();
            var testi = Frasi.GuidaFermentoBasi(par).Concat(Frasi.GuidaFermentoSimboli(par)).Concat(Frasi.GuidaLavoriBasi(par))
                .Concat(Frasi.GuidaLavoriSimboli(par)).ToList();
            foreach (string testo in testi)
            {
                StringAssert.DoesNotContain("···", testo);
                StringAssert.DoesNotContain("«altro»", testo);
            }
        }

        // ---------------------------------------------------------------- l'aspetto trascurato

        [Test]
        public void Trascurato_SoloSulMarciapiede_ATreMucchi_SacchiCestinoCarteErba()
        {
            IReadOnlyList<AspettoIsolato.Pezzo> pezzi = AspettoIsolato.Pezzi(StatoAspetto.Trascurato);
            Assert.That(AspettoIsolato.Mucchi.Length, Is.EqualTo(3));
            foreach (AspettoIsolato.Pezzo p in pezzi)
            {
                // Niente sul lotto: ogni pezzo sta tutto oltre il bordo del lotto, su uno dei lati.
                float fuori = Math.Max(Math.Abs(p.X) - p.Largo / 2f, Math.Abs(p.Z) - p.Profondo / 2f);
                Assert.That(fuori, Is.GreaterThanOrEqualTo(AspettoIsolato.MezzoLotto - 1e-4f), $"sul lotto: {p.X} {p.Z}");
                Assert.That(p.Base, Is.GreaterThanOrEqualTo(AspettoIsolato.Marciapiede - 1e-4f));
                Assert.That(p.Cima, Is.LessThan(AspettoIsolato.Lotto));
                // Vicino a uno dei tre mucchi.
                Assert.That(AspettoIsolato.Mucchi.Min(m => Distanza(p.X, p.Z, m.X, m.Z)), Is.LessThan(0.4f), $"sparso: {p.X} {p.Z}");
            }

            Assert.That(pezzi.Any(p => p.Forma == FormaAspetto.Palla), "i sacchi tondi");
            Assert.That(pezzi.Any(p => p.Forma == FormaAspetto.Sdraiato), "il cestino rovesciato");
            Assert.That(pezzi.Count(p => p.Cima - p.Base < 0.02f), Is.GreaterThanOrEqualTo(3), "le carte");
        }

        [Test]
        public void Trascurato_LontanoDagliAngoliEDalleBancarelle()
        {
            foreach ((float x, float z, bool _) in AspettoIsolato.Mucchi)
            {
                Assert.That(Math.Min(Math.Abs(x), Math.Abs(z)), Is.LessThan(1.4f), "lontano dagli angoli (lampioni, sede)");
                for (int i = 0; i < 3; i++)
                {
                    (float bx, float bz) = EdificiSullaMappa.PostoSulMarciapiede(i);
                    Assert.That(Distanza(x, z, bx, bz), Is.GreaterThan(1f), $"bancarella {i}");
                }
            }
        }

        // ---------------------------------------------------------------- l'aspetto curato (T49)

        [Test]
        public void Curato_PocheAiuole_ConBordoCespugliTondiEFioriDiUnColore()
        {
            IReadOnlyList<AspettoIsolato.Pezzo> pezzi = AspettoIsolato.Pezzi(StatoAspetto.Curato);
            Assert.That(AspettoIsolato.Aiuole.Length, Is.InRange(3, 4), "tre o quattro aiuole, non otto");
            var perAiuola = new List<AspettoIsolato.Pezzo>[AspettoIsolato.Aiuole.Length];
            for (int a = 0; a < perAiuola.Length; a++) perAiuola[a] = new List<AspettoIsolato.Pezzo>();
            foreach (AspettoIsolato.Pezzo p in pezzi)
            {
                float fuori = Math.Max(Math.Abs(p.X) - p.Largo / 2f, Math.Abs(p.Z) - p.Profondo / 2f);
                Assert.That(fuori, Is.GreaterThanOrEqualTo(AspettoIsolato.MezzoLotto - 1e-4f), $"sul lotto: {p.X} {p.Z}");
                Assert.That(Math.Max(Math.Abs(p.X) + p.Largo / 2f, Math.Abs(p.Z) + p.Profondo / 2f),
                    Is.LessThanOrEqualTo(AspettoIsolato.MezzoBlocco), $"in strada: {p.X} {p.Z}");
                Assert.That(p.Base, Is.GreaterThanOrEqualTo(AspettoIsolato.Marciapiede - 1e-4f));
                Assert.That(p.Cima, Is.LessThan(AspettoIsolato.Lotto), "sotto il piano del lotto: non copre le persone");
                // Niente cubetti: le sole scatole sono il bordo e la terra, lunghe quasi quanto l'aiuola.
                if (p.Forma == FormaAspetto.Scatola)
                    Assert.That(Math.Max(p.Largo, p.Profondo), Is.GreaterThan(AspettoIsolato.LungaAiuola * 0.8f), "cubetto");
                int vicina = Enumerable.Range(0, perAiuola.Length)
                    .OrderBy(a => Distanza(p.X, p.Z, AspettoIsolato.Aiuole[a].X, AspettoIsolato.Aiuole[a].Z)).First();
                Assert.That(Distanza(p.X, p.Z, AspettoIsolato.Aiuole[vicina].X, AspettoIsolato.Aiuole[vicina].Z),
                    Is.LessThan(AspettoIsolato.LungaAiuola / 2f + 0.05f), $"sparso: {p.X} {p.Z}");
                perAiuola[vicina].Add(p);
            }

            foreach (List<AspettoIsolato.Pezzo> aiuola in perAiuola)
            {
                Assert.That(aiuola.Count(p => p.Forma == FormaAspetto.Scatola && p.Base <= AspettoIsolato.Marciapiede + 1e-4f),
                    Is.EqualTo(1), "il bordo basso");
                var cespugli = aiuola.Where(p => p.Forma == FormaAspetto.Palla && p.Largo >= 0.1f).ToList();
                var fiori = aiuola.Where(p => p.Forma == FormaAspetto.Palla && p.Largo < 0.1f).ToList();
                Assert.That(cespugli.Count, Is.GreaterThanOrEqualTo(3));
                Assert.That(cespugli.Select(p => p.Colore).Distinct().Count(), Is.EqualTo(2), "due verdi");
                Assert.That(cespugli.Select(p => p.Largo).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "grandezze diverse");
                Assert.That(fiori.Count, Is.GreaterThan(0));
                Assert.That(fiori.Select(p => p.Colore).Distinct().Count(), Is.EqualTo(1), "un colore di fiore per aiuola");
                Assert.That(cespugli.Select(p => p.Colore), Has.No.Member(fiori[0].Colore));
            }
        }

        [Test]
        public void Curato_LontanoDagliAngoliEDalleBancarelle()
        {
            foreach ((float x, float z, bool lungoX) in AspettoIsolato.Aiuole)
            {
                float lungo = lungoX ? x : z;
                Assert.That(Math.Abs(lungo) + AspettoIsolato.LungaAiuola / 2f, Is.LessThan(1.4f), "lontano dagli angoli (lampioni, sede)");
                for (int i = 0; i < 3; i++)
                {
                    (float bx, float bz) = EdificiSullaMappa.PostoSulMarciapiede(i);
                    Assert.That(Distanza(x, z, bx, bz) - AspettoIsolato.LungaAiuola / 2f, Is.GreaterThan(0.8f), $"bancarella {i}");
                }
            }
        }

        private static float Distanza(float x0, float z0, float x1, float z1) =>
            (float)Math.Sqrt((x0 - x1) * (x0 - x1) + (z0 - z1) * (z0 - z1));

        // ---------------------------------------------------------------- la frase e la legenda

        [Test]
        public void Scheda_AspettoTrascurato_DiceSogliaEChiLaAlza()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            Isolato b = p.Quartiere.Isolati[0];
            Metti(b, 20, 30, 40);
            string frase = Frasi.AspettoDellIsolato(p, 0);
            StringAssert.StartsWith($"trascurato: qualità {Frasi.QualitaIntera(b.Qualita)}, sotto {AspettoIsolato.SogliaTrascurato}", frase);
            StringAssert.Contains("La alzano", frase);
            StringAssert.Contains($"ambiente +{Frasi.Numero(p.Parametri.AmbienteIlluminare)}", frase);

            Metti(b, 80, 80, 80);
            frase = Frasi.AspettoDellIsolato(p, 0);
            StringAssert.StartsWith($"curato: qualità 80, da {AspettoIsolato.SogliaCurato} in su", frase);
            StringAssert.Contains("La abbassano", frase);

            Metti(b, 55, 55, 55);
            StringAssert.StartsWith("normale: qualità 55", Frasi.AspettoDellIsolato(p, 0));
            Assert.That(Frasi.QualitaDellIsolato(p, 0).Select(r => r.Item1), Has.Member("Aspetto"));
        }

        [Test]
        public void RiquadroDellaMappa_UnaRigaBreve_SoloTrascuratoOCurato()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            Isolato b = p.Quartiere.Isolati[0];
            Metti(b, 80, 80, 80);
            Assert.That(DescriviBersaglio.Di(p, null, 0, null, null).Righe, Has.Member("Curato: qualità 80"));
            Metti(b, 25, 25, 25);
            Assert.That(DescriviBersaglio.Di(p, null, 0, null, null).Righe, Has.Member("Trascurato: qualità 25"));
            Metti(b, 55, 55, 55);
            Assert.That(DescriviBersaglio.Di(p, null, 0, null, null).Righe.Any(r => r.Contains("qualità")), Is.False, "normale: niente");
        }

        /// <summary>I valori dell'isolato hanno il setter interno al nucleo: qui si mettono per riflessione.</summary>
        private static void Metti(Isolato b, double ambiente, double ricchezza, double salute)
        {
            typeof(Isolato).GetProperty(nameof(Isolato.Ambiente)).SetValue(b, ambiente);
            typeof(Isolato).GetProperty(nameof(Isolato.Ricchezza)).SetValue(b, ricchezza);
            typeof(Isolato).GetProperty(nameof(Isolato.Salute)).SetValue(b, salute);
        }

        [Test]
        public void Legenda_TrascuratoECurato_ConLeSoglie()
        {
            StringAssert.Contains($"sotto {AspettoIsolato.SogliaTrascurato}", Frasi.LegendaTrascurato);
            StringAssert.Contains($"da {AspettoIsolato.SogliaCurato}", Frasi.LegendaCurato);
        }

        [Test]
        public void Comandi_InUnaSezioneAParte_ConIlTastoDelPannello()
        {
            StringAssert.Contains("L: apre o chiude questo pannello", Frasi.Comandi);
            StringAssert.Contains("F10", Frasi.Comandi);
            StringAssert.DoesNotContain("F9", Frasi.ComeSiGiocaTesto);
            StringAssert.Contains("casella", Frasi.ComeSiGiocaPer(new ParametriSimulazione()));
        }
    }
}
