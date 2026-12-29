using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Quartieri diversi, parte 2 (T62): i tipi di quartiere, i loro valori e le loro regole.</summary>
    public class QuartieriTipiTests
    {
        private static readonly TipoQuartiere[] Sei =
        {
            TipoQuartiere.Misto, TipoQuartiere.Povero, TipoQuartiere.Benestante, TipoQuartiere.MoltoUnito, TipoQuartiere.Diviso, TipoQuartiere.InCrisi
        };

        private static Partita Nuova(int seme, TipoQuartiere tipo, ParametriSimulazione par = null, TipoRivale rivale = TipoRivale.AttivistaRivale) =>
            new Partita(new ImpostazioniPartita(seme, rivale, quartiere: tipo), par);

        /// <summary>Le regole di prima, con le regole dei quartieri accese (o no).</summary>
        private static ParametriSimulazione ConRegole(bool regole = true)
        {
            ParametriSimulazione p = RegoleDiPrima();
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.RegoleDeiQuartieri)).SetValue(p, regole);
            return p;
        }

        /// <summary>Una partita costruita a mano (come <see cref="Prova.VuotaCon"/>) nel quartiere dato.</summary>
        private static Partita VuotaNel(TipoQuartiere tipo, ParametriSimulazione par, TipoRivale rivale = TipoRivale.AttivistaRivale,
            params (int, int)[] legami)
        {
            Partita p = VuotaCon(par, rivale, legami: legami);
            return new Partita(new ImpostazioniPartita(1, rivale, quartiere: tipo), par, p.Quartiere, p.Fazioni.ToArray());
        }

        private static IEnumerable<(int, int)> Legami(Partita p)
        {
            for (int a = 0; a < p.Quartiere.Abitanti.Count; a++)
                foreach (int b in p.Quartiere.Rete.Conoscenti(a))
                    if (b > a) yield return (a, b);
        }

        private static bool TraIsolati(Partita p, (int A, int B) l) => p.Quartiere.Abitanti[l.A].Isolato != p.Quartiere.Abitanti[l.B].Isolato;

        [Test]
        public void StessoSeme_StessaMappaStessePersoneStessaRete()
        {
            foreach (int seme in new[] { 1, 7, 42 })
            {
                Partita misto = Nuova(seme, TipoQuartiere.Misto);
                foreach (TipoQuartiere tipo in Sei)
                {
                    Partita q = Nuova(seme, tipo);
                    Assert.That(q.TipoDiQuartiere, Is.EqualTo(tipo));
                    Assert.That(q.Quartiere.Isolati.Select(b => b.Abitanti.Count), Is.EqualTo(misto.Quartiere.Isolati.Select(b => b.Abitanti.Count)), $"{tipo}");
                    Assert.That(q.Quartiere.Abitanti.Select(a => (a.Socievolezza, a.Testardaggine, a.Prudenza, a.Carattere)),
                        Is.EqualTo(misto.Quartiere.Abitanti.Select(a => (a.Socievolezza, a.Testardaggine, a.Prudenza, a.Carattere))), $"{tipo}");
                    Assert.That(q.Quartiere.Abitanti.Select(a => a.Sostegno(Io)), Is.EqualTo(misto.Quartiere.Abitanti.Select(a => a.Sostegno(Io))), $"{tipo}");
                    Assert.That(q.Rivale, Is.EqualTo(misto.Rivale));
                    if (tipo == TipoQuartiere.Diviso)
                        Assert.That(Legami(q).Where(l => !TraIsolati(q, l)), Is.EqualTo(Legami(misto).Where(l => !TraIsolati(misto, l))));
                    else
                        Assert.That(Legami(q), Is.EqualTo(Legami(misto)), $"{tipo}");

                    (int cMin, int cMax, int rMin, int rMax) = Partita.Estremi(q.Parametri, tipo);
                    foreach (Isolato b in q.Quartiere.Isolati)
                    {
                        Assert.That(b.Coesione, Is.InRange(cMin, cMax), $"{tipo} coesione");
                        Assert.That(b.RicchezzaSenzaPizzo > 0 ? b.RicchezzaSenzaPizzo : b.Ricchezza, Is.InRange(rMin, rMax + q.Parametri.CaloRicchezzaPizzo), $"{tipo} ricchezza");
                    }
                }
            }
        }

        [Test]
        public void Estremi_QuelliDelTesto()
        {
            var p = new ParametriSimulazione();
            Assert.That(Partita.Estremi(p, TipoQuartiere.Misto), Is.EqualTo((20, 80, 20, 80)));
            Assert.That(Partita.Estremi(p, TipoQuartiere.Povero), Is.EqualTo((20, 80, 10, 45)));
            Assert.That(Partita.Estremi(p, TipoQuartiere.Benestante), Is.EqualTo((20, 60, 55, 90)));
            Assert.That(Partita.Estremi(p, TipoQuartiere.MoltoUnito), Is.EqualTo((40, 70, 20, 80)));
            Assert.That(Partita.Estremi(p, TipoQuartiere.Diviso), Is.EqualTo((20, 50, 20, 80)));
            Assert.That(Partita.Estremi(p, TipoQuartiere.InCrisi), Is.EqualTo((20, 80, 20, 50)));
        }

        [Test]
        public void ACaso_LoDecideIlSeme()
        {
            var visti = new HashSet<TipoQuartiere>();
            for (int seme = 0; seme < 60; seme++)
            {
                Partita a = Nuova(seme, TipoQuartiere.ACaso);
                Assert.That(a.TipoDiQuartiere, Is.Not.EqualTo(TipoQuartiere.ACaso));
                Assert.That(Nuova(seme, TipoQuartiere.ACaso).TipoDiQuartiere, Is.EqualTo(a.TipoDiQuartiere));
                Partita scelto = Nuova(seme, a.TipoDiQuartiere);
                Assert.That(a.Quartiere.Isolati.Select(b => (b.Coesione, b.Ricchezza)), Is.EqualTo(scelto.Quartiere.Isolati.Select(b => (b.Coesione, b.Ricchezza))));
                visti.Add(a.TipoDiQuartiere);
            }

            Assert.That(visti, Has.Count.EqualTo(6));
        }

        [Test]
        public void Diviso_MetaDelleConoscenzeTraIsolatiTolte()
        {
            foreach (int seme in new[] { 3, 11 })
            {
                Partita misto = Nuova(seme, TipoQuartiere.Misto), diviso = Nuova(seme, TipoQuartiere.Diviso);
                int prima = Legami(misto).Count(l => TraIsolati(misto, l)), dopo = Legami(diviso).Count(l => TraIsolati(diviso, l));
                Assert.That(prima, Is.GreaterThan(4));
                Assert.That(dopo, Is.EqualTo(prima - (int)System.Math.Round(prima * 0.5, System.MidpointRounding.AwayFromZero)));
                Assert.That(Legami(diviso).All(l => misto.Quartiere.Rete.SiConoscono(l.Item1, l.Item2)));
            }
        }

        [Test]
        public void InCrisi_MacerieInUnIsolatoEUnNegozioChiuso()
        {
            for (int seme = 0; seme < 10; seme++)
            {
                Partita p = Nuova(seme, TipoQuartiere.InCrisi);
                var conMacerie = p.Quartiere.Isolati.Where(b => b.CaselleConMacerie > 0).ToList();
                Assert.That(conMacerie, Has.Count.EqualTo(1), $"seme {seme}");
                Assert.That(conMacerie[0].Id, Is.InRange(1, 7));
                Assert.That(conMacerie[0].CaselleConMacerie, Is.EqualTo(2));
                Assert.That(p.TutteLeAttivita().Count(a => a.ChiusaPerLaCrisi), Is.EqualTo(1));
                Attivita chiuso = p.TutteLeAttivita().Single(a => a.ChiusaPerLaCrisi);
                Assert.That(chiuso.Indipendente && chiuso.DaRiparare && chiuso.Chiusa(1));
                Assert.That(Nuova(seme, TipoQuartiere.Misto).TutteLeAttivita().Count(a => a.DaRiparare), Is.Zero);
            }
        }

        [Test]
        public void InCrisi_IlNegozioSiRiapreConRiparare_DaChiTieneLIsolato()
        {
            Partita p = Nuova(2, TipoQuartiere.InCrisi);
            Attivita chiuso = p.TutteLeAttivita().Single(a => a.ChiusaPerLaCrisi);
            Isolato b = p.Quartiere.Isolati[chiuso.Isolato];
            b.PassaA(IdFazione.Rivale);
            p.Fazione(Io).Denaro = 500;
            Assert.That(p.PuoFare(Azione.RiparaAttivita(Io, b.Id, chiuso.Id)), Is.EqualTo(MotivoRifiuto.NienteDaRiparare));
            b.PassaA(Io);
            int prima = p.Fazione(Io).Denaro;
            Assert.That(p.Esegui(Azione.RiparaAttivita(Io, b.Id, chiuso.Id)).Fatta);
            Assert.That(chiuso.DaRiparare, Is.False);
            Assert.That(prima - p.Fazione(Io).Denaro, Is.EqualTo(p.CostoRiparare(chiuso)));
            Assert.That(p.MeritoDoppioFinoA(b.Id), Is.EqualTo(p.SettimanaInCorso + p.Parametri.SettimaneMeritoCrisi - 1));
        }

        [Test]
        public void InCrisi_MeritoDoppioPerOttoSettimane_SoloSePositivo()
        {
            foreach (bool regole in new[] { true, false })
            {
                Partita p = VuotaNel(TipoQuartiere.InCrisi, ConQualita(regole));
                Isolato b = p.Quartiere.Isolati[1];
                b.PassaA(Io);
                b.QualitaAllaPresa = b.Qualita - 10; // merito +10
                var metodo = typeof(Partita).GetMethod("SegnaMeritoDoppio", BindingFlags.Instance | BindingFlags.NonPublic);
                metodo.Invoke(p, new object[] { b.Id });
                double?[] meriti = Meriti(p);
                Assert.That(meriti[1], Is.EqualTo(regole ? 20 : 10).Within(1e-6), $"regole {regole}");
                b.QualitaAllaPresa = b.Qualita + 10; // merito -10: non raddoppia
                Assert.That(Meriti(p)[1], Is.EqualTo(-10).Within(1e-6));
                for (int s = 0; s < p.Parametri.SettimaneMeritoCrisi; s++) p.AvanzaScatto();
                b.PassaA(Io);
                b.QualitaAllaPresa = b.Qualita - 10;
                Assert.That(Meriti(p)[1], Is.EqualTo(10).Within(1e-6), "finite le otto settimane");
            }
        }

        private static ParametriSimulazione ConQualita(bool regole)
        {
            ParametriSimulazione p = ConRegole(regole);
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.QualitaEMerito)).SetValue(p, true);
            return p;
        }

        private static double?[] Meriti(Partita p) =>
            (double?[])typeof(Partita).GetMethod("MeritiAllInizio", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(p, null);

        [Test]
        public void InCrisi_SituazioniOgniTreCinqueSettimane()
        {
            var metodo = typeof(Partita).GetMethod("ProssimoIntervallo", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (bool regole in new[] { true, false })
            {
                Partita p = VuotaNel(TipoQuartiere.InCrisi, ConRegole(regole));
                var dado = new Rng(5);
                var visti = Enumerable.Range(0, 200).Select(_ => (int)metodo.Invoke(p, new object[] { dado })).Distinct().OrderBy(x => x).ToArray();
                Assert.That(visti, Is.EqualTo(regole ? new[] { 3, 4, 5 } : new[] { 6, 7, 8 }), $"regole {regole}");
            }
        }

        /// <summary>Il sostegno dato da un'azione alla persona 1 dell'isolato 1 (e ai conoscenti), nel quartiere dato.</summary>
        private static (double Lei, double Conoscente, double Rancore) Dopo(TipoQuartiere tipo, bool regole, System.Func<Partita, Azione> azione)
        {
            Partita p = VuotaNel(tipo, ConRegole(regole), TipoRivale.BandaDelMercato, (10, 11));
            Abitante lei = p.Quartiere.Abitanti[10], conoscente = p.Quartiere.Abitanti[11];
            foreach (Abitante a in new[] { lei, conoscente }) { a.Imposta(Grandezza.Sostegno, Io, 10); a.Imposta(Grandezza.Rancore, Io, 40); }
            p.Fazione(Io).Denaro = 500;
            p.Fazione(Io).UominiNonAssegnati = 2;
            Azione fatta = azione(p);
            (double s0, double c0, double r0) = (lei.Sostegno(Io), conoscente.Sostegno(Io), lei.Rancore(Io));
            Assert.That(p.PuoFare(fatta), Is.EqualTo(MotivoRifiuto.Nessuno), $"{tipo}");
            p.Esegui(fatta);
            return (lei.Sostegno(Io) - s0, conoscente.Sostegno(Io) - c0, lei.Rancore(Io) - r0);
        }

        [Test]
        public void PoveroEBenestante_AiutareEFavori()
        {
            foreach (System.Func<Partita, Azione> azione in new System.Func<Partita, Azione>[] { p => Azione.Aiutare(Io, 10), p => Azione.FareUnFavore(Io, 10) })
            {
                var misto = Dopo(TipoQuartiere.Misto, true, azione);
                var povero = Dopo(TipoQuartiere.Povero, true, azione);
                var benestante = Dopo(TipoQuartiere.Benestante, true, azione);
                var spento = Dopo(TipoQuartiere.Povero, false, azione);
                Assert.That(misto.Lei, Is.GreaterThan(0));
                Assert.That(povero.Lei, Is.EqualTo(misto.Lei * 1.25).Within(1e-6));
                Assert.That(povero.Conoscente, Is.EqualTo(misto.Conoscente * 1.25).Within(1e-6));
                Assert.That(benestante.Lei, Is.EqualTo(misto.Lei * 0.75).Within(1e-6));
                Assert.That(spento.Lei, Is.EqualTo(misto.Lei).Within(1e-6));
            }

            var favoreMisto = Dopo(TipoQuartiere.Misto, true, p => Azione.FareUnFavore(Io, 10));
            var favorePovero = Dopo(TipoQuartiere.Povero, true, p => Azione.FareUnFavore(Io, 10));
            Assert.That(favoreMisto.Rancore, Is.LessThan(0));
            Assert.That(favorePovero.Rancore, Is.EqualTo(favoreMisto.Rancore * 1.25).Within(1e-6));
        }

        [Test]
        public void Benestante_BancarellaEBottegaCostanoDiPiu()
        {
            Partita misto = VuotaNel(TipoQuartiere.Misto, new ParametriSimulazione());
            Partita benestante = VuotaNel(TipoQuartiere.Benestante, new ParametriSimulazione());
            Assert.That(misto.CostoDi(TipoAzione.ApriBancarella).Denaro, Is.EqualTo(25));
            Assert.That(benestante.CostoDi(TipoAzione.ApriBancarella).Denaro, Is.EqualTo(35));
            Assert.That(benestante.CostoDi(TipoAzione.ApriBottega).Denaro, Is.EqualTo(35));
            Assert.That(benestante.CostoLivello(Ramo.Commercio, 1).Costo, Is.EqualTo(35));
            Assert.That(benestante.CostoLivello(Ramo.Commercio, 2).Costo, Is.EqualTo(misto.CostoLivello(Ramo.Commercio, 2).Costo));
        }

        [Test]
        public void MoltoUnito_AssemblePiuForti_IntimidirePiuRancore()
        {
            Azione Assemblea(Partita p)
            {
                Abitante a = p.Quartiere.Abitanti[10];
                a.Incontra(Io);
                a.Imposta(Grandezza.Sostegno, Io, 40);
                return Azione.Assemblea(Io, 1);
            }

            var assembleaMisto = Dopo(TipoQuartiere.Misto, true, Assemblea);
            var assembleaUnito = Dopo(TipoQuartiere.MoltoUnito, true, Assemblea);
            Assert.That(assembleaMisto.Lei, Is.GreaterThan(0));
            Assert.That(assembleaUnito.Lei, Is.EqualTo(assembleaMisto.Lei * 1.25).Within(1e-6));

            Azione Intimidisce(Partita p) { p.Quartiere.Isolati[1].ImpostaUomini(Io, 2); return Azione.Intimidire(Io, 10); }
            var paura = Dopo(TipoQuartiere.Misto, true, Intimidisce);
            var unito = Dopo(TipoQuartiere.MoltoUnito, true, Intimidisce);
            Assert.That(paura.Rancore, Is.GreaterThan(0));
            Assert.That(unito.Rancore, Is.EqualTo(paura.Rancore * 1.25).Within(1e-6));
        }

        [Test]
        public void Diviso_LaVoceDaUnAltroIsolatoContaMeta()
        {
            double Contagio(TipoQuartiere tipo)
            {
                // L'abitante 10 (isolato 1) conosce 1 e 2 (isolato 0), che ti seguono; il contagio arriva solo da loro.
                Partita p = VuotaNel(tipo, ConRegole(), TipoRivale.BandaDelMercato, (10, 1), (10, 2));
                Abitante a = p.Quartiere.Abitanti[10];
                a.Incontra(Io);
                a.Imposta(Grandezza.Sostegno, Io, 20);
                foreach (int id in new[] { 1, 2 }) p.Quartiere.Abitanti[id].Imposta(Grandezza.Sostegno, Io, 100);
                p.AvanzaScatto();
                return p.Cause.Di(10).Where(v => v.Fazione == Io && v.Causa == Causa.Contagio).Sum(v => v.Quantita);
            }

            double misto = Contagio(TipoQuartiere.Misto), diviso = Contagio(TipoQuartiere.Diviso);
            Assert.That(misto, Is.GreaterThan(0));
            Assert.That(diviso, Is.EqualTo(misto * 0.5).Within(1e-6));
        }
    }
}
