using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Quartieri diversi, parte 4 (T64): le situazioni nuove, senza ripetere, il poliziotto piu' raro.</summary>
    public class SituazioniNuoveTests
    {
        private const IdFazione Lui = IdFazione.Rivale;

        /// <summary>Una partita costruita a mano nel quartiere e con la partenza dati; isolati con ricchezza 40.</summary>
        private static Partita Vuota(TipoQuartiere q, TipoPartenza s = TipoPartenza.Attivista, TipoRivale r = TipoRivale.AttivistaRivale,
            ParametriSimulazione par = null, params (int, int)[] legami)
        {
            par ??= new ParametriSimulazione();
            Partita v = VuotaCon(par, r, legami: legami);
            var p = new Partita(new ImpostazioniPartita(1, r, quartiere: q, partenza: s), par, v.Quartiere, v.Fazioni.ToArray());
            foreach (Isolato b in p.Quartiere.Isolati) b.Ricchezza = 40;
            p.Fazione(Io).Denaro = 500;
            p.Fazione(Io).Tempo = 10;
            return p;
        }

        private static void Campo(Partita p, string nome, object valore) =>
            typeof(Partita).GetField(nome, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(p, valore);

        private static ParametriSimulazione Con(string nome, object valore, ParametriSimulazione p = null)
        {
            p ??= new ParametriSimulazione();
            typeof(ParametriSimulazione).GetProperty(nome).SetValue(p, valore);
            return p;
        }

        private static Evento Apri(Partita p, TipoEvento tipo)
        {
            p.ApriEvento(tipo);
            Assert.That(p.EventoInAttesa.Tipo, Is.EqualTo(tipo));
            Assert.That(p.ScelteMostrate(p.EventoInAttesa), Has.Count.EqualTo(3), $"{tipo}");
            return p.EventoInAttesa;
        }

        private static void Scegli(Partita p, SceltaEvento s)
        {
            EsitoAzione esito = p.Scegli(s);
            Assert.That(esito.Fatta, Is.True, $"{s}: {esito.Motivo}");
        }

        [Test]
        public void OgnunaEsceNeiSuoiQuartieri()
        {
            var attese = new Dictionary<TipoQuartiere, TipoEvento[]>
            {
                [TipoQuartiere.Misto] = new[] { TipoEvento.Sfratto, TipoEvento.CassaComune, TipoEvento.Investitore, TipoEvento.FestaGrande, TipoEvento.DuePiazze, TipoEvento.FabbricaOccupata },
                [TipoQuartiere.Povero] = new[] { TipoEvento.Sfratto, TipoEvento.CassaComune },
                [TipoQuartiere.Benestante] = new[] { TipoEvento.Investitore },
                [TipoQuartiere.MoltoUnito] = new[] { TipoEvento.CassaComune, TipoEvento.FestaGrande },
                [TipoQuartiere.Diviso] = new[] { TipoEvento.DuePiazze },
                [TipoQuartiere.InCrisi] = new[] { TipoEvento.Sfratto, TipoEvento.FabbricaOccupata },
            };
            MethodInfo possibili = typeof(Partita).GetMethod("SituazioniDeiQuartieriPossibili", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (KeyValuePair<TipoQuartiere, TipoEvento[]> q in attese)
            {
                Assert.That(((IEnumerable<TipoEvento>)possibili.Invoke(Vuota(q.Key), null)).ToArray(), Is.EqualTo(q.Value), $"{q.Key}");
                Assert.That(((IEnumerable<TipoEvento>)possibili.Invoke(Vuota(q.Key, TipoPartenza.DallaStrada), null)),
                    Does.Contain(TipoEvento.VecchioAmico).And.Not.Contain(TipoEvento.Fornitore));
                Assert.That(((IEnumerable<TipoEvento>)possibili.Invoke(Vuota(q.Key, TipoPartenza.Negoziante), null)),
                    Does.Contain(TipoEvento.Fornitore).And.Not.Contain(TipoEvento.VecchioAmico));
            }

            Partita spente = Vuota(TipoQuartiere.Povero, TipoPartenza.DallaStrada, par: Con(nameof(ParametriSimulazione.SituazioniDeiQuartieri), false));
            Assert.That((IEnumerable<TipoEvento>)possibili.Invoke(spente, null), Is.Empty);
        }

        [Test]
        public void Sfratto_LeTreScelte()
        {
            Partita Nuova() => Vuota(TipoQuartiere.Povero, legami: new[] { (10, 11), (10, 20) });
            Partita p = Nuova();
            Evento e = Apri(p, TipoEvento.Sfratto);
            Abitante lei = p.Quartiere.Abitanti[e.Abitante.Value];
            Assert.That(p.Quartiere.Isolati[lei.Isolato].Ricchezza, Is.LessThan(50));

            // Pagare l'affitto: -40, lei +15 (meno la testardaggine), i suoi conoscenti +3.
            double prima = lei.Sostegno(Io);
            Scegli(p, SceltaEvento.PagareLAffitto);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(460));
            Assert.That(lei.Sostegno(Io), Is.GreaterThan(prima));

            // Il presidio: 2 tempo, coesione +5, sospetto +5.
            p = Nuova();
            e = Apri(p, TipoEvento.Sfratto);
            Isolato b = p.Quartiere.Isolati[e.Isolati[0]];
            double coesione = b.Coesione;
            Scegli(p, SceltaEvento.PresidioControLoSfratto);
            Assert.That((p.Fazione(Io).Tempo, b.Coesione, p.Fazione(Io).Sospetto), Is.EqualTo((8, coesione + 5, 5.0)));

            // Lasciare: resta, ma il sostegno per te va a zero; coesione -3; i conoscenti +5 di rancore.
            p = Nuova();
            p.Quartiere.Abitanti[10].Imposta(Grandezza.Sostegno, Io, 50);
            Campo(p, "_rngEventi", new RngFisso(10));
            e = Apri(p, TipoEvento.Sfratto);
            Assert.That(e.Abitante, Is.EqualTo(10));
            b = p.Quartiere.Isolati[e.Isolati[0]];
            coesione = b.Coesione;
            Scegli(p, SceltaEvento.LasciareCheSiaSfrattata);
            Assert.That(p.Quartiere.Abitanti[10].Sostegno(Io), Is.Zero);
            Assert.That(b.Coesione, Is.EqualTo(coesione - 3));
            Assert.That(p.Quartiere.Abitanti[11].Rancore(Io), Is.EqualTo(5));
            Assert.That(p.Quartiere.Abitanti[20].Rancore(Io), Is.EqualTo(5));
            Assert.That(p.Quartiere.Abitanti[12].Rancore(Io), Is.Zero);
            Assert.That(p.FattiSituazioni.Last().Tipo, Is.EqualTo(TipoFattoSituazione.SceltaFatta));
            Assert.That((SceltaEvento)p.FattiSituazioni.Last().Quanti, Is.EqualTo(SceltaEvento.LasciareCheSiaSfrattata));
        }

        [Test]
        public void Investitore_LaCasellaDiventaUnPalazzo()
        {
            Partita p = Vuota(TipoQuartiere.Benestante);
            Evento e = Apri(p, TipoEvento.Investitore);
            Isolato b = p.Quartiere.Isolati[e.Isolati[0]];
            Assert.That(p.CasellaOccupata(b, e.Casella), Is.False);
            double ambiente = b.Ambiente;
            Scegli(p, SceltaEvento.VendereLaCasella);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(560));
            Assert.That(b.Palazzo(e.Casella), Is.True);
            Assert.That(p.CasellaOccupata(b, e.Casella), Is.True);
            Assert.That(b.Ambiente, Is.EqualTo(ambiente - 10).Within(1e-9));
            for (int s = 0; s < 3; s++) p.AvanzaScatto();
            Assert.That(b.Palazzo(e.Casella), Is.True, "per sempre");

            // L'assemblea: 2 tempo, coesione +5, chi ti conosce +4.
            p = Vuota(TipoQuartiere.Benestante);
            e = Apri(p, TipoEvento.Investitore);
            b = p.Quartiere.Isolati[e.Isolati[0]];
            double coesione = b.Coesione;
            Scegli(p, SceltaEvento.DecidereInAssemblea);
            Assert.That((p.Fazione(Io).Tempo, b.Coesione), Is.EqualTo((8, coesione + 5)));
            Assert.That(b.CaselleConPalazzo, Is.Zero);
        }

        [Test]
        public void CassaComune_ConLaMilitante_EAlRivale()
        {
            Partita p = Vuota(TipoQuartiere.Povero);
            Campo(p, "_rngEventi", new RngFisso(0));
            Evento e = Apri(p, TipoEvento.CassaComune);
            Assert.That(p.MotivoScelta(e, SceltaEvento.AffidarlaAUnaMilitante), Is.EqualTo(MotivoRifiuto.NessunaMilitanteQui));
            Scegli(p, SceltaEvento.LasciarlaAlRivale);

            p = Vuota(TipoQuartiere.Povero);
            Campo(p, "_rngEventi", new RngFisso(0));
            Seguono(p, e.Isolati[0], Io, 1, 90);
            e = Apri(p, TipoEvento.CassaComune);
            Assert.That(p.MotivoScelta(e, SceltaEvento.AffidarlaAUnaMilitante), Is.EqualTo(MotivoRifiuto.Nessuno));
            double coesione = p.Quartiere.Isolati[e.Isolati[0]].Coesione;
            Scegli(p, SceltaEvento.AffidarlaAUnaMilitante);
            Assert.That(p.Quartiere.Isolati[e.Isolati[0]].Coesione, Is.EqualTo(coesione + 3));
        }

        [Test]
        public void FestaGrande_DuePiazze_FabbricaOccupata()
        {
            Partita p = Vuota(TipoQuartiere.MoltoUnito);
            Evento e = Apri(p, TipoEvento.FestaGrande);
            var chi = p.Quartiere.Isolati[e.Isolati[0]].Abitanti;
            Scegli(p, SceltaEvento.OrganizzarlaTu);
            Assert.That((p.Fazione(Io).Denaro, p.Fazione(Io).Tempo), Is.EqualTo((460, 7)));
            Assert.That(chi.Count(a => a.Sostegno(Io) > 0), Is.EqualTo(5));

            p = Vuota(TipoQuartiere.MoltoUnito);
            e = Apri(p, TipoEvento.FestaGrande);
            double[] coesioni = p.Quartiere.Isolati.Select(b => b.Coesione).ToArray();
            Scegli(p, SceltaEvento.DividerlaColRivale);
            Assert.That(p.Quartiere.Isolati.Select(b => b.Coesione), Is.EqualTo(coesioni.Select(c => System.Math.Min(100, c + 3))));
            Assert.That(p.Quartiere.Isolati[e.Isolati[0]].Abitanti.All(a => a.Sostegno(Io) > 0 && a.Sostegno(Lui) > 0));

            p = Vuota(TipoQuartiere.Diviso);
            e = Apri(p, TipoEvento.DuePiazze);
            Assert.That(Rete.Confinanti(e.Isolati[0], e.Isolati[1]), Is.True);
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                a.Incontra(Io);
                a.Imposta(Grandezza.Sostegno, Io, 30);
            }

            Scegli(p, SceltaEvento.DareRagioneAUnaPiazza);
            Assert.That(p.Quartiere.Isolati[e.Isolati[0]].Abitanti.All(a => a.Sostegno(Io) > 30));
            Assert.That(p.Quartiere.Isolati[e.Isolati[1]].Abitanti.All(a => a.Sostegno(Io) == 25));

            p = Vuota(TipoQuartiere.InCrisi);
            e = Apri(p, TipoEvento.FabbricaOccupata);
            Scegli(p, SceltaEvento.RestareFuori);
            Assert.That(p.Quartiere.Isolati[e.Isolati[0]].Ricchezza, Is.EqualTo(30));
        }

        [Test]
        public void VecchioAmico()
        {
            Partita p = Vuota(TipoQuartiere.Misto, TipoPartenza.DallaStrada);
            Apri(p, TipoEvento.VecchioAmico);
            int uomini = p.Fazione(Io).UominiNonAssegnati;
            Scegli(p, SceltaEvento.PrenderloConTe);
            Assert.That((p.Fazione(Io).UominiNonAssegnati, p.Fazione(Io).Sospetto), Is.EqualTo((uomini + 1, 10.0)));

            // Mandarlo via: meta' delle volte parla (sospetto +15).
            int parlato = 0;
            for (int seme = 0; seme < 200; seme++)
            {
                p = Vuota(TipoQuartiere.Misto, TipoPartenza.DallaStrada);
                Campo(p, "_rngEventi", new Rng(seme));
                Apri(p, TipoEvento.VecchioAmico);
                Scegli(p, SceltaEvento.MandarloVia);
                if (p.Fazione(Io).Sospetto == 15) parlato++;
                else Assert.That(p.Fazione(Io).Sospetto, Is.Zero);
            }

            Assert.That(parlato, Is.InRange(70, 130));
        }

        [Test]
        public void Fornitore_ACredito_SenzaCreditiLeAttivitaSiFermano()
        {
            ParametriSimulazione par = new ParametriSimulazione { SettimaneBancarella = 0 };
            Partita p = Vuota(TipoQuartiere.Misto, TipoPartenza.Negoziante, par: par);
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            Assert.That(p.Esegui(Azione.ApriBancarella(Io, 0)).Fatta, Is.True);
            int settimana = p.SettimanaInCorso;
            Apri(p, TipoEvento.Fornitore);
            int denaro = p.Fazione(Io).Denaro;
            Scegli(p, SceltaEvento.ComprareACredito);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro + 40));
            Assert.That(p.DebitoConIlFornitore, Is.EqualTo((50, settimana + 6)));

            while (p.SettimanaInCorso < settimana + 6)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            }

            p.Fazione(Io).Denaro = 0;
            p.Fazione(Io).Tempo = 0;
            Assert.That(p.ContoAffari(Io).Any(v => v.Tipo == TipoVoceAffari.DebitoFornitore && v.Crediti == -50));
            p.AvanzaScatto();
            Assert.That(p.DebitoConIlFornitore, Is.EqualTo((0, 0)));
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.DebitoNonPagato));
            Assert.That(p.AttivitaFermeFinoA, Is.EqualTo(settimana + 6 + 4));
            Attivita bancarella = p.Quartiere.Isolati[0].Attivita.First(a => a.Di == Io);
            Assert.That(p.Resa(bancarella).Lorda, Is.Zero);
        }

        [Test]
        public void Fornitore_LoSconto_DueCreditiPerAttivita()
        {
            ParametriSimulazione par = new ParametriSimulazione { SettimaneBancarella = 0 };
            Partita p = Vuota(TipoQuartiere.Misto, TipoPartenza.Negoziante, par: par);
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            Assert.That(p.Esegui(Azione.ApriBancarella(Io, 0)).Fatta, Is.True);
            Apri(p, TipoEvento.Fornitore);
            Scegli(p, SceltaEvento.PagareSubitoConLoSconto);
            Assert.That(p.ContoAffari(Io).Single(v => v.Tipo == TipoVoceAffari.Fornitore).Crediti, Is.EqualTo(2));
            Assert.That(p.ResaDelFornitore.FinoA, Is.EqualTo(p.SettimanaInCorso + 7));
        }

        /// <summary>Gioca senza fare niente (la prima scelta), segnando le finestre: (settimana, tipo).</summary>
        private static List<(int, TipoEvento)> Finestre(Partita p)
        {
            var finestre = new List<(int, TipoEvento)>();
            while (p.Esito == EsitoPartita.InCorso)
            {
                if (p.EventoInAttesa is Evento e)
                {
                    finestre.Add((p.SettimanaInCorso, e.Tipo));
                    p.Scegli(e.Scelte[0]);
                    continue;
                }

                p.AvanzaScatto();
            }

            return finestre;
        }

        [Test]
        public void SenzaRipetere_MaiPrimaDiSeiSettimane_EUnaFinestraASettimana()
        {
            int ripetute = 0, tutte = 0;
            foreach (TipoQuartiere q in new[] { TipoQuartiere.Misto, TipoQuartiere.InCrisi, TipoQuartiere.Povero })
                foreach (TipoRivale r in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore })
                    for (int seme = 0; seme < 6; seme++)
                    {
                        List<(int Settimana, TipoEvento Tipo)> f = Finestre(new Partita(new ImpostazioniPartita(seme, r, quartiere: q)));
                        Assert.That(f.GroupBy(x => x.Settimana).All(g => g.Count() == 1 || g.Any(x => x.Tipo == TipoEvento.Retata)),
                            $"una finestra a settimana ({q} {r} {seme})");
                        foreach (var g in f.Where(x => !Partita.EStoria(x.Tipo) && x.Tipo != TipoEvento.Offerta && x.Tipo != TipoEvento.Retata
                                                       && x.Tipo != TipoEvento.NegoziantiControIlSupermercato
                                                       && x.Tipo != TipoEvento.PoliziottoChiudeUnOcchio
                                                       && x.Tipo != TipoEvento.TreguaDalRivale && x.Tipo != TipoEvento.TreguaRotta
                                                       && x.Tipo != TipoEvento.AssembleaDelRivale)
                                     .GroupBy(x => x.Tipo))
                        {
                            int[] settimane = g.Select(x => x.Settimana).ToArray();
                            for (int i = 1; i < settimane.Length; i++)
                            {
                                tutte++;
                                Assert.That(settimane[i] - settimane[i - 1], Is.GreaterThanOrEqualTo(6), $"{g.Key} {q} {r} {seme}");
                                if (settimane[i] - settimane[i - 1] < 12) ripetute++;
                            }
                        }
                    }

            TestContext.Progress.WriteLine($"ritorni {tutte}, prima di 12 settimane {ripetute}");
        }

        [Test]
        public void Poliziotto_FinestraAlMassimoOgniDieciSettimane()
        {
            Partita Pronta(int finestraPrima)
            {
                var par = new ParametriSimulazione { Bancarotta = false, SettimanePolizia = 1 };
                Partita p = Vuota(TipoQuartiere.Misto, r: TipoRivale.BandaDelMercato, par: par);
                p.Comportamento = null;
                p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
                Seguono(p, 0, Io, PerIsolato, 70);
                p.Fazione(Io).Denaro = 2000;
                Assert.That(p.Esegui(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0)).Fatta, Is.True);
                for (int s = 0; s < 3; s++)
                {
                    p.AvanzaScatto();
                    while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
                }

                Campo(p, "_corrottoDa", (IdFazione?)Lui);
                Campo(p, "_corrottoFinoA", 99);
                Campo(p, "_poliziottoIn", p.SettimanaInCorso);
                Campo(p, "_finestraPoliziotto", p.SettimanaInCorso - finestraPrima);
                Campo(p, "_prossimoEvento", 999);
                p.AvanzaScatto();
                return p;
            }

            // Ultima finestra 3 settimane fa: niente finestra, una riga nella cronaca, e si puo' denunciare.
            Partita presto = Pronta(3);
            Assert.That(presto.EventoInAttesa, Is.Null);
            Assert.That(presto.FattiSituazioni.Last().Tipo, Is.EqualTo(TipoFattoSituazione.PoliziottoSenzaFinestra));
            Assert.That(presto.PoliziottoDaDenunciare, Is.True);

            // Ultima finestra 10 settimane fa: la finestra si apre.
            Partita tardi = Pronta(10);
            Assert.That(tardi.EventoInAttesa?.Tipo, Is.EqualTo(TipoEvento.PoliziottoChiudeUnOcchio));
            Assert.That(tardi.PoliziottoDaDenunciare, Is.False);
        }

        [Test]
        public void DenunciareIlPoliziotto_LAzione()
        {
            var par = new ParametriSimulazione { Bancarotta = false, SettimanePolizia = 1 };
            Partita p = Vuota(TipoQuartiere.Misto, r: TipoRivale.BandaDelMercato, par: par);
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            Assert.That(p.Esegui(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0)).Fatta, Is.True);
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            var denuncia = new Azione(Io, TipoAzione.DenunciareIlPoliziotto, 0);
            Assert.That(p.PuoFare(denuncia), Is.EqualTo(MotivoRifiuto.PoliziaNonComprata));

            Campo(p, "_corrottoDa", (IdFazione?)Lui);
            Campo(p, "_corrottoFinoA", 99);
            Campo(p, "_poliziottoDaDenunciare", true);
            Assert.That(p.PoliziottoDaDenunciare, Is.True);
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.DenunciareIlPoliziotto, 1)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
            p.Fazione(Io).Tempo = 10;
            double sospetto = p.Fazione(Lui).Sospetto;
            Assert.That(p.Esegui(denuncia).Fatta, Is.True);
            Assert.That(p.Fazione(Io).Tempo, Is.EqualTo(9));
            Assert.That(p.Fazione(Lui).Sospetto, Is.GreaterThan(sospetto));
            Assert.That(p.PoliziaCorrottaDa, Is.Null);
            Assert.That(p.PoliziottoDaDenunciare, Is.False);

            // Con la regola spenta l'azione non c'e'.
            Partita spenta = Vuota(TipoQuartiere.Misto, r: TipoRivale.BandaDelMercato, par: Con(nameof(ParametriSimulazione.PoliziottoPiuRaro), false));
            Assert.That(spenta.PuoFare(denuncia), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
        }

        /// <summary>Un dado che da' sempre lo stesso numero (entro il massimo).</summary>
        private sealed class RngFisso : IRng
        {
            private readonly int _n;
            public RngFisso(int n) => _n = n;
            public int ProssimoIntero(int massimo) => System.Math.Min(_n, massimo - 1);
            public double ProssimoDouble() => 0.99;
            public double ProssimaGaussiana() => 0;
        }
    }
}
