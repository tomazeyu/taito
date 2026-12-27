using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// T50, polizia chiara: un posto ripulito resta protetto per un po' (denuncia, scoperta, pagare di piu'), non se la
    /// corruzione finisce da sola; con la regola spenta le partite sono quelle di prima. E il conto della paura.
    /// </summary>
    public class PoliziaChiaraTests
    {
        private static Partita ConPolizia(ParametriSimulazione par)
        {
            Partita p = VuotaCon(par, TipoRivale.BandaDelMercato, 52);
            p.Comportamento = null;
            p.Fazione(Io).Denaro = 1000;
            p.Fazione(Io).Tempo = 20;
            p.Quartiere.Isolati[4].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 4, Io, PerIsolato);
            foreach (Abitante a in p.Quartiere.Isolati[4].Abitanti) a.Incontra(Io);
            Assert.That(p.Esegui(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 4)).Fatta, Is.True);
            Avanza(p, 1);
            Assert.That(p.Aperto(p.Quartiere.Isolati[4], TipoEdificio.Polizia), Is.True);
            return p;
        }

        private static ParametriSimulazione Par(double scoperta = 0, bool protetta = true) =>
            new ParametriSimulazione { SettimanePolizia = 1, ProbabilitaCorruzioneScoperta = scoperta, PoliziaProtettaDopoLaPulizia = protetta };

        /// <summary>La banda prova a corrompere, con uomini, tempo e crediti: l'esito del nucleo.</summary>
        private static EsitoAzione LaBandaCorrompe(Partita p)
        {
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Tempo = 10;
            p.Fazione(Lui).Denaro = 500;
            return p.Esegui(Azione.Corrompere(Lui));
        }

        /// <summary>La banda corrompe e, due settimane dopo, arriva il poliziotto: la scelta data.</summary>
        private static Partita PoliziottoEScelta(SceltaEvento scelta, bool protetta = true)
        {
            Partita p = ConPolizia(Par(protetta: protetta));
            Assert.That(LaBandaCorrompe(p).Fatta, Is.True);
            p.AvanzaScatto();
            p.AvanzaScatto();
            Assert.That(p.EventoInAttesa?.Tipo, Is.EqualTo(TipoEvento.PoliziottoChiudeUnOcchio));
            Assert.That(p.EventoInAttesa.Scelte, Has.Member(scelta));
            Assert.That(p.Scegli(scelta).Fatta, Is.True);
            Assert.That(p.PoliziaCorrottaDa, Is.Null);
            return p;
        }

        [Test]
        public void Denuncia_ProtettoOttoSettimane_LaBandaNonRicorrompeLaStessaSettimana()
        {
            Partita p = PoliziottoEScelta(SceltaEvento.DenunciareIlPoliziotto);
            int fino = p.SettimanaInCorso + 8 - 1;
            Assert.That(p.PoliziaProtettaFinoA, Is.EqualTo(fino));

            EsitoAzione rifiuto = LaBandaCorrompe(p);
            Assert.That(rifiuto.Fatta, Is.False);
            Assert.That(rifiuto.Motivo, Is.EqualTo(MotivoRifiuto.PoliziaProtetta));
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 2);
            Assert.That(p.PuoFare(Azione.Corrompere(Io)), Is.EqualTo(MotivoRifiuto.PoliziaProtetta), "vale anche per te");

            while (p.SettimanaInCorso <= fino) Avanza(p, 1);
            Assert.That(p.PoliziaProtettaFinoA, Is.EqualTo(0));
            // La banda puo' essere fuori scena (la denuncia le alza il sospetto): si prova con te.
            p.Fazione(Io).Tempo = 20;
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 2);
            Assert.That(p.PuoFare(Azione.Corrompere(Io)), Is.EqualTo(MotivoRifiuto.Nessuno), "dalla settimana dopo si puo' di nuovo");
        }

        [Test]
        public void PagareDiPiu_ProtettoQuattroSettimane()
        {
            Partita p = PoliziottoEScelta(SceltaEvento.PagareDiPiu);
            int fino = p.SettimanaInCorso + 4 - 1;
            Assert.That(p.PoliziaProtettaFinoA, Is.EqualTo(fino));
            Assert.That(LaBandaCorrompe(p).Motivo, Is.EqualTo(MotivoRifiuto.PoliziaProtetta));
            while (p.SettimanaInCorso <= fino) Avanza(p, 1);
            Assert.That(LaBandaCorrompe(p).Fatta, Is.True);
        }

        [Test]
        public void Scoperta_ProtettoOttoSettimaneDallaSettimanaDopo()
        {
            Partita p = ConPolizia(Par(scoperta: 1));
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 2);
            Assert.That(p.Esegui(Azione.Corrompere(Io)).Fatta, Is.True);
            int scoperta = p.SettimanaInCorso;
            p.AvanzaScatto();
            Assert.That(p.PoliziaCorrottaDa, Is.Null);
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.CorruzioneScoperta), Is.True);
            Assert.That(p.PoliziaProtettaFinoA, Is.EqualTo(scoperta + 8));
            Assert.That(LaBandaCorrompe(p).Motivo, Is.EqualTo(MotivoRifiuto.PoliziaProtetta));
        }

        [Test]
        public void FineNaturale_NessunaProtezione()
        {
            Partita p = ConPolizia(Par());
            Assert.That(LaBandaCorrompe(p).Fatta, Is.True);
            for (int i = 0; i < 12 && p.PoliziaCorrottaDa.HasValue; i++)
            {
                while (p.EventoInAttesa != null) p.Scegli(Gratuita(p.EventoInAttesa));
                p.AvanzaScatto();
            }

            Assert.That(p.PoliziaCorrottaDa, Is.Null);
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.CorruzioneFinita), Is.True);
            Assert.That(p.PoliziaProtettaFinoA, Is.EqualTo(0));
            while (p.EventoInAttesa != null) p.Scegli(Gratuita(p.EventoInAttesa));
            Assert.That(LaBandaCorrompe(p).Fatta, Is.True, "subito di nuovo");
        }

        [Test]
        public void RegolaSpenta_DenunciaSenzaProtezione()
        {
            Partita p = PoliziottoEScelta(SceltaEvento.DenunciareIlPoliziotto, protetta: false);
            Assert.That(p.PoliziaProtettaFinoA, Is.EqualTo(0));
            Assert.That(LaBandaCorrompe(p).Fatta, Is.True, "come prima: la stessa settimana");
        }

        /// <summary>Le impronte di prima di T50, con le regole di oggi (30 semi per copione e rivale).</summary>
        private static readonly Dictionary<string, string> ImpronteDiPrima = new()
        {
            { "AttivistaFermento/BandaDelMercato", "ad820824ef714e0f" },
            { "AttivistaFermento/AttivistaRivale", "7454c21c28a81ad8" },
            { "BandaFermento/BandaDelMercato", "10dc0d4f4eb4f97c" },
            { "BandaFermento/AttivistaRivale", "757d1504180a6933" },
            { "Imprenditore/BandaDelMercato", "65b17a493f097e7f" },
            { "Imprenditore/AttivistaRivale", "e83d05d0d39c4a83" },
            { "AttivistaImprenditore/BandaDelMercato", "a6bbd5616c7e83ae" },
            { "AttivistaImprenditore/AttivistaRivale", "92115c27368ce10c" },
        };

        [Test]
        public void RegolaSpenta_PartiteIdenticheAPrima()
        {
            var spenta = new ParametriSimulazione { PoliziaProtettaDopoLaPulizia = false };
            foreach (string nome in Prova.NovitaDelRivaleVivo) // venute dopo T50
                typeof(ParametriSimulazione).GetProperty(nome).SetValue(spenta, false);
            foreach (Copione c in new[] { Copione.AttivistaFermento, Copione.BandaFermento, Copione.Imprenditore, Copione.AttivistaImprenditore })
                foreach (TipoRivale r in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                    Assert.That(ImprontaDiOggiTests.Impronta(c, r, spenta), Is.EqualTo(ImpronteDiPrima[$"{c}/{r}"]), $"{c}/{r}");
        }

        [Test]
        public void Copia_PortaConSeLaProtezione()
        {
            Partita p = PoliziottoEScelta(SceltaEvento.DenunciareIlPoliziotto);
            // La copia dell'anteprima (costruttore privato): stessa protezione.
            var costruttore = typeof(Partita).GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(Partita), typeof(IRng) }, null);
            var copia = (Partita)costruttore.Invoke(new object[] { p, new Rng(1) });
            Assert.That(copia.PoliziaProtettaFinoA, Is.EqualTo(p.PoliziaProtettaFinoA));
            copia.Quartiere.Isolati[4].ImpostaUomini(Lui, 2);
            copia.Fazione(Lui).Tempo = 10;
            copia.Fazione(Lui).Denaro = 500;
            Assert.That(copia.PuoFare(Azione.Corrompere(Lui)), Is.EqualTo(MotivoRifiuto.PoliziaProtetta));
        }

        // ------------------------------------------------------------------ il conto della paura

        /// <summary>Il conto di ogni isolato e' quello che lo scatto fa davvero, quando non ci sono altre cause.</summary>
        [Test]
        public void ContoDellaPaura_ComeLoScatto_ConUominiEPolizia()
        {
            Partita p = ConPolizia(Par());
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 9);
            p.Quartiere.Isolati[2].ImpostaUomini(Lui, 3);
            Temono(p, 4, Lui, PerIsolato, 40);
            Temono(p, 2, Lui, PerIsolato, 97);
            Temono(p, 6, Lui, PerIsolato, 1);

            var conti = p.Quartiere.Isolati.Select(i => p.ContoDellaPaura(i.Id, Lui)).ToList();
            var prima = p.Quartiere.Isolati.Select(i => i.Abitanti.Average(a => a.Paura(Lui))).ToList();
            ContoPaura qui = conti[4];
            Assert.That(qui.Righe.Select(r => r.Voce), Is.EqualTo(new[] { VocePaura.Uomini, VocePaura.Polizia }));
            Assert.That(qui.Righe[0].Quanti, Is.EqualTo(9));
            Assert.That(qui.Righe[1].Quanto, Is.EqualTo(-2));
            Assert.That(conti[6].Righe.Single().Voce, Is.EqualTo(VocePaura.NessunUomo));

            p.AvanzaScatto();
            foreach (Isolato i in p.Quartiere.Isolati)
            {
                double dopo = i.Abitanti.Average(a => a.Paura(Lui));
                Assert.That(dopo - prima[i.Id], Is.EqualTo(conti[i.Id].Totale).Within(1e-6), $"isolato {i.Id}");
            }

            Assert.That(conti[2].Totale, Is.LessThan(conti[2].Righe.Sum(r => r.Quanto)), "a 97 non va sopra 100");
            Assert.That(conti[6].Totale, Is.GreaterThan(conti[6].Righe.Sum(r => r.Quanto)), "a 1 non va sotto 0");
        }

        [Test]
        public void ContoDellaPaura_PoliziaCorrottaDallaBanda_NonFrenaLaSuaPaura()
        {
            Partita p = ConPolizia(Par());
            Assert.That(LaBandaCorrompe(p).Fatta, Is.True);
            Assert.That(p.ContoDellaPaura(4, Lui).Righe.Select(r => r.Voce), Has.No.Member(VocePaura.Polizia));
            Assert.That(p.ContoDellaPaura(4, Io).Righe.Select(r => r.Voce), Has.Member(VocePaura.Polizia));
        }
    }
}
