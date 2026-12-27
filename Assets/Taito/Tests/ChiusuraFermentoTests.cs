using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Chiusura del passo "fermento": i casi dell'elenco che non avevano ancora un test a se' (soldi che non bastano,
    /// isolato che passa di mano con attivita' e collaboratore dentro, dipendente che teme il rivale, caselle piene,
    /// ampliare con la casella accanto occupata). Gli altri casi sono nei test delle parti 0-6.
    /// </summary>
    public sealed class ChiusuraFermentoTests
    {
        private static Partita Tua(int seguono = 7)
        {
            Partita p = VuotaCon(new ParametriSimulazione());
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, seguono, 70);
            foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti) a.Incontra(Io);
            p.Fazione(Io).Denaro = 1000;
            return p;
        }

        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static void Fai(Partita p, Azione azione)
        {
            p.Fazione(Io).Tempo = 20;
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Fatta, Is.True, $"{azione}: {esito.Motivo}");
        }

        [Test]
        public void SoldiCheNonBastano_OgniAzioneNuovaConUnCosto_RifiutataConUnCreditoInMeno()
        {
            Partita p = Tua();
            Fai(p, Azione.ApriBancarella(Io, 0));
            Avanza(p, 1);
            Attivita banco = I(p, 0).Attivita.Single(a => a.Di == Io);
            Attivita altrui = p.TutteLeAttivita().FirstOrDefault(a => a.Indipendente && I(p, a.Isolato).TenutoDa != Lui);
            var azioni = new[]
            {
                Azione.ApriBottega(Io, 0),
                Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, piccolo: true),
                Azione.Costruisci(Io, TipoAzione.CentroSocialeAPagamento, 0),
                Azione.Costruisci(Io, TipoAzione.CampoSportivoAPagamento, 0),
                new Azione(Io, TipoAzione.FestaDiQuartiere, 0),
                new Azione(Io, TipoAzione.Volantini, 0),
                new Azione(Io, TipoAzione.IlluminareERipulire, 0),
                Azione.Ingrandisci(Io, 0, banco.Id),
            }.ToList();
            if (altrui != null) azioni.Add(Azione.ComprareNegozio(Io, altrui.Isolato, altrui.Id));

            int provate = 0;
            foreach (Azione azione in azioni)
            {
                p.Fazione(Io).Tempo = 20;
                p.Fazione(Io).Denaro = 1000;
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue; // non possibile qui per altre ragioni
                int costo = p.CostoDi(azione).Denaro;
                Assert.That(costo, Is.GreaterThan(0), azione.ToString());
                p.Fazione(Io).Denaro = costo - 1;
                Assert.AreEqual(MotivoRifiuto.DenaroInsufficiente, p.PuoFare(azione), azione.ToString());
                Assert.AreEqual(MotivoRifiuto.DenaroInsufficiente, p.Esegui(azione).Motivo, "l'esito come l'anteprima");
                p.Fazione(Io).Denaro = costo;
                Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(azione), $"{azione}: con i crediti giusti si puo'");
                provate++;
            }

            Assert.That(provate, Is.GreaterThanOrEqualTo(6), "quasi tutte possibili nell'isolato tuo");
        }

        [Test]
        public void IsolatoCheCambiaMano_AttivitaDipendenteECollaboratoreRestano_LaBandaPrendeIlPizzo()
        {
            Partita p = Tua(seguono: 6);
            Fai(p, Azione.ApriBancarella(Io, 0));
            Avanza(p, 1);
            Attivita banco = I(p, 0).Attivita.Single(a => a.Di == Io);
            Abitante dipendente = I(p, 0).Abitanti[9];
            Abitante collaboratore = I(p, 0).Abitanti[0];
            Fai(p, Azione.Assumi(Io, dipendente.Id, banco.Id));
            collaboratore.Imposta(Grandezza.Sostegno, Io, 95);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, collaboratore.Id));

            // Gli altri passano alla banda: lo scatto calcola il passaggio, non lo si forza.
            foreach (Abitante a in I(p, 0).Abitanti.Where(a => a != dipendente && a != collaboratore))
            {
                a.Imposta(Grandezza.Sostegno, Io, 0);
                a.Imposta(Grandezza.Sostegno, Lui, 80);
            }

            Avanza(p, 1);
            Assert.AreEqual(Lui, I(p, 0).TenutoDa, "l'isolato e' della banda");
            Assert.AreEqual(Io, banco.Di, "l'attivita' resta tua");
            Assert.That(banco.Dipendenti, Has.Member(dipendente.Id), "chi lavora resta al suo posto");
            Assert.That(p.PosizioneDi(dipendente).LavoraPer(Io), Is.True);
            Assert.IsNotNull(p.CollaboratoreDi(collaboratore.Id), "il collaboratore resta finche' sta con te");
            Assert.AreEqual(MotivoRifiuto.AttivitaBloccata, p.PuoFare(Azione.Ingrandisci(Io, 0, banco.Id)), "non cresce nell'isolato del rivale");
            Assert.AreEqual(MotivoRifiuto.IsolatoDelRivale, p.PuoFare(Azione.ApriBottega(Io, 0)), "niente attivita' nuove li'");
            ResaAttivita resa = p.Resa(banco);
            Assert.That(resa.Pizzo, Is.GreaterThanOrEqualTo(0));
            Assert.AreEqual(resa.Lorda / 3, resa.Pizzo, "con la banda un terzo va a lei");
        }

        [Test]
        public void Dipendente_CheTemeIlRivale_EDiviso_NonContaPerNessuno_MaLavora()
        {
            Partita p = Tua();
            Fai(p, Azione.ApriBancarella(Io, 0));
            Avanza(p, 1);
            Attivita banco = I(p, 0).Attivita.Single(a => a.Di == Io);
            Abitante dipendente = I(p, 0).Abitanti[9];
            Fai(p, Azione.Assumi(Io, dipendente.Id, banco.Id));
            Assert.That(p.PosizioneDi(dipendente).LavoraPer(Io), Is.True);
            int resa = p.Resa(banco).Lorda;

            dipendente.Imposta(Grandezza.Paura, Lui, 90);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(dipendente).Tipo, "lavora per te e teme il rivale: diviso");
            Assert.That(p.PosizioneDi(dipendente).StaCon(Io), Is.False);
            Assert.That(p.PosizioneDi(dipendente).StaCon(Lui), Is.False);
            Assert.AreEqual(resa, p.Resa(banco).Lorda, "il posto resta occupato: la resa non cambia");

            dipendente.Imposta(Grandezza.Paura, Lui, 0);
            Assert.That(p.PosizioneDi(dipendente).LavoraPer(Io), Is.True, "passata la paura torna a lavorare per te");
        }

        [Test]
        public void CasellePiene_QuattroPiccoli_NienteAltroEdificio_LaBancarellaSi()
        {
            Partita p = Tua();
            foreach (TipoAzione tipo in new[]
                     {
                         TipoAzione.ScuolaAPagamento, TipoAzione.AmbulatorioAPagamento, TipoAzione.CentroSocialeAPagamento,
                         TipoAzione.CampoSportivoAPagamento,
                     })
                Fai(p, Azione.Costruisci(Io, tipo, 0, piccolo: true));
            Assert.AreEqual(0, p.CaselleLibere(I(p, 0)), "quattro caselle, quattro edifici piccoli");

            Azione polizia = Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0);
            Assert.AreEqual(MotivoRifiuto.LottiPieni, p.PuoFare(polizia));
            Assert.AreEqual(MotivoRifiuto.LottiPieni, p.Esegui(polizia).Motivo, "l'esito come l'anteprima");
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.ApriBancarella(Io, 0)), "la bancarella non prende casella");
        }

        [Test]
        public void Ampliare_ConLaCasellaAccantoOccupata_Rifiutato_PoiLiberataSi()
        {
            Partita p = Tua();
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, lotto: 0, piccolo: true));
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, lotto: 1, piccolo: true));
            Avanza(p, p.Parametri.SettimaneScuola + 1);
            Azione amplia = Azione.Amplia(Io, 0, TipoEdificio.Scuola);
            Assert.AreEqual(MotivoRifiuto.CasellaAccantoOccupata, p.PuoFare(amplia));
            Assert.AreEqual(MotivoRifiuto.CasellaAccantoOccupata, p.Esegui(amplia).Motivo, "l'esito come l'anteprima");

            Fai(p, Azione.Demolisci(Io, 0, TipoEdificio.Ambulatorio));
            Assert.That(I(p, 0).Macerie(1), Is.True);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(amplia), "le macerie non occupano: la casella accanto e' libera");
            Fai(p, amplia);
            Assert.That(I(p, 0).Macerie(1), Is.False, "il cantiere toglie le macerie");
        }
    }
}
