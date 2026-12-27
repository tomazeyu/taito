using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Passo "Quartiere in fermento", parte 0: la quota abbassata su richiesta non da' sostegno (V102).</summary>
    public class FermentoParte0Tests
    {
        private static Partita ConQuotaAlta(ParametriSimulazione parametri)
        {
            Partita p = VuotaCon(parametri);
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti) a.Incontra(Io);
            p.Fazione(Io).Tempo = 10;
            Assert.That(p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Alta)).Fatta, Is.True);
            for (int i = 0; i < 9; i++) p.AvanzaScatto();
            return p;
        }

        private static double Media(Partita p, int isolato, IdFazione f, Grandezza g)
        {
            double somma = 0;
            foreach (Abitante a in p.Quartiere.Isolati[isolato].Abitanti) somma += a.Valore(g, f);
            return somma / p.Quartiere.Isolati[isolato].Abitanti.Count;
        }

        private static ParametriSimulazione Solo(bool fermento) => new ParametriSimulazione
        {
            AmbulatorioPossibile = false, ScuolaPossibile = false, PoliziaPossibile = false, ParcoPossibile = false,
            ParcoDelRivale = false, QuotaSuRichiestaSenzaPremio = fermento
        };

        [Test]
        public void QuotaAbbassataSuRichiesta_NienteSostegno_PoiAltaBloccataOttoSettimane()
        {
            Partita p = ConQuotaAlta(Solo(true));
            Richiesta r = p.RichiestaAperta(Io);
            Assume.That(r?.Voce, Is.EqualTo(VoceRichiesta.QuotaPiuBassa));
            double prima = Media(p, 0, Io, Grandezza.Sostegno);
            double vicinoPrima = Media(p, 1, Io, Grandezza.Sostegno);
            p.Fazione(Io).Tempo = 10;
            Assert.That(p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Normale)).Fatta, Is.True);
            Assert.AreEqual(EsitoRichiesta.Esaudita, r.Esito, "la richiesta si chiude: niente penalita'");
            Assert.AreEqual(prima, Media(p, 0, Io, Grandezza.Sostegno), 1e-9, "niente sostegno li'");
            Assert.AreEqual(vicinoPrima, Media(p, 1, Io, Grandezza.Sostegno), 1e-9, "ne' accanto");

            int bloccata = p.SettimanaInCorso + 7;
            Assert.AreEqual(bloccata, p.Quartiere.Isolati[0].QuotaAltaBloccataFinoA);
            while (p.SettimanaInCorso <= bloccata)
            {
                Seguono(p, 0, Io, PerIsolato, 70); // l'isolato resta tuo
                p.Fazione(Io).Tempo = 10;
                MotivoRifiuto m = p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Alta));
                Assert.That(m, Is.EqualTo(MotivoRifiuto.QuotaAltaBloccata).Or.EqualTo(MotivoRifiuto.QuotaFerma), $"settimana {p.SettimanaInCorso}");
                if (p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Nessuna)) == MotivoRifiuto.Nessuno)
                    Assert.AreEqual(MotivoRifiuto.QuotaAltaBloccata, m, "la quota non e' piu' ferma ma l'alta si'");
                p.AvanzaScatto();
            }

            p.Fazione(Io).Tempo = 10;
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Alta)), "dopo 8 settimane si puo'");
        }

        [Test]
        public void ConLaRegolaSpenta_ComePrima_PiuOttoLiPiuQuattroAccanto()
        {
            Partita p = ConQuotaAlta(Solo(false));
            Richiesta r = p.RichiestaAperta(Io);
            Assume.That(r?.Voce, Is.EqualTo(VoceRichiesta.QuotaPiuBassa));
            p.Fazione(Io).Tempo = 10;
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Normale));
            Assert.AreEqual(EsitoRichiesta.Esaudita, r.Esito);
            Assert.AreEqual(0, p.Quartiere.Isolati[0].QuotaAltaBloccataFinoA);
            p.AvanzaScatto();
            p.Fazione(Io).Tempo = 10;
            Assert.AreNotEqual(MotivoRifiuto.QuotaAltaBloccata, p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Alta)));
        }

        [Test]
        public void LimiteDellaQuotaAlta_SiPuoAbbassareDaSolo()
        {
            Partita p = ConQuotaAlta(new ParametriSimulazione { LimiteSostegnoQuotaAlta = 75, LimiteSostegnoQuotaAltaConMerito = 85, QualitaEMerito = false });
            Assert.AreEqual(75, p.LimiteSostegno(0, Io));
            p.Quartiere.Isolati[0].Limita(Io, p.SettimanaInCorso + 5);
            Assert.AreEqual(75, p.LimiteSostegno(0, Io), "con la richiesta ignorata vale il piu' basso");
        }
    }
}
