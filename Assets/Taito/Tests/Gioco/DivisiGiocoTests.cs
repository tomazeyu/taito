using System;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>T36 nei testi: chi ha sostegno alto verso tutti e due dice chi segue e di quanto, o quanti punti mancano.</summary>
    public sealed class DivisiGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        [Test]
        public void SostegnoAltoVersoTuttiEDue_ChiSegueEDiQuanto()
        {
            var conti = new int[3]; // ti segue, segue il rivale, diviso
            // T61: con Affidare le partite sono cambiate; si cercano i tre casi fino a 24 semi.
            for (int seme = 1; seme <= 24 && conti.Any(c => c == 0); seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale, 52), null, new ParametriSimulazione());
                g.DopoOgniPasso = p => Controlla(p, conti);
                g.Gioca(Attivista, Prima, 40);
            }

            Assert.That(conti, Has.All.GreaterThan(0), $"servono tutti e tre i casi nei semi provati: {string.Join(", ", conti)}");
        }

        private static void Controlla(Partita p, int[] conti)
        {
            ParametriSimulazione par = p.Parametri;
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                string frase = DescriviBersaglio.ChiConvinceDiPiu(a, p);
                double tu = a.Sostegno(Tu), lui = a.Sostegno(Lui), d = tu - lui;
                if (tu < par.SogliaSegue || lui < par.SogliaSegue || !p.Fazione(Lui).InScena)
                {
                    Assert.That(frase, Is.Null);
                    continue;
                }

                Posizione pos = p.PosizioneDi(a);
                if (pos.Segue(Tu))
                {
                    Assert.That(d, Is.GreaterThanOrEqualTo(par.DistanzaPerSeguire));
                    Assert.That(frase, Is.EqualTo($"Ti segue: ti sostiene {Math.Floor(d):0} punti più dell'attivista rivale."));
                    conti[0]++;
                }
                else if (pos.Segue(Lui))
                {
                    Assert.That(-d, Is.GreaterThanOrEqualTo(par.DistanzaPerSeguire));
                    Assert.That(frase, Is.EqualTo($"Segue l'attivista rivale: lo sostiene {Math.Floor(-d):0} punti più di te."));
                    conti[1]++;
                }
                else
                {
                    Assert.That(pos.Tipo, Is.EqualTo(TipoPosizione.Diviso));
                    int mancano = (int)Math.Ceiling(par.DistanzaPerSeguire - d - 1e-9);
                    Assert.That(mancano, Is.GreaterThan(0));
                    Assert.That(frase, Does.StartWith($"Diviso: gliene mancano {mancano} per seguirti."));
                    Assert.That(DescriviBersaglio.PercheDiviso(a, p), Is.EqualTo(frase), "la frase dei divisi e' questa, non 'deve scendere sotto'");
                    conti[2]++;
                }

                Assert.That(DescriviBersaglio.Di(p, a.Id, null, null, null).Righe, Does.Contain(frase));
            }
        }

        [Test]
        public void ControLaBanda_LeFrasiDiPrima()
        {
            int divisi = 0;
            // Dal seme 2 in su, finche' compare un diviso (rivale vivo: dove va la banda dipende dal suo piano).
            for (int seme = 2; seme < 12 && divisi == 0; seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52), null, new ParametriSimulazione());
                g.P.IncertiNascosti = false; // fermento 3c: le frasi dei divisi si vedono senza incerti
                g.DopoOgniPasso = p =>
                {
                    foreach (Abitante a in p.Quartiere.Abitanti)
                    {
                        Assert.That(DescriviBersaglio.ChiConvinceDiPiu(a, p), Is.Null);
                        string frase = DescriviBersaglio.PercheDiviso(a, p);
                        if (frase == null) continue;
                        divisi++;
                        Assert.That(frase, Does.StartWith("Non conta ancora per te: "));
                    }
                };
                g.Gioca(g2 => Banda(g2, true), Prima, 30);
            }

            Assert.That(divisi, Is.GreaterThan(0));
        }

        [Test]
        public void Guida_DiceLaRegolaConIValori()
        {
            var par = new ParametriSimulazione();
            Assert.That(Frasi.GuidaBasi(par), Does.Contain(
                "Contro l'attivista rivale o l'imprenditore, chi ha sostegno almeno 60 verso tutti e due segue chi ha almeno 15 punti in più; sotto i 15 resta diviso. Chi segue una parte e teme l'altra resta diviso."));
            Assert.That(Frasi.GuidaBasi(Prova.RegoleDiPrima()).Any(r => r.Contains("15 punti")), Is.False);
        }
    }
}
