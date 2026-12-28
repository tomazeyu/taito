using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Un rivale vivo, parte 6 (docs/PASSO_RIVALE_VIVO.md): l'opera del quartiere e i crediti spesi per voce.</summary>
    public class RivaleVivoParte6Tests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        /// <summary>
        /// A meta' partita: tu tieni 0, 1, 3 (con seguaci), il rivale l'8; il rivale non agisce da solo.
        /// </summary>
        private static Partita AMetaPartita(ParametriSimulazione par = null, TipoRivale rivale = TipoRivale.AttivistaRivale,
            params int[] tuoi)
        {
            par ??= new ParametriSimulazione { Bancarotta = false };
            Partita p = VuotaCon(par, rivale);
            p.Comportamento = null;
            typeof(Partita).GetProperty(nameof(Partita.Settimana)).SetValue(p, p.SettimanaDellOpera);
            foreach (int i in tuoi.Length > 0 ? tuoi : new[] { 0, 1, 3 })
            {
                I(p, i).PassaA(Io, p.SettimanaInCorso);
                Seguono(p, i, Io, PerIsolato, 70);
            }

            I(p, 8).PassaA(Lui, p.SettimanaInCorso);
            Seguono(p, 8, Lui, PerIsolato, 70);
            foreach (IdFazione chi in new[] { Io, Lui })
            {
                p.Fazione(chi).Denaro = 1000;
                p.Fazione(chi).Tempo = 20;
            }

            return p;
        }

        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
                p.Fazione(Io).Tempo = 20;
                p.Fazione(Lui).Tempo = 20;
            }
        }

        [Test]
        public void Opera_UnaPerParte_DallaMetaConTreIsolati()
        {
            var par = new ParametriSimulazione { Bancarotta = false };
            Partita presto = VuotaCon(par, TipoRivale.AttivistaRivale);
            foreach (int i in new[] { 0, 1, 3 }) I(presto, i).PassaA(Io, presto.SettimanaInCorso);
            presto.Fazione(Io).Denaro = 1000;
            Assert.That(presto.PuoFare(new Azione(Io, TipoAzione.OperaPiazza, 0)), Is.EqualTo(MotivoRifiuto.OperaTroppoPresto));

            Partita due = AMetaPartita(par, TipoRivale.AttivistaRivale, 0, 1);
            Assert.That(due.PuoFare(new Azione(Io, TipoAzione.OperaPiazza, 0)), Is.EqualTo(MotivoRifiuto.IsolatiPerLOpera));

            Partita p = AMetaPartita(par);
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.OperaPiazza, 8)), Is.EqualTo(MotivoRifiuto.IsolatoNonTuo));
            int libere = p.CaselleLibere(I(p, 1));
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.OperaPiazza, 1)).Fatta, Is.True);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(1000 - par.CostoOpera));
            Assert.That(p.CaselleLibere(I(p, 1)), Is.EqualTo(libere - 2), "prende due caselle");
            Assert.That(I(p, 1).Edificio(TipoEdificio.Piazza).ProntoDa, Is.EqualTo(p.SettimanaInCorso + par.SettimaneOpera));
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.OperaMercatoCoperto, 3)), Is.EqualTo(MotivoRifiuto.OperaGiaFatta));
            Assert.That(p.Fazione(Io).Spesi(VoceSpesa.Opera), Is.EqualTo(par.CostoOpera));

            Partita spenta = AMetaPartita(new ParametriSimulazione { Bancarotta = false, OperaDelQuartiere = false });
            Assert.That(spenta.PuoFare(new Azione(Io, TipoAzione.OperaPiazza, 1)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
        }

        [Test]
        public void Opera_AperteAlzanoLiENeiConfinanti_EDannoSostegnoQuandoAprono()
        {
            var par = new ParametriSimulazione { Bancarotta = false, SettimaneOpera = 1 };
            foreach ((TipoAzione azione, TipoEdificio tipo) in new[]
                     {
                         (TipoAzione.OperaPiazza, TipoEdificio.Piazza), (TipoAzione.OperaPoliambulatorio, TipoEdificio.Poliambulatorio),
                         (TipoAzione.OperaMercatoCoperto, TipoEdificio.MercatoCoperto)
                     })
            {
                Partita p = AMetaPartita(par);
                double ambiente = I(p, 2).Ambiente, salute = p.FondoSalute(I(p, 2)), ricchezza = p.FondoRicchezza(I(p, 2), false);
                Assert.That(p.Esegui(new Azione(Io, azione, 1)).Fatta, Is.True);
                double sostegnoPrima = I(p, 2).Abitanti.Average(a => a.Sostegno(Io));
                Avanza(p);

                Assert.That(I(p, 1).Edificio(tipo).Aperto(p.SettimanaInCorso), Is.True);
                Assert.That(p.EffettoOpera(I(p, 1), tipo), Is.EqualTo(par.EffettoOpera));
                Assert.That(p.EffettoOpera(I(p, 2), tipo), Is.EqualTo(par.EffettoOpera), "il confinante");
                Assert.That(p.EffettoOpera(I(p, 8), tipo), Is.EqualTo(0), "lontano");
                if (tipo == TipoEdificio.Piazza) Assert.That(I(p, 2).Ambiente, Is.EqualTo(System.Math.Min(100, ambiente + par.EffettoOpera)).Within(0.001));
                if (tipo == TipoEdificio.Poliambulatorio) Assert.That(p.FondoSalute(I(p, 2)), Is.GreaterThan(salute));
                if (tipo == TipoEdificio.MercatoCoperto) Assert.That(p.FondoRicchezza(I(p, 2), false), Is.GreaterThan(ricchezza));

                FattoSituazione aperta = p.FattiSituazioni.Single(f => f.Tipo == TipoFattoSituazione.OperaAperta);
                Assert.That((aperta.Isolato, aperta.Fazione, (TipoEdificio)aperta.Quanti), Is.EqualTo((1, Io, tipo)));
                Assert.That(I(p, 2).Abitanti.Average(a => a.Sostegno(Io)), Is.GreaterThan(sostegnoPrima), "sostegno all'apertura");
                Avanza(p);
                Assert.That(p.FattiSituazioni.Count(f => f.Tipo == TipoFattoSituazione.OperaAperta), Is.EqualTo(1), "una volta sola");
            }
        }

        [Test]
        public void Opera_SiPagaEResta_AChiPrendeLIsolato()
        {
            var par = new ParametriSimulazione { Bancarotta = false, SettimaneOpera = 1 };
            Partita p = AMetaPartita(par);
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.OperaPiazza, 1)).Fatta, Is.True);
            Avanza(p);
            Assert.That(p.Pagamenti(Io, 1000, p.SettimanaInCorso + 1).Single(x => x.Tipo == TipoEdificio.Piazza).Costo,
                Is.EqualTo(par.MantenimentoOpera));
            Assert.That(p.Fazione(Io).Spesi(VoceSpesa.Opera), Is.GreaterThanOrEqualTo(par.CostoOpera + par.MantenimentoOpera));

            I(p, 1).PassaA(Lui, p.SettimanaInCorso);
            Assert.That(I(p, 1).Edificio(TipoEdificio.Piazza), Is.Not.Null, "l'opera resta all'isolato");
            Assert.That(p.Pagamenti(Lui, 1000, p.SettimanaInCorso + 1).Count(x => x.Tipo == TipoEdificio.Piazza), Is.EqualTo(1));
        }

        [Test]
        public void Opera_LaFannoAttivistaEImprenditore_NonLaBanda()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.AttivistaRivale, TipoRivale.Imprenditore, TipoRivale.BandaDelMercato })
            {
                Partita p = AMetaPartita(new ParametriSimulazione { Bancarotta = false }, rivale, 0);
                foreach (int i in new[] { 5, 7 })
                {
                    I(p, i).PassaA(Lui, p.SettimanaInCorso);
                    Seguono(p, i, Lui, PerIsolato, 70);
                }

                p.Comportamento = new ComportamentoRivale();
                p.Comportamento.Agisci(p);
                Edificio opera = p.Quartiere.Isolati.SelectMany(i => i.Edifici).FirstOrDefault(e => Partita.EOpera(e.Base));
                if (rivale == TipoRivale.BandaDelMercato)
                {
                    Assert.That(opera, Is.Null, "la banda non la fa");
                    continue;
                }

                Assert.That(opera, Is.Not.Null, rivale.ToString());
                Assert.That(opera.Di, Is.EqualTo(Lui));
                Assert.That(p.Fazione(Lui).OperaFatta, Is.True);
                Assert.That(p.Fazione(Lui).Spesi(VoceSpesa.Opera), Is.EqualTo(p.Parametri.CostoOpera));
            }
        }

        [Test]
        public void Spese_PerVoce()
        {
            Assert.That(Partita.VoceDellAzione(TipoAzione.Reclutare), Is.EqualTo(VoceSpesa.Uomini));
            Assert.That(Partita.VoceDellAzione(TipoAzione.ScuolaAPagamento), Is.EqualTo(VoceSpesa.Edifici));
            Assert.That(Partita.VoceDellAzione(TipoAzione.Assumere), Is.EqualTo(VoceSpesa.Attivita));
            Assert.That(Partita.VoceDellAzione(TipoAzione.FestaDiQuartiere), Is.EqualTo(VoceSpesa.Persone));
            Assert.That(Partita.VoceDellAzione(TipoAzione.Trattare), Is.EqualTo(VoceSpesa.Trattative));
            Assert.That(Partita.VoceDellAzione(TipoAzione.OperaMercatoCoperto), Is.EqualTo(VoceSpesa.Opera));

            Partita p = AMetaPartita();
            int prima = p.Fazione(Io).Denaro;
            Assert.That(p.Esegui(Azione.Reclutare(Io)).Fatta, Is.True);
            Assert.That(p.Fazione(Io).Spesi(VoceSpesa.Uomini), Is.EqualTo(prima - p.Fazione(Io).Denaro));
        }
    }
}
