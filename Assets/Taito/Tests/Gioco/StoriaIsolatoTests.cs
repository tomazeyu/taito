using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Parte 2: la storia dell'isolato nella scheda, l'aspetto in tre stati e il riepilogo della settimana in cronaca.
    /// Partite vere con le regole del gioco; i dati si leggono soltanto.
    /// </summary>
    public sealed class StoriaIsolatoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static Giocata Gioca(int seme, TipoRivale rivale, StoriaDellaPartita storia, Cronaca cronaca,
            Action<Partita> dopoLoScatto = null, ParametriSimulazione parametri = null)
        {
            var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, parametri ?? DelGioco);
            storia?.Osserva(g.P);
            cronaca?.Osserva(g.P);
            int ultima = g.P.Settimana;
            g.DopoOgniPasso = p =>
            {
                storia?.Osserva(p);
                cronaca?.Osserva(p);
                if (p.Settimana == ultima) return;
                ultima = p.Settimana;
                dopoLoScatto?.Invoke(p);
            };
            return g.Gioca(AttivistaConParchi, Prima);
        }

        [Test]
        public void Storia_UnaRigaPerSettimana_ConIValoriDellaPartita()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 3; seme++)
                {
                    var storia = new StoriaDellaPartita();
                    int parchi = 0;
                    Giocata g = Gioca(seme, rivale, storia, null, p =>
                    {
                        for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
                        {
                            IsolatoNellaSettimana r = storia.DellIsolato(i)[storia.DellIsolato(i).Count - 1];
                            Isolato b = p.Quartiere.Isolati[i];
                            Assert.That(r.Settimana, Is.EqualTo(p.Settimana));
                            Assert.That(r.Qualita, Is.EqualTo(Frasi.QualitaIntera(b.Qualita)));
                            Assert.That(r.Consenso, Is.EqualTo(DatiViste.Media(p, i, Tu, Grandezza.Sostegno)).Within(1e-9));
                            Assert.That(r.TenutoDa, Is.EqualTo(b.TenutoDa));
                            Assert.That(r.ParcoPronto, Is.EqualTo(b.Parco(p.SettimanaInCorso) == StatoParco.Pronto));
                        }
                    });

                    for (int i = 0; i < g.P.Quartiere.Isolati.Count; i++)
                    {
                        IReadOnlyList<IsolatoNellaSettimana> righe = storia.DellIsolato(i);
                        Assert.That(righe.Select(r => r.Settimana), Is.EqualTo(storia.Settimane.Select(s => s.Settimana)));
                        parchi += righe.Zip(righe.Skip(1), (a, b) => !a.ParcoPronto && b.ParcoPronto ? 1 : 0).Sum();

                        // I passaggi di mano del grafico sono quelli della storia della partita.
                        int cambi = righe.Zip(righe.Skip(1), (a, b) => a.TenutoDa != b.TenutoDa ? 1 : 0).Sum();
                        int passaggi = storia.Passaggi.Where(x => x.Isolato == i).Select(x => x.Settimana).Distinct().Count();
                        Assert.That(cambi, Is.LessThanOrEqualTo(passaggi), $"seme {seme}, isolato {i}");
                    }

                    Assert.That(parchi, Is.GreaterThan(0), $"seme {seme}: nessun parco nella storia");
                }
        }

        [Test]
        public void Storia_ConLaQualitaSpenta_SenzaLineaDellaQualita()
        {
            var parametri = new ParametriSimulazione { QualitaEMerito = false };
            var storia = new StoriaDellaPartita();
            Gioca(1, TipoRivale.BandaDelMercato, storia, null, null, parametri);
            Assert.That(storia.DellIsolato(0).All(r => r.Qualita == null), Is.True);
        }

        [Test]
        public void Aspetto_SoglieEQualitaSpenta()
        {
            Assert.That(AspettoIsolato.Di(44.4, true), Is.EqualTo(StatoAspetto.Trascurato));
            Assert.That(AspettoIsolato.Di(44.6, true), Is.EqualTo(StatoAspetto.Normale));
            Assert.That(AspettoIsolato.Di(64.4, true), Is.EqualTo(StatoAspetto.Normale));
            Assert.That(AspettoIsolato.Di(64.6, true), Is.EqualTo(StatoAspetto.Curato));
            Assert.That(AspettoIsolato.Di(10, false), Is.EqualTo(StatoAspetto.Normale));
            Assert.That(AspettoIsolato.Di(90, false), Is.EqualTo(StatoAspetto.Normale));
        }

        /// <summary>
        /// Niente copre le persone, in nessuna rotazione: sul marciapiede tutto resta sotto il piano del lotto (dove stanno
        /// i piedi); sul lotto solo macchie piatte nei due terzi davanti; il terzo in fondo resta libero.
        /// </summary>
        [Test]
        public void Aspetto_NonCopreLePersone()
        {
            Assert.That(AspettoIsolato.MezzoLotto, Is.EqualTo(PostiPersone.LatoLotto / 2f));
            Assert.That(AspettoIsolato.Lotto, Is.EqualTo(0.4f));
            Assert.That(AspettoIsolato.Marciapiede, Is.EqualTo(0.3f));
            Assert.That(AspettoIsolato.MezzoBlocco, Is.EqualTo(4.5f / 2f));
            float inFondo = -PostiPersone.LatoLotto / 2f + PostiPersone.LatoLotto * PostiPersone.QuotaPersone;
            Assert.That(AspettoIsolato.TerzoInFondo, Is.EqualTo(inFondo).Within(1e-5));

            foreach (StatoAspetto stato in new[] { StatoAspetto.Trascurato, StatoAspetto.Curato })
                foreach (AspettoIsolato.Pezzo pezzo in AspettoIsolato.Pezzi(stato))
                {
                    float x0 = pezzo.X - pezzo.Largo / 2f, x1 = pezzo.X + pezzo.Largo / 2f;
                    float z0 = pezzo.Z - pezzo.Profondo / 2f, z1 = pezzo.Z + pezzo.Profondo / 2f;
                    bool sulLotto = x1 > -AspettoIsolato.MezzoLotto && x0 < AspettoIsolato.MezzoLotto
                                    && z1 > -AspettoIsolato.MezzoLotto && z0 < AspettoIsolato.MezzoLotto;
                    Assert.That(Math.Max(Math.Abs(x0), Math.Max(Math.Abs(x1), Math.Max(Math.Abs(z0), Math.Abs(z1)))),
                        Is.LessThanOrEqualTo(AspettoIsolato.MezzoBlocco), "fuori dal marciapiede");
                    if (sulLotto)
                    {
                        // Dentro il lotto per intero, piatto, nei due terzi davanti.
                        Assert.That(Math.Max(Math.Abs(x0), Math.Abs(x1)), Is.LessThanOrEqualTo(AspettoIsolato.MezzoLotto));
                        Assert.That(Math.Abs(z0), Is.LessThanOrEqualTo(AspettoIsolato.MezzoLotto));
                        Assert.That(z1, Is.LessThan(AspettoIsolato.TerzoInFondo));
                        Assert.That(pezzo.Base, Is.EqualTo(AspettoIsolato.Lotto));
                        Assert.That(pezzo.Cima - pezzo.Base, Is.LessThanOrEqualTo(0.005f));
                    }
                    else
                    {
                        Assert.That(pezzo.Base, Is.GreaterThanOrEqualTo(AspettoIsolato.Marciapiede));
                        Assert.That(pezzo.Cima, Is.LessThan(AspettoIsolato.Lotto));
                    }
                }
        }

        /// <summary>Niente azzurro ne' arancio: tinte lontane da quelle delle due fazioni.</summary>
        [Test]
        public void Aspetto_NienteAzzurroNeArancio()
        {
            foreach (StatoAspetto stato in new[] { StatoAspetto.Trascurato, StatoAspetto.Curato })
                foreach (AspettoIsolato.Pezzo pezzo in AspettoIsolato.Pezzi(stato))
                {
                    float r = ((pezzo.Colore >> 16) & 0xFF) / 255f, g = ((pezzo.Colore >> 8) & 0xFF) / 255f, b = (pezzo.Colore & 0xFF) / 255f;
                    float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                    if (max - min < 0.15f) continue; // grigi e bianchi
                    float tinta;
                    if (max == r) tinta = 60f * (((g - b) / (max - min) + 6f) % 6f);
                    else if (max == g) tinta = 60f * ((b - r) / (max - min) + 2f);
                    else tinta = 60f * ((r - g) / (max - min) + 4f);
                    Assert.That(tinta < 15f || tinta > 45f, Is.True, $"arancio: {pezzo.Colore:X6}");
                    Assert.That(tinta < 190f || tinta > 230f, Is.True, $"azzurro: {pezzo.Colore:X6}");
                }
        }

        [Test]
        public void Riepilogo_LeVariazioniPiuGrandi_ConLaCausa()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 3; seme++)
                {
                    var cronaca = new Cronaca();
                    var attese = new Dictionary<int, List<(int, double, Causa)>>();
                    Gioca(seme, rivale, null, cronaca, p => attese[p.Settimana] = DatiViste.Riepilogo(p, p.Settimana));

                    List<FattoCronaca> righe = cronaca.Fatti.Where(f => f.Genere == GenereFatto.Riepilogo).ToList();
                    Assert.That(righe.Select(f => f.Settimana).Distinct().Count(), Is.EqualTo(righe.Count), "una riga per settimana");
                    Assert.That(righe.Count, Is.GreaterThan(10), $"seme {seme}");
                    foreach (FattoCronaca f in righe)
                    {
                        List<(int Isolato, double Variazione, Causa Causa)> voci = attese[f.Settimana];
                        Assert.That(voci.Count, Is.InRange(1, DatiViste.VociDelRiepilogo));
                        Assert.That(f.Testo, Is.EqualTo(Frasi.Riepilogo(voci)));
                        Assert.That(f.Isolato, Is.EqualTo(voci[0].Isolato));
                        for (int k = 1; k < voci.Count; k++)
                            Assert.That(Math.Abs(voci[k].Variazione), Is.LessThanOrEqualTo(Math.Abs(voci[k - 1].Variazione)));
                        foreach (var v in voci) Assert.That(Math.Abs(v.Variazione), Is.GreaterThanOrEqualTo(DatiViste.MinimoDelRiepilogo));
                    }

                    foreach (KeyValuePair<int, List<(int, double, Causa)>> a in attese)
                        Assert.That(righe.Any(f => f.Settimana == a.Key), Is.EqualTo(a.Value.Count > 0), $"settimana {a.Key}");
                }
        }

        [Test]
        public void Riepilogo_Frase()
        {
            var voci = new List<(int, double, Causa)> { (4, -3.2, Causa.IdeeInConcorrenza), (1, 2, Causa.Parlare) };
            Assert.That(Frasi.Riepilogo(voci),
                Is.EqualTo("La settimana in breve, sostegno a te: isolato 4 -3,2 (idee in concorrenza) · isolato 1 +2 (una conversazione)."));
        }
    }
}
