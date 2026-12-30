using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>T73, il rivale che reagisce (V238-V242): un test per regola, e gli interruttori.</summary>
    public class ReazioneMisurataTests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static List<AzioneFatta> Fatte(Partita p) => p.Azioni.Where(a => a.Azione.Chi == Lui && a.Fatta).ToList();

        private static bool Verso(Partita p, AzioneFatta a, int isolato)
        {
            switch (a.Azione.Tipo)
            {
                case TipoAzione.Parlare:
                case TipoAzione.Aiutare:
                case TipoAzione.Intimidire:
                case TipoAzione.PunizioneEsemplare:
                case TipoAzione.Assumere:
                case TipoAzione.ChiedereAUnMilitante:
                    return p.Quartiere.Abitanti[a.Azione.Bersaglio].Isolato == isolato;
                default: return a.Azione.Bersaglio == isolato;
            }
        }

        /// <summary>
        /// Tieni 0, 1, 3, 4 e 7 (il 7 confina con l'8): tutti gli isolati con 10 persone su 10, tranne "debole" che ne ha 6. Il
        /// rivale tiene l'8 con "suoi" seguaci (o, la banda, spaventati).
        /// </summary>
        private static Partita Cinque(TipoRivale rivale, int debole, int suoi = 10, ParametriSimulazione par = null)
        {
            Partita p = VuotaCon(par ?? new ParametriSimulazione(), rivale);
            p.Comportamento = null;
            foreach (int b in new[] { 0, 1, 3, 4, 7 })
            {
                I(p, b).PassaA(Io);
                Seguono(p, b, Io, b == debole ? 6 : 10);
                foreach (Abitante a in I(p, b).Abitanti)
                {
                    a.Incontra(Io);
                    a.Incontra(Lui);
                }
            }

            I(p, 8).PassaA(Lui);
            foreach (Abitante a in I(p, 8).Abitanti) a.Incontra(Lui);
            if (rivale == TipoRivale.BandaDelMercato)
            {
                I(p, 8).ImpostaUomini(Lui, 1);
                Temono(p, 8, Lui, suoi);
            }
            else Seguono(p, 8, Lui, suoi);

            p.Fazione(Lui).Denaro = 300;
            return p;
        }

        private static int Quanti(Partita p, TipoFattoSituazione tipo, int isolato) =>
            p.FattiSituazioni.Count(f => f.Tipo == tipo && f.Isolato == isolato);

        /// <summary>V240: colpisce il tuo isolato vicino a lui, non quello con il numero piu' basso.</summary>
        [TestCase(TipoRivale.AttivistaRivale)]
        [TestCase(TipoRivale.Imprenditore)]
        [TestCase(TipoRivale.BandaDelMercato)]
        public void ColpisceDoveGliMancaMenoGente_NonIlPrimoNumero(TipoRivale rivale)
        {
            Partita p = Cinque(rivale, debole: 7);
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.IsolatoDellaReazione, Is.EqualTo(7));
            Assert.That(Quanti(p, TipoFattoSituazione.ReazioneForte, 7), Is.EqualTo(1));
            Assert.That(p.Voci.Any(v => v.Isolato == 7), Is.True, "una voce");

            Partita pari = Cinque(rivale, debole: -1); // tutti pieni, come nella partita del 30/12
            new ComportamentoRivale().Agisci(pari);
            Assert.That(pari.IsolatoDellaReazione, Is.EqualTo(7), "a parita' quello che confina con lui, non lo 0");
        }

        /// <summary>V241: tre settimane senza che nessuno ti lasci, e cambia; per sei settimane li' non ci torna.</summary>
        [Test]
        public void SeNonConvinceNessuno_DopoTreSettimaneCambia()
        {
            Partita p = Cinque(TipoRivale.AttivistaRivale, debole: -1);
            var rivale = new ComportamentoRivale();
            void Settimana()
            {
                foreach (int b in new[] { 0, 1, 3, 4, 7 }) Seguono(p, b, Io, 10);
                Seguono(p, 8, Lui, 10);
                p.Fazione(Lui).Tempo = 10;
                rivale.Agisci(p);
            }

            Settimana();
            Assert.That(p.IsolatoDellaReazione, Is.EqualTo(7));
            for (int i = 0; i < 2; i++)
            {
                Avanza(p, 1);
                Settimana();
                Assert.That(p.IsolatoDellaReazione, Is.EqualTo(7), $"dopo {i + 1}");
            }

            Avanza(p, 1);
            Settimana();
            Assert.That(p.IsolatoDellaReazione, Is.Not.EqualTo(7));
            Assert.That(Quanti(p, TipoFattoSituazione.ReazioneLasciata, 7), Is.EqualTo(1));
        }

        /// <summary>V239: con un suo isolato in pericolo comincia da li'.</summary>
        [Test]
        public void Attivista_DifendePrimaIlSuoIsolatoInPericolo()
        {
            Partita p = Cinque(TipoRivale.AttivistaRivale, debole: 7, suoi: 5);
            I(p, 8).Abitanti[9].Imposta(Grandezza.Sostegno, Io, 80); // ci sei anche tu
            new ComportamentoRivale().Agisci(p);

            Assert.That(p.IsolatoCheDifende, Is.EqualTo(8));
            Assert.That(Quanti(p, TipoFattoSituazione.TornaADifendere, 8), Is.EqualTo(1));
            Assert.That(Verso(p, Fatte(p)[0], 8), Is.True, "la prima mossa e' in casa sua");
            Assert.That(Fatte(p).Count(a => Verso(p, a, 8)), Is.GreaterThanOrEqualTo(3));
        }

        /// <summary>V238: i cantieri vengono prima del tuo isolato, e i crediti si spendono.</summary>
        [Test]
        public void Attivista_CostruiscePrimaDiColpire()
        {
            Partita p = Cinque(TipoRivale.AttivistaRivale, debole: 7);
            new ComportamentoRivale().Agisci(p);
            List<AzioneFatta> fatte = Fatte(p);
            int cantiere = fatte.FindIndex(a => a.Azione.Tipo == TipoAzione.ParcoConIVicini || Partita.Costruisce(a.Azione.Tipo));
            int colpo = fatte.FindIndex(a => Verso(p, a, 7));
            Assert.That(cantiere, Is.GreaterThanOrEqualTo(0));
            Assert.That(colpo, Is.GreaterThan(cantiere));
            Assert.That(p.Fazione(Lui).Denaro, Is.LessThan(300));
        }

        /// <summary>V238: l'imprenditore non mette tutto il tempo nel tuo isolato.</summary>
        [Test]
        public void Imprenditore_LasciaTempoAlResto()
        {
            Partita p = Cinque(TipoRivale.Imprenditore, debole: 7);
            p.Fazione(Lui).Tempo = 10;
            new ComportamentoRivale().Agisci(p);
            Assert.That(Fatte(p).Any(a => Verso(p, a, 7)), Is.True);
            int nelTuo = Fatte(p).Where(a => a.Perche == PercheMossa.Reazione).Sum(a => p.CostoDi(a.Azione).Tempo);
            Assert.That(nelTuo, Is.InRange(1, 8), "al massimo l'80% di 10");
        }

        /// <summary>V242: la banda con un isolato in pericolo ci richiama gli uomini e non va nel tuo.</summary>
        [Test]
        public void Banda_RichiamaGliUominiNelSuoIsolatoInPericolo()
        {
            Partita p = Cinque(TipoRivale.BandaDelMercato, debole: 7, suoi: 5);
            p.Fazione(Lui).UominiNonAssegnati = 3;
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.IsolatoCheDifende, Is.EqualTo(8));
            Assert.That(Fatte(p).Any(a => a.Perche == PercheMossa.Reazione && a.Azione.Tipo == TipoAzione.Presidiare && a.Azione.Bersaglio == 8), Is.True);
            // La risposta a un isolato appena preso (V53) e' un'altra regola: qui conta solo la reazione.
            Assert.That(Fatte(p).Any(a => a.Perche == PercheMossa.Reazione && Verso(p, a, 7)), Is.False);
        }

        /// <summary>V242: la banda non punisce se il sospetto la manderebbe a nascondersi.</summary>
        [TestCase(0, true)]
        [TestCase(40, false)]
        public void Banda_PunisceSoloSeIlSospettoLoPermette(double sospetto, bool punisce)
        {
            Partita p = Cinque(TipoRivale.BandaDelMercato, debole: 7);
            p.Fazione(Lui).UominiNonAssegnati = 3;
            p.Fazione(Lui).Sospetto = sospetto;
            new ComportamentoRivale().Agisci(p);
            Assert.That(Fatte(p).Any(a => a.Perche == PercheMossa.Reazione && a.Azione.Tipo == TipoAzione.PunizioneEsemplare), Is.EqualTo(punisce));
        }

        /// <summary>L'interruttore di un rivale: spento, il bersaglio e' quello di V139.</summary>
        [Test]
        public void Spenta_TornaLaReazioneDiPrima()
        {
            var par = new ParametriSimulazione
            {
                ReazioneMisurataAttivista = false, ReazioneMisurataImprenditore = false, ReazioneMisurataBanda = false
            };
            foreach (TipoRivale rivale in new[] { TipoRivale.AttivistaRivale, TipoRivale.Imprenditore, TipoRivale.BandaDelMercato })
            {
                Partita p = Cinque(rivale, debole: -1, par: par);
                new ComportamentoRivale().Agisci(p);
                Assert.That(p.IsolatoDellaReazione, Is.EqualTo(0), rivale.ToString());
                Assert.That(p.IsolatoCheDifende, Is.Null);
            }
        }
    }
}