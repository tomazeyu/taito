using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    public class ElencoAzioniTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static Partita Nuova(int seme, TipoRivale rivale) => new Partita(new ImpostazioniPartita(seme, rivale), RegoleDiPrima());

        [Test]
        public void OgniAzione_HaUnPostoNellInterfaccia()
        {
            var tutte = ElencoAzioni.SuPersona.Concat(ElencoAzioni.SuIsolato).Concat(ElencoAzioni.SenzaBersaglio)
                .Concat(ElencoAzioni.Costruire).Append(TipoAzione.Presidiare)
                .Concat(ElencoAzioni.Lavoro).Concat(ElencoAzioni.AffariSuIsolato).Concat(ElencoAzioni.NelMenuDelleCaselle)
                .Concat(ElencoAzioni.Prestiti).Concat(ElencoAzioni.Lavori).Concat(ElencoAzioni.EdificiNuovi)
                .Concat(ElencoAzioni.DelCollaboratore).Append(TipoAzione.CorrompereLaPolizia).Concat(ElencoAzioni.NelMenuDiChiBrucia)
                .Append(TipoAzione.Sabotare).Append(TipoAzione.Rinforzi).ToList(); // rivale vivo 2: barra; rinforzi accanto a «Congeda»
            // Rivale vivo 3: Ascoltare, nella barra (Persone) e nel menu della persona.
            tutte.Add(TipoAzione.Ascoltare);
            // Rivale vivo 4: Tratta e Rompi la tregua, nel pannello del rivale.
            tutte.Add(TipoAzione.Trattare);
            tutte.Add(TipoAzione.RompereLaTregua);
            // Rivale vivo 6: l'opera del quartiere, nel menu delle caselle.
            tutte.AddRange(MenuDelLotto.Opere);
            // T61: affidare un isolato e revocare l'incarico, nella scheda della persona.
            tutte.AddRange(ElencoAzioni.DellIncarico);
            // T64: denunciare il poliziotto, dall'avviso.
            tutte.Add(TipoAzione.DenunciareIlPoliziotto);
            // T72: togliere il pizzo, nella scheda dell'isolato e nell'avviso del sospetto.
            tutte.AddRange(ElencoAzioni.DelPizzo);

            Assert.That(tutte, Is.EquivalentTo(Enum.GetValues(typeof(TipoAzione))));
        }

        [TestCase(TipoRivale.BandaDelMercato)]
        [TestCase(TipoRivale.AttivistaRivale)]
        public void Voci_DiconoQuelloCheDicePuoFare_ECostoDi(TipoRivale rivale)
        {
            Partita p = Nuova(4, rivale);
            var voci = new List<VoceAzione>();
            foreach (Abitante a in p.Quartiere.Abitanti) voci.AddRange(ElencoAzioni.PerAbitante(p, a.Id));
            foreach (Isolato i in p.Quartiere.Isolati) voci.AddRange(ElencoAzioni.PerIsolato(p, i.Id));
            voci.AddRange(ElencoAzioni.Libere(p));

            foreach (VoceAzione v in voci)
            {
                // Fermento 2f: dalla scheda si sceglie la prima persona; va bene se c'e' una seconda possibile.
                MotivoRifiuto atteso = v.Tipo == TipoAzione.FarIncontrare ? ElencoAzioni.PrimaPersona(p, v.Azione.Bersaglio) : p.PuoFare(v.Azione);
                Assert.That(v.Motivo, Is.EqualTo(atteso), v.Azione.ToString());
                Assert.That((v.Tempo, v.Denaro), Is.EqualTo(p.CostoDi(v.Azione)));
                Assert.That(v.Possibile || Frasi.Rifiuto(v.Motivo, p).Length > 0, "ogni azione spenta dice perche'");
            }

            Assert.That(voci.Any(v => v.Possibile), "all'inizio qualcosa si puo' fare");
        }

        [Test]
        public void DuranteUnEvento_TutteSpente_ConIlMotivo()
        {
            Partita p = Nuova(4, TipoRivale.BandaDelMercato);
            while (p.EventoInAttesa == null) p.AvanzaScatto();

            var voci = ElencoAzioni.PerAbitante(p, 0).Concat(ElencoAzioni.PerIsolato(p, 0)).Concat(ElencoAzioni.Libere(p));
            Assert.That(voci.All(v => v.Motivo == MotivoRifiuto.EventoInAttesa));
        }

        [Test]
        public void Presidio_Origini_Porta_Ritira()
        {
            Partita p = Nuova(4, TipoRivale.AttivistaRivale);
            p.Esegui(Azione.Reclutare(Tu));

            List<OrigineUomini> origini = ElencoAzioni.Origini(p, 2);
            Assert.That(origini, Is.EqualTo(new[] { new OrigineUomini(Azione.NonAssegnati, 1) }));

            VoceAzione porta = ElencoAzioni.Porta(p, Azione.NonAssegnati, 2, 1);
            Assert.That(porta.Possibile, Is.True);
            Assert.That(ElencoAzioni.Porta(p, Azione.NonAssegnati, 2, 2).Motivo, Is.EqualTo(MotivoRifiuto.UominiInsufficienti));
            Assert.That(p.Esegui(porta.Azione).Fatta, Is.True);

            Assert.That(ElencoAzioni.Origini(p, 5), Is.EqualTo(new[] { new OrigineUomini(2, 1) }));
            Assert.That(ElencoAzioni.Ritira(p, 2, 1).Possibile, Is.True);
        }

        // --- Le due strade si giocano dall'interfaccia: solo ElencoAzioni ed Esegui ---

        [TestCase(TipoRivale.BandaDelMercato, 1)]
        [TestCase(TipoRivale.BandaDelMercato, 2)]
        [TestCase(TipoRivale.AttivistaRivale, 1)]
        [TestCase(TipoRivale.AttivistaRivale, 2)]
        public void SiGiocaDaAttivista(TipoRivale rivale, int seme)
        {
            var fatte = new HashSet<TipoAzione>();
            int massimo = Gioca(Nuova(seme, rivale), p => TurnoAttivista(p, fatte));

            Assert.That(fatte, Is.SupersetOf(new[] { TipoAzione.Parlare, TipoAzione.Assemblea }));
            Assert.That(massimo, Is.GreaterThanOrEqualTo(1), "l'attivista arriva a tenere almeno un isolato");
        }

        [TestCase(TipoRivale.BandaDelMercato, 1)]
        [TestCase(TipoRivale.BandaDelMercato, 2)]
        [TestCase(TipoRivale.AttivistaRivale, 1)]
        [TestCase(TipoRivale.AttivistaRivale, 2)]
        public void SiGiocaDaBanda(TipoRivale rivale, int seme)
        {
            var fatte = new HashSet<TipoAzione>();
            int massimo = Gioca(Nuova(seme, rivale), p => TurnoBanda(p, fatte));

            Assert.That(fatte, Is.SupersetOf(new[]
            {
                TipoAzione.Reclutare, TipoAzione.Presidiare, TipoAzione.Intimidire, TipoAzione.ChiedereIlPizzo
            }));
            Assert.That(massimo, Is.GreaterThanOrEqualTo(1), "la banda arriva a tenere almeno un isolato");
        }

        /// <summary>Gioca fino alla fine; agli eventi la prima scelta. Restituisce il massimo di isolati tenuti.</summary>
        private static int Gioca(Partita p, Action<Partita> turno)
        {
            int massimo = 0;
            while (p.Esito == EsitoPartita.InCorso)
            {
                if (p.EventoInAttesa != null)
                {
                    Assert.That(p.Scegli(p.EventoInAttesa.Scelte[0]).Fatta, Is.True);
                    continue;
                }

                turno(p);
                massimo = Math.Max(massimo, p.IsolatiTenuti(Tu));
                if (p.Esito == EsitoPartita.InCorso) p.AvanzaScatto();
            }

            return Math.Max(massimo, p.IsolatiTenuti(Tu));
        }

        private static bool Prova(Partita p, VoceAzione voce, HashSet<TipoAzione> fatte)
        {
            if (!voce.Possibile) return false;
            Assert.That(p.Esegui(voce.Azione).Fatta, Is.True, voce.Azione.ToString());
            fatte.Add(voce.Tipo);
            return true;
        }

        /// <summary>A4 con i militanti, un'assemblea a settimana, poi A1 a chi non ti segue, dall'isolato di casa in su.</summary>
        private static void TurnoAttivista(Partita p, HashSet<TipoAzione> fatte)
        {
            foreach (Abitante a in p.Quartiere.Abitanti)
                Prova(p, ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Tipo == TipoAzione.ChiedereAUnMilitante), fatte);

            foreach (Isolato i in p.Quartiere.Isolati)
                if (Prova(p, ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Tipo == TipoAzione.Assemblea), fatte)) break;

            foreach (Abitante a in p.Quartiere.Abitanti.OrderBy(a => a.Isolato).ThenBy(a => a.Id))
                if (!p.PosizioneDi(a).Segue(Tu))
                    Prova(p, ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Tipo == TipoAzione.Parlare), fatte);
        }

        private static readonly int[] OrdineBanda = { 0, 1, 3, 4, 2, 6, 5, 7, 8 };

        /// <summary>Recluta, porta i liberi nel primo isolato non tuo, pizzo dove comandi, intimidisce dove ha uomini.</summary>
        private static void TurnoBanda(Partita p, HashSet<TipoAzione> fatte)
        {
            Fazione io = p.Fazione(Tu);
            if (io.Sospetto >= 60) Prova(p, ElencoAzioni.Libere(p).First(v => v.Tipo == TipoAzione.ComprareIlSilenzio), fatte);

            VoceAzione recluta = ElencoAzioni.Libere(p).First(v => v.Tipo == TipoAzione.Reclutare);
            if (p.UominiTotali(Tu) < 6 && io.Denaro >= recluta.Denaro + 20) Prova(p, recluta, fatte);

            int liberi = io.UominiNonAssegnati;
            int verso = -1;
            foreach (int id in OrdineBanda)
                if (p.Quartiere.Isolati[id].TenutoDa != Tu) { verso = id; break; }
            if (liberi > 0 && verso >= 0)
            {
                VoceAzione porta = ElencoAzioni.Porta(p, Azione.NonAssegnati, verso, liberi);
                if (Prova(p, porta, fatte)) fatte.Add(TipoAzione.Presidiare);
            }

            foreach (Isolato i in p.Quartiere.Isolati)
                Prova(p, ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Tipo == TipoAzione.ChiedereIlPizzo), fatte);

            foreach (Abitante a in p.Quartiere.Abitanti.OrderByDescending(a => a.Prudenza).ThenBy(a => a.Id))
                if (!p.PosizioneDi(a).StaCon(Tu))
                    Prova(p, ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Tipo == TipoAzione.Intimidire), fatte);
        }
    }
}
