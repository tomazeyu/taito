using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Passo D, parte 3 (T28): la previsione dei crediti usa le formule dello scatto e non cambia la partita.</summary>
    public class CreditiTests
    {
        /// <summary>
        /// Una banda semplice: recluta finche' puo', porta tutti gli uomini liberi nel primo isolato che non tiene,
        /// intimidisce chi non sta con lei, chiede il pizzo dove comanda. A volte resta senza crediti per gli stipendi.
        /// </summary>
        private static void Banda(Partita p)
        {
            p.Esegui(Azione.Reclutare(Io));
            p.Esegui(Azione.Reclutare(Io));
            Isolato verso = p.Quartiere.Isolati.FirstOrDefault(i => i.TenutoDa != Io);
            int liberi = p.Fazione(Io).UominiNonAssegnati;
            if (verso != null && liberi > 0) p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, verso.Id, liberi));
            foreach (Isolato i in p.Quartiere.Isolati) p.Esegui(Azione.ChiedereIlPizzo(Io, i.Id));
            foreach (Abitante a in p.Quartiere.Abitanti)
                if (!p.PosizioneDi(a).StaCon(Io)) p.Esegui(Azione.Intimidire(Io, a.Id));
            if (p.Fazione(Io).Sospetto >= 60) p.Esegui(Azione.ComprareIlSilenzio(Io));
        }

        private static void Scelte(Partita p)
        {
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
        }

        [Test]
        public void Previsione_ComeLoScattoVero_ConUominiEPizzo()
        {
            int conPizzo = 0, conStipendi = 0;
            foreach (int seme in new[] { 1, 2, 3, 4, 5 })
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale, 52), RegoleDiPrima());
                while (p.Esito == EsitoPartita.InCorso)
                {
                    Scelte(p);
                    Banda(p);
                    Scelte(p);
                    if (p.Esito != EsitoPartita.InCorso) break; // arrestato durante le azioni
                    PrevisioneCrediti prima = p.PrevisioneCrediti(Io);
                    p.AvanzaScatto();
                    Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(prima.DenaroDopo), $"seme {seme}, settimana {p.SettimanaInCorso - 1}");
                    Assert.That(prima.Saldo, Is.EqualTo(prima.Lavoro + prima.Pizzo + prima.Contributi - prima.Stipendi));
                    if (prima.Pizzo > 0) conPizzo++;
                    if (prima.Stipendi > 0) conStipendi++;
                }
            }

            Assert.That(conPizzo, Is.GreaterThan(0), "deve esserci almeno una settimana con il pizzo");
            Assert.That(conStipendi, Is.GreaterThan(0), "deve esserci almeno una settimana con gli stipendi");
        }

        [Test]
        public void Previsione_StipendiCheNonBastano_UnUomoSeNeVa()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            Scelte(p);
            Fazione io = p.Fazione(Io);
            io.Denaro = 3;
            io.UominiNonAssegnati = 4;
            PrevisioneCrediti prima = p.PrevisioneCrediti(Io);
            int lavoro = p.Parametri.CreditiLavoro, stipendio = p.Parametri.StipendioUomo;
            int pagati = System.Math.Min(4, (3 + lavoro + prima.Pizzo) / stipendio);
            Assert.That(prima.Pagati, Is.EqualTo(pagati));
            Assert.That(prima.NonPagati, Is.EqualTo(4 - pagati).And.GreaterThan(0));

            p.AvanzaScatto();
            Assert.That(io.Denaro, Is.EqualTo(prima.DenaroDopo));
            Assert.That(p.UominiTotali(Io), Is.EqualTo(3), "se ne va un uomo solo");
        }

        [Test]
        public void Previsione_ConUominiInPiu_ComeDopoAverReclutato()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            Scelte(p);
            PrevisioneCrediti seRecluto = p.PrevisioneCrediti(Io, 1, -p.CostoDi(TipoAzione.Reclutare).Denaro);
            Assert.That(p.Esegui(Azione.Reclutare(Io)).Fatta, Is.True);
            Assert.That(p.PrevisioneCrediti(Io), Is.EqualTo(seRecluto));
        }

        [Test]
        public void MilleAnteprimeDeiCrediti_NonCambianoLaPartita()
        {
            string Gioca(bool guarda)
            {
                var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
                while (p.Esito == EsitoPartita.InCorso)
                {
                    Scelte(p);
                    Banda(p);
                    Scelte(p);
                    if (p.Esito != EsitoPartita.InCorso) break; // arrestato durante le azioni
                    if (guarda)
                        for (int i = 0; i < 20; i++)
                        {
                            p.PrevisioneCrediti(Io, i % 3, -i);
                            p.PrevisioneCrediti(Lui);
                            foreach (Isolato isolato in p.Quartiere.Isolati) p.PizzoCheRenderebbe(isolato.Id, i % 2 == 0 ? Io : Lui);
                        }

                    p.AvanzaScatto();
                }

                return $"{p.Esito} {p.SettimanaInCorso} {p.Fazione(Io).Denaro} {p.Fazione(Lui).Denaro} {p.Azioni.Count} "
                       + string.Join(",", p.Quartiere.Abitanti.Select(a => $"{a.Sostegno(Io):F6}/{a.Paura(Lui):F6}"));
            }

            Assert.That(Gioca(true), Is.EqualTo(Gioca(false)));
        }

        [Test]
        public void PizzoCheRenderebbe_ChiSiPiegaInUnIsolatoTuo()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.AttivistaRivale, 52), RegoleDiPrima());
            int controllati = 0;
            for (int settimana = 0; settimana < 20 && p.Esito == EsitoPartita.InCorso; settimana++)
            {
                Scelte(p);
                Banda(p);
                Scelte(p);
                if (p.Esito != EsitoPartita.InCorso) break;
                foreach (Isolato i in p.Quartiere.Isolati)
                {
                    int attesi = i.TenutoDa == Io ? i.Abitanti.Count(a => p.PosizioneDi(a).SiPiega(Io)) * p.Parametri.CreditiPizzo : 0;
                    Assert.That(p.PizzoCheRenderebbe(i.Id, Io), Is.EqualTo(attesi));
                    if (attesi > 0) controllati++;
                }

                p.AvanzaScatto();
            }

            Assert.That(controllati, Is.GreaterThan(0));
        }
    }
}
