using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Quartieri diversi (T60-T65): le regole nuove del nucleo, e le partite di prima con le regole spente.</summary>
    public class QuartieriDiversiTests
    {
        /// <summary>Le impronte di T59 (commit b14a3e6, tutto acceso), 30 semi per copione e rivale.</summary>
        private static readonly Dictionary<string, string> ImpronteDiT59 = new()
        {
            { "AttivistaFermento/BandaDelMercato", "3f41eae644fa5386" },
            { "AttivistaFermento/AttivistaRivale", "96936d98031607bb" },
            { "AttivistaFermento/Imprenditore", "8e5b1efba78d2b0d" },
            { "BandaFermento/BandaDelMercato", "d5d33820c5359c85" },
            { "BandaFermento/AttivistaRivale", "49c4f1540ae949b1" },
            { "BandaFermento/Imprenditore", "9aaa6b3e6c947913" },
            { "Imprenditore/BandaDelMercato", "b8c20223dbcc5159" },
            { "Imprenditore/AttivistaRivale", "54205d454370f7ec" },
            { "Imprenditore/Imprenditore", "40a565c2bfbc1aa9" },
            { "AttivistaImprenditore/BandaDelMercato", "063dd7e0411456d3" },
            { "AttivistaImprenditore/AttivistaRivale", "d3a0a73d5d57a4ba" },
            { "AttivistaImprenditore/Imprenditore", "b5d1e44e0c4ecdbf" },
        };

        internal static ParametriSimulazione SenzaQuartieri()
        {
            var p = new ParametriSimulazione();
            foreach (string nome in NovitaDeiQuartieri) typeof(ParametriSimulazione).GetProperty(nome).SetValue(p, false);
            return p;
        }

        [Test]
        public void RegoleNuoveSpente_PartiteIdenticheAT59()
        {
            foreach (Copione c in new[] { Copione.AttivistaFermento, Copione.BandaFermento, Copione.Imprenditore, Copione.AttivistaImprenditore })
                foreach (TipoRivale r in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore })
                    Assert.That(ImprontaDiOggiTests.Impronta(c, r, SenzaQuartieri()), Is.EqualTo(ImpronteDiT59[$"{c}/{r}"]), $"{c}/{r}");
        }

        // ---- Parte 1: affidare un isolato ----

        private static ParametriSimulazione ConAffidare(bool ripetuto = false, bool affidare = true)
        {
            ParametriSimulazione p = RegoleDiPrima();
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.Affidare)).SetValue(p, affidare);
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.ParlareRipetuto)).SetValue(p, ripetuto);
            return p;
        }

        /// <summary>Isolato 1: il primo e' un militante tuo; gli altri con sostegno 50, 45, 40, ... verso di te.</summary>
        private static Partita ConUnMilitante(TipoRivale rivale = TipoRivale.AttivistaRivale, ParametriSimulazione par = null)
        {
            Partita p = VuotaCon(par ?? ConAffidare(), rivale);
            p.Quartiere.Isolati[0].PassaA(Io);
            Seguono(p, 1, Io, 1);
            IReadOnlyList<Abitante> abitanti = p.Quartiere.Isolati[1].Abitanti;
            for (int i = 1; i < abitanti.Count; i++) abitanti[i].Imposta(Grandezza.Sostegno, Io, 55 - 5 * i);
            return p;
        }

        private static int Militante(Partita p) => p.Quartiere.Isolati[1].Abitanti[0].Id;

        private static Azione Affida(Partita p, int isolato = 1) => new Azione(Io, TipoAzione.Affidare, Militante(p), isolato);

        [Test]
        public void Affidare_ParlaConITrePiuViciniASeguire()
        {
            Partita p = ConUnMilitante();
            Assert.That(p.CostoDi(Affida(p)), Is.EqualTo((p.Parametri.TempoAffidare, 0)));
            Assert.That(p.Esegui(Affida(p)).Fatta, Is.True);
            IReadOnlyList<Abitante> abitanti = p.Quartiere.Isolati[1].Abitanti;
            double[] prima = abitanti.Select(a => a.Sostegno(Io)).ToArray();
            Assert.That(p.ContoAffari(Io).Any(v => v.Tipo == TipoVoceAffari.Incarico && v.Crediti == -p.Parametri.CostoIncarico), Is.True);
            Partita senza = ConUnMilitante();
            senza.Fazione(Io).Tempo = p.Fazione(Io).Tempo;
            p.AvanzaScatto();
            senza.AvanzaScatto();

            FattoIncarico fatto = p.FattiIncarichi.Last();
            Assert.That(fatto.Tipo, Is.EqualTo(TipoFattoIncarico.HaParlato));
            int n = p.Parametri.PersoneIncarico;
            Assert.That(fatto.Ascoltati, Is.EqualTo(abitanti.Skip(1).Take(n).Select(a => a.Id)));
            Assert.That(fatto.Sostegno, Is.GreaterThan(0));
            for (int i = 1; i <= n; i++) Assert.That(abitanti[i].Sostegno(Io), Is.GreaterThan(prima[i]), $"ascoltato {i}");
            Assert.That(p.Cause.Di(abitanti[1].Id).Any(v => v.Causa == Causa.Incarico && v.IdOrigine == Militante(p)), Is.True);
            Assert.That(senza.Fazione(Io).Denaro - p.Fazione(Io).Denaro, Is.EqualTo(p.Parametri.CostoIncarico));
        }

        [Test]
        public void Affidare_SoloIlSuoIsolatoOUnoConfinante()
        {
            Partita p = ConUnMilitante();
            Assert.That(p.IsolatiDaAffidare(Militante(p)), Is.EqualTo(new[] { 0, 1, 2, 4 }));
            Assert.That(p.PuoFare(Affida(p, 8)), Is.EqualTo(MotivoRifiuto.IsolatoLontano));
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Affidare, p.Quartiere.Isolati[1].Abitanti[5].Id, 1)), Is.EqualTo(MotivoRifiuto.NonEUnMilitante));
        }

        [Test]
        public void Affidare_UnoAllInizio_DueETreConPiuIsolati()
        {
            Partita p = ConUnMilitante();
            ParametriSimulazione par = p.Parametri;
            Seguono(p, 2, Io, 1);
            Assert.That(p.IncarichiPossibili(Io), Is.EqualTo(1));
            Assert.That(p.Esegui(Affida(p)).Fatta, Is.True);
            Assert.That(p.PuoFare(Affida(p)), Is.EqualTo(MotivoRifiuto.GiaIncaricato));
            var secondo = new Azione(Io, TipoAzione.Affidare, p.Quartiere.Isolati[2].Abitanti[0].Id, 2);
            Assert.That(p.PuoFare(secondo), Is.EqualTo(MotivoRifiuto.TroppiIncarichi));
            int[] altri = { 1, 3, 4, 5, 6, 7 };
            for (int i = 0; i < par.IsolatiPerSecondoIncarico - 1; i++) p.Quartiere.Isolati[altri[i]].PassaA(Io);
            Assert.That(p.IncarichiPossibili(Io), Is.EqualTo(2));
            Assert.That(p.PuoFare(secondo), Is.EqualTo(MotivoRifiuto.Nessuno));
            for (int i = par.IsolatiPerSecondoIncarico - 1; i < par.IsolatiPerTerzoIncarico - 1; i++) p.Quartiere.Isolati[altri[i]].PassaA(Io);
            Assert.That(p.IncarichiPossibili(Io), Is.EqualTo(3));
        }

        [Test]
        public void Affidare_IlRivaleUnoAllaVolta_LaBandaNo()
        {
            Assert.That(ConUnMilitante(TipoRivale.BandaDelMercato).IncarichiPossibili(Lui), Is.EqualTo(0));
            Assert.That(ConUnMilitante(TipoRivale.AttivistaRivale).IncarichiPossibili(Lui), Is.EqualTo(1));
            Assert.That(ConUnMilitante(TipoRivale.Imprenditore).IncarichiPossibili(Lui), Is.EqualTo(1));
        }

        [Test]
        public void Affidare_RevocaGratis()
        {
            Partita p = ConUnMilitante();
            p.Esegui(Affida(p));
            var revoca = new Azione(Io, TipoAzione.RevocareIncarico, Militante(p));
            Assert.That(p.CostoDi(revoca), Is.EqualTo((0, 0)));
            Assert.That(p.Esegui(revoca).Fatta, Is.True);
            Assert.That(p.Incarichi, Is.Empty);
            Assert.That(p.FattiIncarichi.Last().Tipo, Is.EqualTo(TipoFattoIncarico.Revocato));
            Assert.That(p.PuoFare(revoca), Is.EqualTo(MotivoRifiuto.NessunIncarico));
        }

        [Test]
        public void Affidare_SenzaCreditiNonParla()
        {
            Partita p = ConUnMilitante();
            p.Esegui(Affida(p));
            p.Fazione(Io).Denaro = -1000; // le entrate della settimana non bastano
            double prima = p.Quartiere.Isolati[1].Abitanti[1].Sostegno(Io);
            p.AvanzaScatto();
            Assert.That(p.FattiIncarichi.Last().Tipo, Is.EqualTo(TipoFattoIncarico.SenzaCrediti));
            Assert.That(p.Incarichi, Has.Count.EqualTo(1));
            Assert.That(p.Quartiere.Isolati[1].Abitanti[1].Sostegno(Io), Is.LessThanOrEqualTo(prima));
        }

        [Test]
        public void Affidare_SmetteConIlSostegnoBasso()
        {
            Partita p = ConUnMilitante();
            p.Esegui(Affida(p));
            p.Quartiere.Isolati[1].Abitanti[0].Imposta(Grandezza.Sostegno, Io, p.Parametri.SostegnoMinimoIncarico - 5);
            p.AvanzaScatto();
            Assert.That(p.Incarichi, Is.Empty);
            Assert.That(p.FattiIncarichi.Last().Tipo, Is.EqualTo(TipoFattoIncarico.SostegnoBasso));
        }

        [Test]
        public void Affidare_DoveLaBandaHaUominiPrendePaura()
        {
            Partita p = ConUnMilitante(TipoRivale.BandaDelMercato);
            p.Esegui(Affida(p));
            p.Quartiere.Isolati[1].ImpostaUomini(Lui, 1);
            Abitante lui = p.Quartiere.Isolati[1].Abitanti[0];
            p.AvanzaScatto();
            Assert.That(p.Cause.Di(lui.Id).Any(v => v.Causa == Causa.Incarico && v.Grandezza == Grandezza.Paura
                                                     && v.Quantita > 0 && v.Fazione == Lui), Is.True);
        }

        [Test]
        public void Affidare_QuandoSeguonoTuttiSmette()
        {
            Partita p = ConUnMilitante();
            Seguono(p, 1, Io, p.Quartiere.Isolati[1].Abitanti.Count);
            p.Esegui(Affida(p));
            p.AvanzaScatto();
            Assert.That(p.FattiIncarichi.Last().Tipo, Is.EqualTo(TipoFattoIncarico.TuttiSeguono));
            Assert.That(p.Incarichi, Is.Empty);
        }

        [Test]
        public void Affidare_Spento_NonSiPuo()
        {
            ParametriSimulazione par = ConAffidare(affidare: false);
            Partita p = ConUnMilitante(par: par);
            Assert.That(p.PuoFare(Affida(p)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
            Assert.That(p.IncarichiPossibili(Io), Is.EqualTo(0));
        }

        [Test]
        public void Affidare_LAnteprimaCopiaGliIncarichi()
        {
            Partita p = ConUnMilitante();
            p.Esegui(Affida(p));
            var costruttore = typeof(Partita).GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(Partita), typeof(IRng) }, null);
            var copia = (Partita)costruttore.Invoke(new object[] { p, new Rng(1) });
            Assert.That(copia.Incarichi.Select(i => (i.Militante, i.Isolato)), Is.EqualTo(p.Incarichi.Select(i => (i.Militante, i.Isolato))));
            copia.Esegui(new Azione(Io, TipoAzione.RevocareIncarico, Militante(p)));
            Assert.That(p.Incarichi, Has.Count.EqualTo(1));
        }

        [Test]
        public void ParlareRipetuto_Variante_TreQuartiEntroDueSettimane()
        {
            foreach (bool variante in new[] { false, true })
            {
                Partita p = ConUnMilitante(par: ConAffidare(variante));
                Abitante a = p.Quartiere.Isolati[1].Abitanti[5];
                p.Esegui(Azione.Parlare(Io, a.Id));
                p.AvanzaScatto();
                double prima = a.Sostegno(Io);
                p.Esegui(Azione.Parlare(Io, a.Id));
                double secondo = a.Sostegno(Io) - prima;
                Partita q = ConUnMilitante(par: ConAffidare(variante));
                Abitante b = q.Quartiere.Isolati[1].Abitanti[5];
                q.AvanzaScatto();
                double primaB = b.Sostegno(Io);
                q.Esegui(Azione.Parlare(Io, b.Id));
                double primo = b.Sostegno(Io) - primaB;
                Assert.That(secondo, Is.EqualTo(primo * (variante ? p.Parametri.QuotaParlareRipetuto : 1)).Within(1e-6), $"variante {variante}");
            }
        }
    }
}
