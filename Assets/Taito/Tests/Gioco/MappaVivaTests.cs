using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo C1 (T22): posti delle persone, aspetto di ogni posizione, staccionata della difesa.</summary>
    public sealed class MappaVivaTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        private static IEnumerable<int> NumeriPossibili()
        {
            var p = new ParametriSimulazione();
            for (int n = 1; n <= p.AbitantiMassimi; n++) yield return n;
        }

        // ---------------------------------------------------------------- posti

        [TestCaseSource(nameof(NumeriPossibili))]
        public void Posti_DentroIDueTerzi_DistintiESenzaToccarsi(int quante)
        {
            (float X, float Z)[] posti = PostiPersone.Di(quante);
            Assert.That(posti.Length, Is.EqualTo(quante));

            (float minX, float maxX, float minZ, float maxZ) = PostiPersone.Zona;
            Assert.That(maxZ - minZ, Is.EqualTo((maxX - minX) * PostiPersone.QuotaPersone).Within(1e-4f), "due terzi del lotto");
            Assert.That(maxX, Is.LessThanOrEqualTo(PostiPersone.LatoLotto / 2f));

            foreach ((float x, float z) in posti)
            {
                // Tutta la persona, passeggiando, resta nella zona: corpo ai lati e dietro, testa piegata davanti.
                Assert.That(x - PostiPersone.SporgeDietro, Is.GreaterThanOrEqualTo(minX - 1e-4f));
                Assert.That(x + PostiPersone.SporgeDietro, Is.LessThanOrEqualTo(maxX + 1e-4f));
                Assert.That(z + PostiPersone.SporgeDietro, Is.LessThanOrEqualTo(maxZ + 1e-4f));
                Assert.That(z - PostiPersone.SporgeAvanti, Is.GreaterThanOrEqualTo(minZ - 1e-4f));
            }

            for (int i = 0; i < posti.Length; i++)
                for (int j = i + 1; j < posti.Length; j++)
                {
                    float dx = posti[j].X - posti[i].X, dz = posti[j].Z - posti[i].Z;
                    Assert.That(Math.Sqrt(dx * dx + dz * dz), Is.GreaterThan(0.01), $"posti {i} e {j} distinti");

                    // Corpi e teste, dritti e piegati in tutte le combinazioni, con la passeggiata verso l'altro;
                    // resta posto anche per il contorno di uno dei due.
                    foreach (float a in new[] { 0f, 1f })
                        foreach (float b in new[] { 0f, 1f })
                            Assert.That(Omino.Spazio(dx, dz, a, b, PostiPersone.RaggioPasseggio), Is.GreaterThanOrEqualTo(Omino.SpessoreContorno),
                                $"{quante} persone: {i} e {j} si toccano (piega {a} e {b})");
                }
        }

        /// <summary>La testa di chi si piega va avanti e giu'; il corpo resta piu' basso. Cosi' si riconosce da ogni lato.</summary>
        [Test]
        public void Omino_Piegato_TestaAvantiEGiu()
        {
            (float yDritto, float zDritto) = Omino.Testa(0f);
            (float yPiegato, float zPiegato) = Omino.Testa(1f);
            Assert.That(zDritto, Is.EqualTo(0f));
            Assert.That(zPiegato, Is.EqualTo(-Omino.AvantiTestaPiegato).Within(1e-5f));
            Assert.That(yPiegato, Is.LessThan(yDritto));
            Assert.That(Omino.Cima(1f), Is.LessThan(Omino.Cima(0f)));
            Assert.That(Omino.RaggioCorpo, Is.EqualTo(0.2115f).Within(1e-4f));
            Assert.That(Omino.RaggioTesta, Is.EqualTo(0.1485f).Within(1e-4f));
        }

        // ---------------------------------------------------------------- aspetto

        [Test]
        public void Aspetto_Diviso_TreCasi()
        {
            Aspetto segueTuTemeLui = AspettoPersona.Diviso(true, false);
            Assert.That(segueTuTemeLui.Meta, Is.EqualTo(Tinta.TuSeguaci));
            Assert.That(segueTuTemeLui.Divisa, Is.False);
            Assert.That(segueTuTemeLui.Contorno, Is.EqualTo(Tinta.RivaleSeguaci));
            Assert.That(segueTuTemeLui.Piegato, Is.False);

            Aspetto segueLuiTemeTe = AspettoPersona.Diviso(false, true);
            Assert.That(segueLuiTemeTe.Meta, Is.EqualTo(Tinta.RivaleSeguaci));
            Assert.That(segueLuiTemeTe.Contorno, Is.EqualTo(Tinta.TuSeguaci));
            Assert.That(segueLuiTemeTe.Piegato, Is.False);

            Aspetto segueTutti = AspettoPersona.Diviso(true, true);
            Assert.That((segueTutti.Meta, segueTutti.AltraMeta), Is.EqualTo((Tinta.TuSeguaci, Tinta.RivaleSeguaci)));
            Assert.That(segueTutti.Contorno, Is.Null);
            Assert.That(segueTutti.Piegato, Is.False);

            Aspetto temeTutti = AspettoPersona.Diviso(false, false);
            Assert.That((temeTutti.Meta, temeTutti.AltraMeta), Is.EqualTo((Tinta.TuPiegati, Tinta.RivalePiegati)));
            Assert.That(temeTutti.Contorno, Is.Null);
            Assert.That(temeTutti.Piegato, Is.True);
        }

        /// <summary>In partite vere: ogni persona ha l'aspetto della sua posizione, divisi compresi.</summary>
        [Test]
        public void Aspetto_UgualeAllaPosizione_InPartiteVere()
        {
            var visti = new HashSet<string>();
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 6; seme++)
                {
                    var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null);
                    g.DopoOgniPasso = p => Controlla(p, visti);
                    g.Gioca(seme % 2 == 0 ? gg => Banda(gg, true) : Attivista, Prima, 30);
                }

            // Le posizioni comuni ci sono di sicuro; i divisi dipendono dalle partite.
            Assert.That(visti, Does.Contain("Segue").And.Contain("SiPiega").And.Contain("Nessuno"));
            TestContext.WriteLine("Visti: " + string.Join(", ", visti.OrderBy(v => v)));
        }

        private static void Controlla(Partita p, HashSet<string> visti)
        {
            ParametriSimulazione par = p.Parametri;
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                Posizione pos = p.PosizioneDi(a);
                Aspetto asp = AspettoPersona.Di(p, a);
                switch (pos.Tipo)
                {
                    case TipoPosizione.Segue:
                        Assert.That(asp.Meta, Is.EqualTo(AspettoPersona.DellaFazione(pos.Fazione.Value, false)));
                        Assert.That(asp.Divisa || asp.Contorno.HasValue || asp.Piegato, Is.False);
                        visti.Add("Segue");
                        break;
                    case TipoPosizione.SiPiega:
                        Assert.That(asp.Meta, Is.EqualTo(AspettoPersona.DellaFazione(pos.Fazione.Value, true)));
                        Assert.That(asp.Divisa || asp.Contorno.HasValue, Is.False);
                        Assert.That(asp.Piegato, Is.True);
                        visti.Add("SiPiega");
                        break;
                    case TipoPosizione.Diviso:
                        bool tu = a.Sostegno(Tu) >= par.SogliaSegue, lui = a.Sostegno(Lui) >= par.SogliaSegue;
                        Assert.That(asp.ToString(), Is.EqualTo(AspettoPersona.Diviso(tu, lui).ToString()));
                        if (!tu) Assert.That(a.Paura(Tu), Is.GreaterThanOrEqualTo(par.SogliaSiPiega));
                        if (!lui) Assert.That(a.Paura(Lui), Is.GreaterThanOrEqualTo(par.SogliaSiPiega));
                        visti.Add($"Diviso {asp}");
                        break;
                    default:
                        Assert.That(asp.Meta, Is.EqualTo(Tinta.Nessuno));
                        Assert.That(asp.Divisa || asp.Contorno.HasValue || asp.Piegato, Is.False);
                        visti.Add("Nessuno");
                        break;
                }
            }
        }

        [Test]
        public void Legenda_UnAspettoPerRiga()
        {
            Assert.That(AspettoPersona.Legenda.Length, Is.EqualTo(Frasi.Legenda.Length));
            Assert.That(AspettoPersona.Legenda.Count(a => a.Contorno.HasValue), Is.EqualTo(1));
            Assert.That(AspettoPersona.Legenda.Count(a => a.Divisa), Is.EqualTo(1));
            Assert.That(AspettoPersona.Legenda.Count(a => a.Piegato), Is.EqualTo(2));
        }

        // ---------------------------------------------------------------- staccionata

        [Test]
        public void Staccionata_SettimanaPerSettimana_Regola()
        {
            // Difesa fino alla settimana 7 compresa (organizzata alla 5 con 2 settimane dopo).
            Func<int, bool> difeso = s => s <= 7;
            Assert.That(StatoStaccionata.SettimaneRimaste(difeso, 5, 2), Is.EqualTo(3));
            Assert.That(StatoStaccionata.SettimaneRimaste(difeso, 6, 2), Is.EqualTo(2));
            Assert.That(StatoStaccionata.SettimaneRimaste(difeso, 7, 2), Is.EqualTo(1));
            Assert.That(StatoStaccionata.SettimaneRimaste(difeso, 8, 2), Is.EqualTo(0));
            Assert.That(StatoStaccionata.Fase(3), Is.EqualTo(FaseStaccionata.Alta));
            Assert.That(StatoStaccionata.Fase(2), Is.EqualTo(FaseStaccionata.Alta));
            Assert.That(StatoStaccionata.Fase(1), Is.EqualTo(FaseStaccionata.Ultima));
            Assert.That(StatoStaccionata.Fase(0), Is.EqualTo(FaseStaccionata.Nessuna));
        }

        /// <summary>In una partita vera: appena organizzata dice 3, poi 2, poi 1 (l'ultima), poi sparisce.</summary>
        [Test]
        public void Staccionata_SettimanaPerSettimana_PartitaVera()
        {
            int provate = 0;
            for (int seme = 1; seme <= 6; seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52), null);
                Partita p = g.P;
                int? isolato = null;
                for (int i = 0; i < p.Quartiere.Isolati.Count && isolato == null; i++)
                    if (p.PuoFare(Azione.OrganizzareLaDifesa(Tu, i)) == MotivoRifiuto.Nessuno) isolato = i;
                if (isolato == null) continue;

                provate++;
                int id = isolato.Value, durata = p.Parametri.SettimaneDifesa + 1;
                Assert.That(StatoStaccionata.SettimaneRimaste(p, id, Tu), Is.EqualTo(0));
                g.Esegui(Azione.OrganizzareLaDifesa(Tu, id));
                for (int attese = durata; attese >= 0; attese--)
                {
                    int rimaste = StatoStaccionata.SettimaneRimaste(p, id, Tu);
                    Assert.That(rimaste, Is.EqualTo(attese), $"seme {seme}, settimana {p.SettimanaInCorso}");
                    Assert.That(StatoStaccionata.Fase(p, id, Tu), Is.EqualTo(StatoStaccionata.Fase(attese)));
                    Assert.That(p.Quartiere.Isolati[id].DifesoDa(Tu, p.SettimanaInCorso), Is.EqualTo(attese > 0));

                    Descrizione d = DescriviBersaglio.Di(p, null, id, null, null);
                    string atteso = attese == 1 ? "Difeso: ancora 1 settimana" : $"Difeso: ancora {attese} settimane";
                    if (attese > 0) Assert.That(d.Righe, Does.Contain(atteso));
                    else Assert.That(d.Righe.Any(r => r.StartsWith("Difeso:")), Is.False);

                    int settimana = p.SettimanaInCorso;
                    while (p.SettimanaInCorso == settimana && p.Esito == EsitoPartita.InCorso)
                    {
                        if (p.EventoInAttesa != null) g.Scegli(Prima(p.EventoInAttesa));
                        else g.Scatto();
                    }
                }
            }

            Assert.That(provate, Is.GreaterThan(0), "almeno una partita dove si puo' organizzare la difesa subito");
        }

        [Test]
        public void Difesa_Effetto_DiceQuestaSettimanaELeDopo()
        {
            var p = new ParametriSimulazione { SettimaneDifesa = 4 };
            Assert.That(Frasi.Effetto(TipoAzione.OrganizzareLaDifesa, p), Does.Contain("per questa settimana e le 4 dopo"));
            Assert.That(Frasi.Difeso(1, Tu, TipoRivale.BandaDelMercato), Is.EqualTo("Difeso: ancora 1 settimana"));
            Assert.That(Frasi.Difeso(3, Lui, TipoRivale.BandaDelMercato), Is.EqualTo("Difeso dalla banda: ancora 3 settimane"));
        }
    }
}
