using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Ritocchi al rivale vivo (T58): il covo della banda rivale si apre.</summary>
    public class RitocchiRivaleTests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        /// <summary>La banda tiene l'8 con 3 uomini e crediti; il rivale non agisce da solo.</summary>
        private static Partita BandaConCrediti(ParametriSimulazione par)
        {
            Partita p = VuotaCon(par);
            p.Comportamento = null;
            I(p, 8).PassaA(Lui);
            I(p, 8).ImpostaUomini(Lui, 3);
            Temono(p, 8, Lui, PerIsolato, 80);
            p.Fazione(Lui).Denaro = 500;
            p.Fazione(Lui).Tempo = 10;
            return p;
        }

        private static void Avanza(Partita p, int volte)
        {
            for (int i = 0; i < volte; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
                p.Fazione(Lui).Tempo = 10;
            }
        }

        [Test]
        public void CovoDellaBandaRivale_SiPagaESiApre()
        {
            Partita p = BandaConCrediti(new ParametriSimulazione());
            Assert.That(p.Esegui(Azione.Costruisci(Lui, TipoAzione.Covo, 8)).Fatta, Is.True);
            Avanza(p, p.Parametri.SettimaneCovo + 1);
            Edificio covo = I(p, 8).Edificio(TipoEdificio.Covo);
            Assert.That(covo.Pronto(p.SettimanaInCorso), Is.True);
            Assert.That(covo.Aperto(p.SettimanaInCorso), Is.True, "il covo che si e' costruita la banda si apre (V117)");
            Assert.That(covo.PagatoPer, Is.EqualTo(p.SettimanaInCorso));
        }

        /// <summary>Il covo aperto fa quello che fa il tuo: paura nei confinanti (anche nel conto), 3 uomini in piu', sospetto, e in tregua continua.</summary>
        [Test]
        public void CovoDellaBandaRivale_Aperto_PauraUominiSospettoETregua()
        {
            Partita p = BandaConCrediti(new ParametriSimulazione());
            I(p, 5).PassaA(Io);
            p.Esegui(Azione.Costruisci(Lui, TipoAzione.Covo, 8));
            Avanza(p, p.Parametri.SettimaneCovo + 1);
            Assert.That(p.Aperto(I(p, 8), TipoEdificio.Covo), Is.True);

            RigaPaura riga = p.ContoDellaPaura(5, Lui).Righe.SingleOrDefault(r => r.Voce == VocePaura.Covo);
            Assert.That(riga, Is.Not.Null, "il conto della paura dell'isolato 5 conta il covo accanto");
            Assert.That(riga.Quanto, Is.EqualTo(p.Parametri.PauraCovo));
            I(p, 5).PassaA(Io);
            Assert.That(p.EffettiCheContinuano().Any(e => e.Tipo == TipoEffettoAutomatico.CovoFaPaura && e.Di == Lui
                && e.Isolato == 8 && e.Verso == 5), Is.True, "la finestra Tratta lo elenca tra quello che continua in tregua");

            var senza = BandaConCrediti(new ParametriSimulazione());
            Assert.That(p.LimiteUomini(Lui) - senza.LimiteUomini(Lui), Is.EqualTo(p.Parametri.UominiInPiuConCovo));

            Partita chiuso = BandaConCrediti(new ParametriSimulazione { CovoDellaBandaRivale = false });
            I(chiuso, 5).PassaA(Io);
            chiuso.Esegui(Azione.Costruisci(Lui, TipoAzione.Covo, 8));
            Avanza(chiuso, chiuso.Parametri.SettimaneCovo + 2);
            Avanza(p, 1);
            Assert.That(p.Fazione(Lui).Sospetto, Is.GreaterThan(chiuso.Fazione(Lui).Sospetto), "il covo aperto porta sospetto");

        }

        /// <summary>Gli altri edifici nei suoi isolati restano chiusi (V95), anche un covo tuo che lei ha preso.</summary>
        [Test]
        public void IsolatiDellaBanda_GliAltriEdificiRestanoChiusi()
        {
            Partita p = BandaConCrediti(new ParametriSimulazione());
            I(p, 5).PassaA(Io);
            I(p, 5).ImpostaUomini(Io, 3);
            p.Fazione(Io).Denaro = 500;
            p.Fazione(Io).Tempo = 10;
            Assert.That(p.Esegui(Azione.Costruisci(Io, TipoAzione.Covo, 5)).Fatta, Is.True);
            I(p, 5).ImpostaUomini(Io, 0);
            I(p, 5).PassaA(Lui);
            I(p, 5).ImpostaUomini(Lui, 2);
            Temono(p, 5, Lui, PerIsolato, 80);
            Avanza(p, p.Parametri.SettimaneCovo + 1);
            Edificio tuo = I(p, 5).Edificio(TipoEdificio.Covo);
            Assert.That(tuo.Pronto(p.SettimanaInCorso), Is.True);
            Assert.That(tuo.Aperto(p.SettimanaInCorso), Is.False);
            Assert.That(p.Pagamenti(Lui, int.MaxValue, p.SettimanaInCorso).Single(x => x.Edificio == tuo.Id).Motivo,
                Is.EqualTo(MotivoChiuso.BandaRivale));
        }

        [Test]
        public void RegolaSpenta_IlSuoCovoRestaChiuso()
        {
            Partita p = BandaConCrediti(new ParametriSimulazione { CovoDellaBandaRivale = false });
            p.Esegui(Azione.Costruisci(Lui, TipoAzione.Covo, 8));
            Avanza(p, p.Parametri.SettimaneCovo + 1);
            Assert.That(p.Aperto(I(p, 8), TipoEdificio.Covo), Is.False);
        }

        /// <summary>Le impronte di oggi (commit f659be0, tutto acceso), 30 semi per copione e rivale.</summary>
        private static readonly System.Collections.Generic.Dictionary<string, string> ImpronteDiOggi = new()
        {
            { "AttivistaFermento/BandaDelMercato", "e660ac37a41a2561" },
            { "AttivistaFermento/AttivistaRivale", "96936d98031607bb" },
            { "AttivistaFermento/Imprenditore", "8e5b1efba78d2b0d" },
            { "BandaFermento/BandaDelMercato", "d8e94605c7708e70" },
            { "BandaFermento/AttivistaRivale", "49c4f1540ae949b1" },
            { "BandaFermento/Imprenditore", "9aaa6b3e6c947913" },
            { "Imprenditore/BandaDelMercato", "a981ddf3f2fbfc12" },
            { "Imprenditore/AttivistaRivale", "54205d454370f7ec" },
            { "Imprenditore/Imprenditore", "40a565c2bfbc1aa9" },
            { "AttivistaImprenditore/BandaDelMercato", "47b6aaad2fb90ac4" },
            { "AttivistaImprenditore/AttivistaRivale", "d3a0a73d5d57a4ba" },
            { "AttivistaImprenditore/Imprenditore", "b5d1e44e0c4ecdbf" },
        };

        [Test]
        public void RegolaSpenta_PartiteIdenticheAOggi()
        {
            var spenta = new ParametriSimulazione { CovoDellaBandaRivale = false };
            foreach (string nome in Prova.NovitaDeiQuartieri) typeof(ParametriSimulazione).GetProperty(nome).SetValue(spenta, false); // T60
            foreach (Copione c in new[] { Copione.AttivistaFermento, Copione.BandaFermento, Copione.Imprenditore, Copione.AttivistaImprenditore })
                foreach (TipoRivale r in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore })
                    Assert.That(ImprontaDiOggiTests.Impronta(c, r, spenta), Is.EqualTo(ImpronteDiOggi[$"{c}/{r}"]), $"{c}/{r}");
        }
    }
}
