using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>T72 nel gioco: l'avviso del sospetto e i suoi rimedi, il pizzo, chi ha paura, reclutare e nominare dall'isolato.</summary>
    public sealed class SospettoEPizzoGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        private static void Metti(object o, string proprieta, object valore) =>
            o.GetType().GetProperty(proprieta, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(o, valore);

        private static void Imposta(Abitante a, Grandezza g, IdFazione f, double v) =>
            typeof(Abitante).GetMethod("Imposta", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(a, new object[] { g, f, v });

        /// <summary>L'isolato 0 e' tuo, ci chiedi il pizzo e hai una bancarella pronta; <paramref name="paga"/>: uno si piega.</summary>
        private static Partita ConIlPizzo(bool paga, double sospetto)
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 0), new ParametriSimulazione { SettimaneBancarella = 0 });
            Isolato b = p.Quartiere.Isolati[0];
            foreach (Abitante a in b.Abitanti)
            {
                typeof(Abitante).GetMethod("Incontra", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(a, new object[] { Tu });
                Imposta(a, Grandezza.Sostegno, Tu, 85);
                Imposta(a, Grandezza.Sostegno, Lui, 0);
                Imposta(a, Grandezza.Paura, Lui, 0);
            }

            Metti(b, "TenutoDa", (IdFazione?)Tu);
            Metti(p.Fazione(Tu), "Denaro", 500);
            Metti(p.Fazione(Tu), "Tempo", 20);
            Assert.That(p.Esegui(Azione.ApriBancarella(Tu, 0)).Fatta, Is.True);
            Metti(p, "Settimana", p.Settimana + 1);
            Metti(b, "PizzoAttivo", true);
            if (paga)
            {
                Imposta(b.Abitanti[9], Grandezza.Sostegno, Tu, 10);
                Imposta(b.Abitanti[9], Grandezza.Paura, Tu, 95);
            }

            Metti(p.Fazione(Tu), "Sospetto", sospetto);
            return p;
        }

        private static Avviso Sospetto(Avvisi avvisi, Partita p) => avvisi.Calcola(p, null).SingleOrDefault(a => a.Tipo == TipoAvviso.Sospetto);

        [Test]
        public void Avviso_Da60_ConCauseESettimane()
        {
            Assert.That(Sospetto(new Avvisi(), ConIlPizzo(true, 59)), Is.Null);
            Avviso a = Sospetto(new Avvisi(), ConIlPizzo(true, 60));
            Assert.That(a.Testo, Does.StartWith("Sospetto 60, -1 a settimana").And.Contain("1 attività con il pizzo +1"));

            Partita sale = ConIlPizzo(true, 97);
            MethodInfo uomini = typeof(Isolato).GetMethod("ImpostaUomini", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (int i in new[] { 0, 1, 2 }) uomini.Invoke(sale.Quartiere.Isolati[i], new object[] { Tu, 1 });
            Assert.That(Sospetto(new Avvisi(), sale).Testo, Does.Contain("+2 a settimana").And.Contain("uomini in 3 isolati +3").And.Contain("a fine settimana ti arrestano"));
            Assert.That(new Avvisi().Calcola(sale, null)[0].Tipo, Is.EqualTo(TipoAvviso.Sospetto), "in cima");
            Assert.That(Frasi.SpiegaSospetto(ConIlPizzo(false, 20)), Does.Contain("scende da solo di 2"));
        }

        [Test]
        public void Avviso_Chiuso_TornaDieciPuntiPiuSu()
        {
            Partita p = ConIlPizzo(true, 62);
            var avvisi = new Avvisi();
            avvisi.Chiudi(Sospetto(avvisi, p));
            Assert.That(Sospetto(avvisi, p), Is.Null);
            Metti(p.Fazione(Tu), "Sospetto", 69.0);
            Assert.That(Sospetto(avvisi, p), Is.Null);
            Metti(p.Fazione(Tu), "Sospetto", 71.0);
            Assert.That(Sospetto(avvisi, p), Is.Not.Null);
        }

        [Test]
        public void Rimedi_SilenzioSempre_PizzoSoloSeECausa()
        {
            List<Rimedio> r = Rimedi.DelSospetto(ConIlPizzo(true, 70));
            Assert.That(r.Select(x => x.Voce.Tipo), Is.EqualTo(new[] { TipoAzione.ComprareIlSilenzio, TipoAzione.TogliereIlPizzo }));
            Assert.That(r[1].Nome, Is.EqualTo("Togli il pizzo (isolato 0)"));
            Assert.That(Rimedi.DelSospetto(ConIlPizzo(false, 70)).Select(x => x.Voce.Tipo), Is.EqualTo(new[] { TipoAzione.ComprareIlSilenzio }));
        }

        [Test]
        public void Pizzo_NellaSchedaSiToglie_ESiLeggeSeRende()
        {
            Partita p = ConIlPizzo(false, 0);
            Assert.That(Frasi.PizzoTuoQui(p, 0), Is.EqualTo("lo chiedi, ma non paga nessuno"));
            Assert.That(ElencoAzioni.PerIsolato(p, 0).Single(v => v.Tipo == TipoAzione.TogliereIlPizzo).Possibile, Is.True);
            Assert.That(ElencoAzioni.PerIsolato(p, 1).Any(v => v.Tipo == TipoAzione.TogliereIlPizzo), Is.False);
            Assert.That(Frasi.PizzoTuoQui(ConIlPizzo(true, 0), 0), Does.StartWith("lo pagano in 1:"));
        }

        [Test]
        public void Paura_ParlareLoDice_EPropone()
        {
            Partita p = ConIlPizzo(false, 0);
            p.IncertiNascosti = false; // come dopo averci parlato: di chi e' incerto non si dice niente
            Abitante a = p.Quartiere.Isolati[0].Abitanti[4];
            Assert.That(Frasi.ParlareNonToglieLaPaura(p, new[] { a.Id }), Is.Null, "ti segue");
            Imposta(a, Grandezza.Sostegno, Tu, 72);
            Imposta(a, Grandezza.Paura, Lui, 90);
            Assert.That(Rimedi.FermatiDallaPaura(p, new[] { a.Id, a.Id - 1 }), Is.EqualTo(new[] { a.Id }));
            Assert.That(Frasi.ParlareNonToglieLaPaura(p, new[] { a.Id }), Does.StartWith("Ti sostiene già (72)").And.Contain("Parlare non la toglie"));
            Assert.That(Frasi.ParlareNonToglieLaPaura(p, new[] { a.Id, a.Id - 1 }), Does.StartWith("1 su 2 ti sostiene già"));
            List<Rimedio> r = Rimedi.DellaPaura(p, new[] { a.Id }, p.Quartiere.Abitanti.Select(x => "Persona").ToList());
            Assert.That(r.Select(x => x.Voce.Tipo), Is.EqualTo(new[] { TipoAzione.OrganizzareLaDifesa, TipoAzione.Denunciare }));

            p.IncertiNascosti = true;
            Assert.That(Rimedi.FermatiDallaPaura(p, new[] { a.Id }), Is.Empty, "incerto");
            p.IncertiNascosti = false;
            Imposta(a, Grandezza.Sostegno, Tu, 40);
            Assert.That(Rimedi.FermatiDallaPaura(p, new[] { a.Id }), Is.Empty, "qui Parlare serve ancora");
        }

        [Test]
        public void Collaboratore_DallIsolato_FinoATre_PoiIlMotivo()
        {
            Partita p = ConIlPizzo(false, 0);
            Metti(p.Fazione(Tu), "Tempo", 20);
            List<VoceAzione> chi = Rimedi.CollaboratoriDaNominare(p, 0, out _);
            Assert.That(chi.Count, Is.EqualTo(Rimedi.MassimoDaNominare));
            Assert.That(chi.All(v => v.Possibile && p.Quartiere.Abitanti[v.Azione.Bersaglio].Isolato == 0), Is.True);
            Assert.That(p.Esegui(chi[0].Azione).Fatta, Is.True);
            Assert.That(p.CollaboratoreDellIsolato(0, Tu), Is.Not.Null);

            Partita nessuno = ConIlPizzo(false, 0);
            foreach (Abitante a in nessuno.Quartiere.Isolati[0].Abitanti) Imposta(a, Grandezza.Sostegno, Tu, 62);
            Assert.That(Rimedi.CollaboratoriDaNominare(nessuno, 0, out MotivoRifiuto perche), Is.Empty);
            Assert.That(perche, Is.EqualTo(MotivoRifiuto.NonPuoCollaborare));
        }
    }
}