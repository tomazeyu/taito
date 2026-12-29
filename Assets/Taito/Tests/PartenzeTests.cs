using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Quartieri diversi, parte 3 (T63): chi sei all'inizio.</summary>
    public class PartenzeTests
    {
        private static readonly TipoPartenza[] Tre = { TipoPartenza.Attivista, TipoPartenza.Negoziante, TipoPartenza.DallaStrada };

        private static Partita Nuova(int seme, TipoPartenza tipo, TipoRivale rivale = TipoRivale.AttivistaRivale,
            TipoQuartiere quartiere = TipoQuartiere.Misto, ParametriSimulazione par = null) =>
            new Partita(new ImpostazioniPartita(seme, rivale, quartiere: quartiere, partenza: tipo), par);

        private static int Seguaci(Partita p) =>
            p.Quartiere.Isolati[0].Abitanti.Count(a => p.PosizioneDi(a).Segue(Io));

        [Test]
        public void Partenze_ConCheCosaParti()
        {
            ParametriSimulazione par = new ParametriSimulazione();
            foreach (int seme in new[] { 1, 4, 9 })
            {
                Partita attivista = Nuova(seme, TipoPartenza.Attivista);
                Assert.That(Seguaci(attivista), Is.EqualTo(par.SeguaciInizialiGiocatore));
                Assert.That(attivista.Fazione(Io).Denaro, Is.EqualTo(par.DenaroInizialeAttivista));
                Assert.That(attivista.TutteLeAttivita().Count(a => a.Di == Io), Is.Zero);

                Partita negoziante = Nuova(seme, TipoPartenza.Negoziante);
                Assert.That(Seguaci(negoziante), Is.EqualTo(1));
                Assert.That(negoziante.Fazione(Io).Denaro, Is.EqualTo(110));
                Attivita bancarella = negoziante.TutteLeAttivita().Single(a => a.Di == Io);
                Assert.That((bancarella.Isolato, bancarella.Ramo, bancarella.Livello), Is.EqualTo((0, Ramo.Commercio, 1)));
                Assert.That(bancarella.Pronta(1));

                Partita strada = Nuova(seme, TipoPartenza.DallaStrada);
                Assert.That(Seguaci(strada), Is.EqualTo(2));
                Assert.That(strada.Fazione(Io).Denaro, Is.EqualTo(80));
                Assert.That(strada.Fazione(Io).UominiNonAssegnati, Is.EqualTo(2));
                Assert.That(strada.Fazione(Io).Sospetto, Is.EqualTo(10));
            }
        }

        [Test]
        public void Partenze_StessoSeme_StessaMappaEStessePersone()
        {
            Partita attivista = Nuova(12, TipoPartenza.Attivista);
            foreach (TipoPartenza tipo in Tre)
            {
                Partita p = Nuova(12, tipo, quartiere: TipoQuartiere.Povero);
                Partita povero = Nuova(12, TipoPartenza.Attivista, quartiere: TipoQuartiere.Povero);
                Assert.That(p.Quartiere.Abitanti.Select(a => (a.Socievolezza, a.Testardaggine, a.Prudenza, a.Carattere)),
                    Is.EqualTo(attivista.Quartiere.Abitanti.Select(a => (a.Socievolezza, a.Testardaggine, a.Prudenza, a.Carattere))));
                Assert.That(p.Quartiere.Isolati.Select(b => (b.Coesione, b.Ricchezza)), Is.EqualTo(povero.Quartiere.Isolati.Select(b => (b.Coesione, b.Ricchezza))));
                // Fuori dai tuoi seguaci, il sostegno di partenza e' lo stesso.
                Assert.That(p.Quartiere.Abitanti.Where(a => a.Sostegno(Io) < 80).Select(a => a.Id),
                    Is.SupersetOf(attivista.Quartiere.Abitanti.Where(a => a.Sostegno(Io) < 80).Select(a => a.Id)));
                Assert.That(p.Rivale, Is.EqualTo(attivista.Rivale));
            }
        }

        [Test]
        public void ACaso_LoDecideIlSeme()
        {
            var visti = new HashSet<TipoPartenza>();
            for (int seme = 0; seme < 40; seme++)
            {
                Partita p = Nuova(seme, TipoPartenza.ACaso);
                Assert.That(p.TipoDiPartenza, Is.Not.EqualTo(TipoPartenza.ACaso));
                Assert.That(Nuova(seme, TipoPartenza.ACaso).TipoDiPartenza, Is.EqualTo(p.TipoDiPartenza));
                Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(Nuova(seme, p.TipoDiPartenza).Fazione(Io).Denaro));
                visti.Add(p.TipoDiPartenza);
            }

            Assert.That(visti, Has.Count.EqualTo(3));
        }

        /// <summary>Il sostegno che Parlare (o l'assemblea) da' a una persona dell'isolato 1, con la partenza data.</summary>
        private static double Dato(TipoPartenza tipo, bool regole, int prudenza, bool assemblea, int settimane = 0)
        {
            ParametriSimulazione par = RegoleDiPrima();
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.RegoleDellePartenze)).SetValue(par, regole);
            Partita vuota = VuotaCon(par, TipoRivale.BandaDelMercato, tratti: i => (50, 50, prudenza));
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, partenza: tipo), par, vuota.Quartiere, vuota.Fazioni.ToArray());
            Seguono(p, 0, Io, 6); // niente abbandono
            p.Quartiere.Isolati[0].PassaA(Io);
            for (int s = 0; s < settimane; s++) p.AvanzaScatto();
            Abitante a = p.Quartiere.Abitanti[10];
            a.Incontra(Io);
            a.Imposta(Grandezza.Sostegno, Io, 40);
            p.Fazione(Io).Tempo = 10;
            EsitoAzione esito = p.Esegui(assemblea ? Azione.Assemblea(Io, 1) : Azione.Parlare(Io, a.Id));
            Assert.That(esito.Fatta, esito.Motivo.ToString());
            return a.Sostegno(Io) - 40;
        }

        [Test]
        public void DallaStrada_ParlareConIPrudentiRendeMeno()
        {
            double base60 = Dato(TipoPartenza.Attivista, true, 60, false);
            Assert.That(base60, Is.GreaterThan(0));
            Assert.That(Dato(TipoPartenza.DallaStrada, true, 60, false), Is.EqualTo(base60 * 0.75).Within(1e-6));
            Assert.That(Dato(TipoPartenza.DallaStrada, true, 59, false), Is.EqualTo(Dato(TipoPartenza.Attivista, true, 59, false)).Within(1e-6));
            Assert.That(Dato(TipoPartenza.DallaStrada, false, 60, false), Is.EqualTo(base60).Within(1e-6));
            Assert.That(Dato(TipoPartenza.Negoziante, true, 60, false), Is.EqualTo(base60).Within(1e-6));
        }

        [Test]
        public void Negoziante_AssembleePiuDeboliPerDodiciSettimane()
        {
            double prima = Dato(TipoPartenza.Attivista, true, 50, true);
            Assert.That(prima, Is.GreaterThan(0));
            Assert.That(Dato(TipoPartenza.Negoziante, true, 50, true), Is.EqualTo(prima * 0.75).Within(1e-6));
            Assert.That(Dato(TipoPartenza.Negoziante, true, 50, true, settimane: 11), Is.EqualTo(Dato(TipoPartenza.Attivista, true, 50, true, settimane: 11) * 0.75).Within(1e-6));
            Assert.That(Dato(TipoPartenza.Negoziante, true, 50, true, settimane: 12), Is.EqualTo(Dato(TipoPartenza.Attivista, true, 50, true, settimane: 12)).Within(1e-6));
            Assert.That(Dato(TipoPartenza.Negoziante, false, 50, true), Is.EqualTo(prima).Within(1e-6));
        }

        /// <summary>Un copione che non fa niente: la prima scelta degli eventi, poi lo scatto.</summary>
        private static void QuattroSettimane(Partita p, System.Action<Partita> dopo)
        {
            while (p.Esito == EsitoPartita.InCorso && p.Settimana < 4)
            {
                if (p.EventoInAttesa != null) { p.Scegli(p.EventoInAttesa.Scelte[p.EventoInAttesa.Scelte.Count - 1]); continue; }
                p.AvanzaScatto();
                dopo(p);
            }
        }

        [Test]
        public void Partenze_SenzaFareNiente_NessunAbbandonoNellePrimeQuattroSettimane()
        {
            foreach (TipoPartenza tipo in Tre)
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore })
                    foreach (TipoQuartiere quartiere in new[] { TipoQuartiere.Misto, TipoQuartiere.Povero, TipoQuartiere.InCrisi })
                        for (int seme = 0; seme < 8; seme++)
                        {
                            Partita p = Nuova(seme, tipo, rivale, quartiere);
                            QuattroSettimane(p, q =>
                            {
                                if (tipo != TipoPartenza.DallaStrada) return;
                                Assert.That(q.Fazione(Io).Denaro, Is.GreaterThanOrEqualTo(0), $"{quartiere} {rivale} seme {seme}");
                                Assert.That(q.UominiTotali(Io), Is.EqualTo(2), $"{quartiere} {rivale} seme {seme}");
                            });
                            Assert.That(p.Esito, Is.EqualTo(EsitoPartita.InCorso), $"{tipo} {quartiere} {rivale} seme {seme}");
                        }
        }
    }
}
