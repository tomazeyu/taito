using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo D, parte 4 (T29): il totale dell'anteprima nel riquadro, dai numeri veri.</summary>
    public sealed class AnteprimaChiaraTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static Partita Avviata(int seme, TipoRivale rivale)
        {
            var p = new Partita(new ImpostazioniPartita(seme, rivale, 52), RegoleDiPrima());
            while (p.EventoInAttesa != null) p.Scegli(Prima(p.EventoInAttesa));
            return p;
        }

        [Test]
        public void Totale_PersoneSommaETempo_ComeLAnteprima()
        {
            Partita p = Avviata(2, TipoRivale.AttivistaRivale);
            Isolato casa = p.Quartiere.Isolati[p.Fazione(Tu).IsolatoDiPartenza];
            var azione = Azione.Assemblea(Tu, casa.Id);
            Anteprima a = p.Anteprima(azione);
            Assume.That(a.Possibile, Is.True);
            double sostegno = a.Variazioni.Where(v => v.Fazione == Tu && v.Grandezza == Grandezza.Sostegno).Sum(v => v.Quantita);
            int persone = Frasi.PersoneDellAnteprima(a).Count;
            string totale = Frasi.TotaleAnteprima(a, azione, p);
            StringAssert.StartsWith($"{Frasi.Persone(persone)}, sostegno a te {Frasi.ConSegno(sostegno)} in tutto", totale);
            StringAssert.Contains($"{Frasi.Costo(p.CostoDi(TipoAzione.Assemblea).Tempo, 0)}.", totale);

            // Lo stesso esito vero.
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Variazioni.Where(v => v.Fazione == Tu && v.Grandezza == Grandezza.Sostegno).Sum(v => v.Quantita),
                Is.EqualTo(sostegno).Within(1e-9));
        }

        [Test]
        public void Difesa_DiceAQuantiTogliePaura_ONessuno()
        {
            int conAiuto = 0, senza = 0;
            for (int seme = 1; seme <= 6; seme++)
            {
                Partita p = Avviata(seme, TipoRivale.BandaDelMercato);
                foreach (Isolato i in p.Quartiere.Isolati)
                {
                    var azione = Azione.OrganizzareLaDifesa(Tu, i.Id);
                    Anteprima a = p.Anteprima(azione);
                    if (!a.Possibile) continue;
                    int aiutati = a.Variazioni.Count(v => v.Causa == Causa.OrganizzareLaDifesa);
                    string totale = Frasi.TotaleAnteprima(a, azione, p);
                    // T32: se respinta, l'avviso con i numeri sta a parte (in cima al riquadro) e il totale dice "Fa lo stesso".
                    bool respinta = a.Difesa.Respinta;
                    Assert.That(Frasi.AvvisoDifesa(a, p) != null, Is.EqualTo(respinta));
                    string inizio = respinta ? "Fa lo stesso: t" : "T", inizioNessuno = respinta ? "Fa lo stesso: n" : "N";
                    if (aiutati == 0)
                    {
                        StringAssert.StartsWith(inizioNessuno + "on toglie paura a nessuno", totale);
                        senza++;
                    }
                    else
                    {
                        StringAssert.StartsWith($"{inizio}oglie paura della banda a {Frasi.Persone(aiutati)}", totale);
                        conAiuto++;
                    }

                    Assert.That(respinta || totale.Contains("Niente intimidazioni qui fino alla settimana")
                                || totale.Contains("Era già difeso"), totale);
                }
            }

            Assert.That(senza, Is.GreaterThan(0));
            Assert.That(conAiuto + senza, Is.GreaterThan(0));
        }

        [Test]
        public void CambiDiPosizione_UnaPersonaCominciaASeguirti()
        {
            // Cerca una conversazione che porta qualcuno a seguirti, giocando qualche settimana da attivista.
            for (int seme = 1; seme <= 4; seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale, 52), null);
                Partita p = g.P;
                for (int settimana = 0; settimana < 12 && p.Esito == EsitoPartita.InCorso; settimana++)
                {
                    while (p.EventoInAttesa != null) g.Scegli(Prima(p.EventoInAttesa));
                    foreach (Abitante ab in p.Quartiere.Abitanti)
                    {
                        var azione = Azione.Parlare(Tu, ab.Id);
                        Anteprima a = p.Anteprima(azione);
                        if (!a.Possibile || a.Cambi.Count != 1 || !a.Cambi[0].Dopo.Segue(Tu) || a.Cambi[0].Prima.Segue(Tu)) continue;
                        StringAssert.EndsWith("Una persona comincia a seguirti.", Frasi.TotaleAnteprima(a, azione, p));
                        p.Esegui(azione);
                        Assert.That(p.PosizioneDi(ab).Segue(Tu), Is.True);
                        return;
                    }

                    Attivista(g);
                    while (p.EventoInAttesa != null) g.Scegli(Prima(p.EventoInAttesa));
                    if (p.Esito == EsitoPartita.InCorso) g.Scatto();
                }
            }

            Assert.Fail("nessuna conversazione che fa cambiare posizione nei semi provati");
        }
    }
}
