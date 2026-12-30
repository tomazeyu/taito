using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Passo "Quartiere in fermento", parte 1: caselle, piccoli, macerie, negozi, attivita', lavoro, prestiti.</summary>
    public class FermentoParte1Tests
    {
        private const double Tolleranza = 1e-9;

        /// <summary>Una partita costruita a mano con l'isolato 0 tuo (resta tuo: lo seguono in 7 su 10) e molti crediti.</summary>
        private static Partita Tua(ParametriSimulazione parametri = null, int seguono = 7)
        {
            Partita p = VuotaCon(parametri ?? new ParametriSimulazione());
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

        // --- 1.0 caselle e piccoli ---

        [Test]
        public void Caselle_InteroPrendeLaMeta_PiccoloUnaCasella_MetaOccupataSiDice()
        {
            Partita p = Tua();
            Assert.AreEqual(4, p.NumeroCaselle);
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, lotto: 1)); // clic sulla casella 1: la meta' 0-1
            Assert.AreEqual(0, I(p, 0).Edificio(TipoEdificio.Scuola).Lotto);
            Assert.That(p.Occupate(I(p, 0)), Is.EqualTo(new[] { true, true, false, false }));

            Azione ambulatorio = Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, lotto: 0);
            Assert.AreEqual(MotivoRifiuto.MetaOccupata, p.PuoFare(ambulatorio));
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, lotto: 3, piccolo: true));
            Assert.That(p.Occupate(I(p, 0)), Is.EqualTo(new[] { true, true, false, true }));
            Assert.AreEqual(MotivoRifiuto.LottiPieni, p.PuoFare(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0, lotto: 2)),
                "nessuna meta' libera");
        }

        [Test]
        public void SenzaCasella_IlPiccoloRiempiePrimaLaMetaGiaIniziata()
        {
            Partita p = Tua();
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, piccolo: true));
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, piccolo: true));
            Assert.That(p.Occupate(I(p, 0)), Is.EqualTo(new[] { true, true, false, false }), "la meta' 2-3 resta per un intero");
        }

        [Test]
        public void Piccolo_MetaCostoTempoSettimaneEMantenimento_PerEccesso_EMetaEffetto()
        {
            var par = new ParametriSimulazione { CostoScuolaPagata = 151, MantenimentoScuola = 5, SettimaneScuola = 5 };
            Partita p = Tua(par);
            Azione piccola = Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, piccolo: true);
            Assert.AreEqual(76, p.CostoDi(piccola).Denaro, "151 / 2 per eccesso");
            Fai(p, piccola);
            Edificio scuola = I(p, 0).Edificio(TipoEdificio.Scuola);
            Assert.AreEqual(p.SettimanaInCorso + 3, scuola.ProntoDa, "5 / 2 per eccesso");
            Assert.AreEqual(3, p.Mantenimento(scuola, scuola.ProntoDa), "5 / 2 per eccesso");

            Partita q = Tua();
            Fai(q, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, piccolo: true));
            Avanza(q, q.Parametri.SettimaneAmbulatorio);
            Assert.AreEqual(q.Parametri.SaluteAmbulatorio / 2, q.AiutoSalute(0), Tolleranza, "meta' effetto, senza arrotondare");
        }

        [Test]
        public void Ampliare_LAltraMeta_ELaClinicaSoloDaUnAmbulatorioIntero()
        {
            var par = new ParametriSimulazione { CostoAmbulatorioPagato = 51, SettimaneAmbulatorioPerClinica = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, piccolo: true));
            Avanza(p, par.SettimaneAmbulatorio);
            Assert.AreEqual(MotivoRifiuto.AmbulatorioPiccolo, p.PuoFare(Azione.Costruisci(Io, TipoAzione.ClinicaAPagamento, 0)));

            Azione amplia = Azione.Amplia(Io, 0, TipoEdificio.Ambulatorio);
            Assert.AreEqual(51 - 26, p.CostoDi(amplia).Denaro, "l'altra meta' del costo");
            Fai(p, amplia);
            Edificio e = I(p, 0).Edificio(TipoEdificio.Ambulatorio);
            Assert.That(e.Piccolo(p.SettimanaInCorso), Is.True, "intanto il piccolo funziona");
            Assert.That(p.Occupate(I(p, 0)).Take(2), Is.All.True);
            Avanza(p, par.SettimaneAmbulatorio);
            Assert.That(e.Piccolo(p.SettimanaInCorso), Is.False);
            Assert.AreEqual(par.SaluteAmbulatorio, p.AiutoSalute(0), Tolleranza);
        }

        [Test]
        public void Richiesta_EsauditaDaUnPiccolo_AMeta()
        {
            var par = new ParametriSimulazione { SogliaRichiesta = 100 };
            Partita p = Tua(par);
            // Una richiesta vera: la si ottiene a mano come nei test della parte 3 (soglia 100: chiedono subito).
            Avanza(p, par.SettimaneTenutoPerRichiesta + 1);
            Richiesta r = p.RichiestaAperta(Io);
            Assume.That(r, Is.Not.Null);
            TipoAzione tipo = r.Voce == VoceRichiesta.Scuola ? TipoAzione.ScuolaAPagamento
                : r.Voce == VoceRichiesta.Ambulatorio ? TipoAzione.AmbulatorioAPagamento
                : r.Voce == VoceRichiesta.Parco ? TipoAzione.ParcoAPagamento
                : (TipoAzione)(-1);
            Assume.That((int)tipo, Is.GreaterThanOrEqualTo(0), "serve una richiesta con la versione piccola");
            Abitante qui = I(p, r.Isolato).Abitanti[9];
            double prima = qui.Sostegno(Io);
            Azione piccola = tipo == TipoAzione.ParcoAPagamento ? Azione.ParcoAPagamento(Io, r.Isolato, piccolo: true)
                : Azione.Costruisci(Io, tipo, r.Isolato, piccolo: true);
            Fai(p, piccola);
            Assert.AreEqual(EsitoRichiesta.Esaudita, r.Esito);
            Assert.AreEqual(par.SostegnoRichiestaPiccolo, qui.Sostegno(Io) - prima, 0.5);
        }

        // --- 1.0b demolire e macerie ---

        [Test]
        public void Demolire_CostaELasciaMacerie_CheSparisconoColCantiere()
        {
            Partita p = Tua();
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0));
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0, lotto: 2, piccolo: true));
            double ambiente = I(p, 0).Ambiente;
            Azione demolisci = new Azione(Io, TipoAzione.Demolire, 0, Quanti: (int)TipoEdificio.Scuola);
            Assert.AreEqual(10, p.CostoDi(demolisci).Denaro);
            Assert.AreEqual(5, p.CostoDi(new Azione(Io, TipoAzione.Demolire, 0, Quanti: (int)TipoEdificio.Ambulatorio)).Denaro);
            Fai(p, demolisci);
            Assert.That(I(p, 0).Macerie(0) && I(p, 0).Macerie(1), Is.True);
            Assert.AreEqual(ambiente - 4, I(p, 0).Ambiente, Tolleranza, "un intero: -4");
            Assert.That(p.CasellaOccupata(I(p, 0), 0), Is.False, "si puo' riusare subito");

            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, lotto: 1, piccolo: true));
            Assert.That(I(p, 0).Macerie(1), Is.False, "il cantiere nella casella 1 le toglie...");
            Assert.That(I(p, 0).Macerie(0), Is.True, "...la 0 resta macerie");
            Assert.AreEqual(ambiente - 2, I(p, 0).Ambiente, Tolleranza);
        }

        [Test]
        public void SpentaLaRegola_DemolireGratisENienteMacerie()
        {
            Partita p = Tua(new ParametriSimulazione { DemolireConMacerie = false });
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0));
            double ambiente = I(p, 0).Ambiente;
            Azione demolisci = new Azione(Io, TipoAzione.Demolire, 0, Quanti: (int)TipoEdificio.Scuola);
            Assert.AreEqual(0, p.CostoDi(demolisci).Denaro);
            Fai(p, demolisci);
            Assert.AreEqual(0, I(p, 0).CaselleConMacerie);
            Assert.AreEqual(ambiente, I(p, 0).Ambiente, Tolleranza);
        }

        // --- 1a negozi indipendenti ---

        [Test]
        public void TreNegoziIniziali_InIsolatiDiversi_ConUnGestore_SenzaToccareGliAltriSorteggi()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato), new ParametriSimulazione());
            var negozi = p.TutteLeAttivita().ToList();
            Assert.AreEqual(3, negozi.Count);
            Assert.AreEqual(3, negozi.Select(a => a.Isolato).Distinct().Count());
            foreach (Attivita a in negozi)
            {
                Assert.That(a.Indipendente, Is.True);
                Assert.AreEqual(2, a.Livello);
                Assert.That(p.Quartiere.Abitanti[a.Gestore].Isolato, Is.EqualTo(a.Isolato));
            }

            var senza = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato),
                new ParametriSimulazione { NegoziIndipendenti = false });
            Assert.That(senza.TutteLeAttivita(), Is.Empty);
            Assert.AreEqual(Impronta(senza).Length > 0, true);
            Assert.That(p.Quartiere.Abitanti.Select(a => a.Socievolezza), Is.EqualTo(senza.Quartiere.Abitanti.Select(a => a.Socievolezza)),
                "il generatore dei negozi e' a parte");
        }

        [Test]
        public void QualitaBuonaPerQuattroSettimane_ApreUnaBancarella_PoiUnNegozio_EdRendeAChiTiene()
        {
            var par = new ParametriSimulazione { QualitaPerAprire = 0 };
            Partita p = Tua(par);
            Avanza(p, 4);
            Attivita b = I(p, 0).Attivita.Single(a => a.Indipendente);
            Assert.AreEqual(1, b.Livello);
            Assert.AreEqual(-1, b.Casella, "sul marciapiede");
            Avanza(p, 4);
            Assert.AreEqual(2, b.Livello);
            Assert.AreEqual(0, b.Casella);
            Avanza(p, 1);
            Assert.AreEqual(par.CreditiNegozioIndipendente, p.RendeIndipendente(b));
            I(p, 0).PizzoAttivo = true;
            Assert.AreEqual(par.CreditiNegozioIndipendenteConPizzo, p.RendeIndipendente(b));
        }

        [Test]
        public void QualitaCattivaPerQuattroSettimane_UnoChiude_SenzaMacerie()
        {
            var par = new ParametriSimulazione { QualitaPerChiudere = 101, QualitaPerAprire = 101 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBancarella(Io, 1)); // non e' indipendente: non chiude per la qualita'
            Avanza(p, 4);
            Assert.That(p.TutteLeAttivita().Where(a => a.Indipendente), Is.Empty);
            Assert.AreEqual(0, I(p, 0).CaselleConMacerie);
            Assert.That(p.TutteLeAttivita().Count(a => a.Di == Io), Is.EqualTo(1));
        }

        // --- 1b attivita' ---

        [Test]
        public void Bancarella_RendeConIlDipendente_SenzaNessunoZero_InCrisiPerde()
        {
            Partita p = Tua();
            Fai(p, Azione.ApriBancarella(Io, 0));
            Attivita b = I(p, 0).Attivita.Single(a => a.Di == Io);
            Assert.That(b.Pronta(p.SettimanaInCorso), Is.False, "pronta dopo uno scatto");
            Avanza(p, 1);
            Assert.AreEqual(0, p.Resa(b).Lorda, "nessun posto occupato");
            Fai(p, Azione.Assumi(Io, 9, b.Id));
            double ricchezza = I(p, 0).Ricchezza;
            Assert.AreEqual((int)System.Math.Round(3 * (0.5 + ricchezza / 100), System.MidpointRounding.AwayFromZero), p.Resa(b).Lorda);

            I(p, 0).Ricchezza = 20;
            Assert.That(p.Resa(b).Crisi, Is.True);
            Assert.AreEqual(0, p.Resa(b).Lorda);
            Assert.AreEqual(0, p.Resa(b).Perdita, "la bancarella non perde");
        }

        [Test]
        public void Ingrandire_DopoLeSettimane_IlLivelloDiPrimaFunziona_ElOfficinaTogliAmbiente()
        {
            var par = new ParametriSimulazione { SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBottega(Io, 0));
            int id = I(p, 0).Attivita.Single(a => a.Di == Io).Id;
            Avanza(p, 1);
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Attivita a = p.AttivitaConId(id);
            Assert.AreEqual(1, a.LivelloPronto(p.SettimanaInCorso), "intanto la bottega funziona");
            Assert.AreEqual(0, a.Casella, "il laboratorio preferisce una meta' vuota");
            Avanza(p, par.SettimaneLaboratorio);
            double ambiente = I(p, 0).Ambiente;
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Avanza(p, par.SettimaneOfficina);
            Assert.AreEqual(3, a.LivelloPronto(p.SettimanaInCorso));
            Assert.That(p.Occupate(I(p, 0)), Is.EqualTo(new[] { true, true, false, false }));
            Assert.AreEqual(ambiente - par.AmbienteOfficina, I(p, 0).Ambiente, 1.0, "l'officina toglie ambiente (piu' il resto della settimana)");
        }

        [Test]
        public void Attivita_NonNegliIsolatiDelRivale_AlMassimoDueTue()
        {
            Partita p = Tua();
            I(p, 8).PassaA(Lui, 1);
            Assert.AreEqual(MotivoRifiuto.IsolatoDelRivale, p.PuoFare(Azione.ApriBancarella(Io, 8)));
            Fai(p, Azione.ApriBancarella(Io, 1)); // di nessuno: si puo'
            Fai(p, Azione.ApriBottega(Io, 1));
            Assert.AreEqual(MotivoRifiuto.TroppeAttivita, p.PuoFare(Azione.ApriBancarella(Io, 1)));
        }

        [Test]
        public void ConLaBandaRivale_UnTerzoDellaResaVaALei_ENonCresce()
        {
            var par = new ParametriSimulazione { SettimanePerIlSecondo = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBancarella(Io, 1));
            Attivita b = I(p, 1).Attivita.Single(a => a.Di == Io);
            Avanza(p, 1);
            Fai(p, Azione.Assumi(Io, 19, b.Id));
            I(p, 1).Ricchezza = 100;
            I(p, 1).PassaA(Lui, p.SettimanaInCorso);
            ResaAttivita r = p.Resa(b);
            Assert.AreEqual(5, r.Lorda, "3 x 1,5 = 4,5 -> 5");
            Assert.AreEqual(1, r.Pizzo, "un terzo di 5, per difetto");
            Assert.AreEqual(MotivoRifiuto.AttivitaBloccata, p.PuoFare(Azione.Ingrandisci(Io, 1, b.Id)));
            Assert.That(p.ContoAffari(Lui).Any(v => v.Tipo == TipoVoceAffari.PizzoDalleAttivita && v.Crediti == 1), Is.True);
        }

        [Test]
        public void ComprareUnNegozio_IlGestoreLavoraPerTe()
        {
            Partita p = Tua(new ParametriSimulazione { QualitaPerAprire = 0, SettimaneQualitaBuona = 1 });
            Avanza(p, 3);
            Attivita n = I(p, 0).Attivita.First(a => a.Indipendente);
            Abitante gestore = p.Quartiere.Abitanti[n.Gestore];
            Fai(p, Azione.ComprareNegozio(Io, 0, n.Id));
            Assert.AreEqual(Io, n.Di);
            Assert.AreEqual(Impiego.Dipendente, gestore.Impiego);
            Assert.AreEqual(Io, gestore.LavoraPer);
        }

        [Test]
        public void Vendere_MetaDellUltimoLivello_ChiLavoraPerdeIlPosto()
        {
            Partita p = Tua();
            Fai(p, Azione.ApriBancarella(Io, 0));
            Attivita b = I(p, 0).Attivita.Single(a => a.Di == Io);
            Avanza(p, 1);
            Fai(p, Azione.Assumi(Io, 9, b.Id));
            int denaro = p.Fazione(Io).Denaro;
            double rancore = I(p, 0).Abitanti[9].Rancore(Io);
            Fai(p, Azione.Vendi(Io, 0, b.Id));
            Assert.AreEqual(denaro + 12, p.Fazione(Io).Denaro, "25 / 2");
            Assert.AreEqual(Impiego.Nessuno, I(p, 0).Abitanti[9].Impiego);
            Assert.AreEqual(rancore + 10, I(p, 0).Abitanti[9].Rancore(Io), Tolleranza);
        }

        // --- 1c lavora per te ---

        [Test]
        public void LavoraPerTe_ContaPerIl60_NonPerIlPassaparola_DivisoConIlRivale_NiettePizzo()
        {
            Partita p = Tua(seguono: 5);
            Fai(p, Azione.ApriBancarella(Io, 0));
            Fai(p, Azione.ApriBottega(Io, 0));
            Avanza(p, 1);
            var mie = I(p, 0).Attivita.Where(a => a.Di == Io).ToList();
            Abitante a9 = I(p, 0).Abitanti[9];
            Abitante a8 = I(p, 0).Abitanti[8];
            a8.Imposta(Grandezza.Paura, Io, 80); // si piega: pagherebbe il pizzo
            I(p, 0).PizzoAttivo = true;
            Assert.AreEqual(p.Parametri.CreditiPizzo, p.PizzoCheRenderebbe(0, Io));
            Fai(p, Azione.Assumi(Io, 8, mie[0].Id));
            Assert.AreEqual(TipoPosizione.LavoraPer, p.PosizioneDi(a8).Tipo, "lavora e si piega: lavora per te");
            Assert.AreEqual(0, p.PizzoCheRenderebbe(0, Io), "chi lavora per te non paga il pizzo");

            a9.Imposta(Grandezza.Sostegno, Lui, 80);
            Fai(p, Azione.Assumi(Io, 9, mie[1].Id));
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(a9).Tipo, "segue il rivale: diviso");
            a9.Imposta(Grandezza.Sostegno, Lui, 0);
            Assert.That(p.PosizioneDi(a9).StaCon(Io), Is.True);
            Assert.That(p.PosizioneDi(a9).SegueOSiPiega(Io), Is.False, "non conta per il passaparola");
            Assert.That(p.EMilitante(a9, Io), Is.False);
            a9.Imposta(Grandezza.Sostegno, Io, 70);
            Assert.AreEqual(TipoPosizione.Segue, p.PosizioneDi(a9).Tipo, "se ti segue anche, vale come chi ti segue");
        }

        [Test]
        public void LavoraPerTe_FaPrendereLIsolato()
        {
            Partita p = Tua(new ParametriSimulazione(), seguono: 0);
            I(p, 0).PassaA(null, 1);
            Seguono(p, 1, Io, 5, 70);
            Fai(p, Azione.ApriBancarella(Io, 1));
            Fai(p, Azione.ApriBottega(Io, 1));
            Avanza(p, 1);
            Assume.That(I(p, 1).TenutoDa, Is.Null, "5 su 10: non basta");
            foreach (Attivita a in I(p, 1).Attivita.Where(a => a.Di == Io))
                Fai(p, Azione.Assumi(Io, 19 - a.Id % 2, a.Id));
            Avanza(p, 1);
            Assert.AreEqual(Io, I(p, 1).TenutoDa, "5 ti seguono e 2 lavorano per te: 70%");
        }

        [Test]
        public void Licenziare_RancoreENonContaPiu_Clienti_PaghiATesta()
        {
            var par = new ParametriSimulazione { SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBottega(Io, 0));
            int id = I(p, 0).Attivita.Single(a => a.Di == Io).Id;
            Avanza(p, 1);
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Avanza(p, par.SettimaneLaboratorio);
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Avanza(p, par.SettimaneOfficina);
            Assume.That(Rete.Confinanti(0, 1), Is.True);
            Fai(p, Azione.Cliente(Io, 15, id)); // isolato 1, confinante: i clienti possono venire da accanto
            Fai(p, Azione.Cliente(Io, 9, id));
            Assert.AreEqual(-2 * par.CreditiCliente,
                p.ContoAffari(Io).Where(v => v.Tipo == TipoVoceAffari.Clienti).Sum(v => v.Crediti));
            Fai(p, Azione.Assumi(Io, 8, id));
            double rancore = I(p, 0).Abitanti[8].Rancore(Io);
            Fai(p, Azione.Licenzia(Io, 8));
            Assert.AreEqual(rancore + par.RancorePostoPerso, I(p, 0).Abitanti[8].Rancore(Io), Tolleranza);
            Assert.AreEqual(null, I(p, 0).Abitanti[8].LavoraPer);
        }

        // --- 1d supermercato ---

        [Test]
        public void Supermercato_DimezzaBancarelleENegoziVicini()
        {
            var par = new ParametriSimulazione { SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBancarella(Io, 0));
            int id = I(p, 0).Attivita.Single(a => a.Di == Io).Id;
            Fai(p, Azione.ApriBancarella(Io, 1));
            Attivita vicina = I(p, 1).Attivita.Single(a => a.Di == Io);
            Avanza(p, 1);
            Fai(p, Azione.Assumi(Io, 19, vicina.Id));
            Assume.That(Rete.Confinanti(0, 1), Is.True);
            int prima = p.Resa(vicina).Lorda;
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Avanza(p, par.SettimaneNegozio);
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Avanza(p, par.SettimaneSupermercato);
            Assert.That(p.Occupate(I(p, 0)), Is.All.True, "il supermercato prende tutte le caselle");
            Assert.That(p.Resa(vicina).Soffocata, Is.True);
            Assert.AreEqual((int)System.Math.Round(prima * 0.5 + 1e-9, System.MidpointRounding.AwayFromZero), p.Resa(vicina).Lorda, 1);
        }

        // --- 1e sciopero e bancarotta ---

        [Test]
        public void Sciopero_QuandoPiuDiMetaHaRancore_PagareLoFinisce()
        {
            var par = new ParametriSimulazione { SettimanePerIlSecondo = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBottega(Io, 0));
            int id = I(p, 0).Attivita.Single(a => a.Di == Io).Id;
            Avanza(p, 1);
            Fai(p, Azione.Ingrandisci(Io, 0, id));
            Avanza(p, par.SettimaneLaboratorio);
            Fai(p, Azione.Assumi(Io, 8, id));
            Fai(p, Azione.Assumi(Io, 9, id));
            Attivita a = p.AttivitaConId(id);
            foreach (int d in a.Dipendenti) p.Quartiere.Abitanti[d].Imposta(Grandezza.Rancore, Io, 90);
            Avanza(p, 1);
            Assert.That(a.InSciopero, Is.True);
            Assert.AreEqual(0, p.Resa(a).Lorda);
            Assert.That(p.PosizioneDi(p.Quartiere.Abitanti[9]).LavoraPer(Io), Is.False, "in sciopero non conta");

            Azione paga = Azione.Sciopero(Io, 0, id, 0);
            Assert.AreEqual(20, p.CostoDi(paga).Denaro, "10 a testa");
            Assert.AreEqual(MotivoRifiuto.UominiInsufficienti, p.PuoFare(Azione.Sciopero(Io, 0, id, 2)), "serve un uomo libero");
            Fai(p, paga);
            Assert.That(a.InSciopero, Is.False);
            Avanza(p, 1);
            Assert.That(a.InSciopero, Is.False, "tregua");
        }

        [Test]
        public void Bancarotta_QuattroSettimaneSenzaPagare_ConUnPrestito()
        {
            var par = new ParametriSimulazione { RataStrozzino = 1000 };
            Partita p = Tua(par);
            Fai(p, Azione.Prestito(Io, TipoPrestito.Strozzino));
            for (int s = 0; s < 3; s++)
            {
                p.Fazione(Io).Denaro = 0;
                Assert.That(p.PrevisioneCrediti(Io).UsciteNonPagate, Is.True, "il bilancio lo dice dalla prima settimana");
                Avanza(p, 1);
                Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            }

            p.Fazione(Io).Denaro = 0;
            Avanza(p, 1);
            Assert.AreEqual(EsitoPartita.Bancarotta, p.Esito);
        }

        // --- 1f copertura ---

        [Test]
        public void Copertura_SoloColPizzo_RendeQuattroEDaSospetto_ChiusaDallaDenuncia()
        {
            Partita p = Tua(new ParametriSimulazione { CaloSospetto = 0 });
            Fai(p, Azione.ApriBancarella(Io, 0));
            Attivita b = I(p, 0).Attivita.Single(a => a.Di == Io);
            Avanza(p, 1);
            Assert.AreEqual(MotivoRifiuto.SenzaPizzo, p.PuoFare(Azione.Copertura(Io, 0, b.Id)));
            I(p, 0).PizzoAttivo = true;
            Fai(p, Azione.Copertura(Io, 0, b.Id));
            Assert.AreEqual(4, p.Resa(b).Copertura);
            I(p, 0).Abitanti[9].Imposta(Grandezza.Paura, Io, 90); // T72: qualcuno paga davvero
            double sospetto = p.Fazione(Io).Sospetto;
            Avanza(p, 1);
            Assert.AreEqual(sospetto + 2, p.Fazione(Io).Sospetto, Tolleranza, "+1 per l'attivita', +1 per la copertura");
        }

        // --- 1g prestiti ---

        [Test]
        public void Banca_ServeUnIsolato_NonNelleUltimeSettimane_UnoPerVolta()
        {
            Partita p = Tua();
            I(p, 0).PassaA(null, 1);
            Assert.AreEqual(MotivoRifiuto.NessunIsolatoTuo, p.PuoFare(Azione.Prestito(Io, TipoPrestito.Banca)));
            I(p, 0).PassaA(Io, 1);
            int denaro = p.Fazione(Io).Denaro;
            Fai(p, Azione.Prestito(Io, TipoPrestito.Banca));
            Assert.AreEqual(denaro + 100, p.Fazione(Io).Denaro);
            Assert.AreEqual(MotivoRifiuto.PrestitoNonPossibile, p.PuoFare(Azione.Prestito(Io, TipoPrestito.Strozzino)));
            Assert.AreEqual(-10, p.ContoAffari(Io).Single(v => v.Tipo == TipoVoceAffari.Rata).Crediti);

            Partita fine = VuotaCon(new ParametriSimulazione { SettimaneFinaliSenzaPrestito = 25 }, durata: 26);
            fine.Comportamento = null;
            Assert.AreEqual(MotivoRifiuto.Nessuno, fine.PuoFare(Azione.Prestito(Io, TipoPrestito.Strozzino)));
            Avanza(fine, 1);
            Assert.AreEqual(MotivoRifiuto.PrestitoNonPossibile, fine.PuoFare(Azione.Prestito(Io, TipoPrestito.Strozzino)));
        }

        [Test]
        public void Strozzino_RataSaltata_PiuCinqueEMinaccia_ConLaBandaPauraDiLei()
        {
            var par = new ParametriSimulazione { RataStrozzino = 1000 };
            Partita p = Tua(par);
            Fai(p, Azione.Prestito(Io, TipoPrestito.Strozzino));
            p.Fazione(Io).Denaro = 0;
            p.Fazione(Io).UominiNonAssegnati = 0;
            Abitante qui = I(p, 0).Abitanti[0];
            double paura = qui.Paura(Lui);
            Avanza(p, 1);
            Assert.AreEqual(par.RataStrozzino + par.RincaroRataStrozzino, p.Fazione(Io).Prestito.Rata);
            Assert.AreEqual(par.RateStrozzino, p.Fazione(Io).Prestito.RateRestanti, "la rata saltata resta dovuta");
            Assert.That(qui.Paura(Lui), Is.GreaterThan(paura), "lo strozzino e' un uomo della banda");
        }

        // --- previsione ---

        [Test]
        public void Previsione_ComeLoScatto_ConAttivitaClientiERata()
        {
            var par = new ParametriSimulazione { SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0 };
            Partita p = Tua(par);
            Fai(p, Azione.ApriBottega(Io, 0));
            Fai(p, Azione.ApriBancarella(Io, 1));
            int id = I(p, 0).Attivita.Single(a => a.Di == Io).Id;
            Avanza(p, 1);
            Fai(p, Azione.Assumi(Io, 9, id));
            Fai(p, Azione.Prestito(Io, TipoPrestito.Banca));
            for (int s = 0; s < 6; s++)
            {
                PrevisioneCrediti prevista = p.PrevisioneCrediti(Io);
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(Gratuita(p.EventoInAttesa));
                Assert.AreEqual(prevista.DenaroDopo, p.Fazione(Io).Denaro, $"settimana {s}");
            }
        }
    }
}
