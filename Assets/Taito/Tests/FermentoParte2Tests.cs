using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 2: centro sociale, campo sportivo, mensa, covo, illuminare, festa, volantini,
    /// collaboratori, far incontrare, portare via un uomo.
    /// </summary>
    public class FermentoParte2Tests
    {
        private const double Tolleranza = 1e-9;

        /// <summary>Una partita costruita a mano con l'isolato 0 tuo (lo seguono in 7 su 10) e molti crediti; nessuno si conosce.</summary>
        private static Partita Tua(ParametriSimulazione parametri = null, int seguono = 7, TipoRivale rivale = TipoRivale.BandaDelMercato,
            int seme = 1)
        {
            Partita p = VuotaCon(parametri ?? new ParametriSimulazione { CasellePerIsolato = 12 }, rivale, seme: seme);
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, seguono, 70);
            foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti) a.Incontra(Io);
            p.Fazione(Io).Denaro = 1000;
            return p;
        }

        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        /// <summary>Fa passare le settimane tenendo l'isolato 0: chi ti segue torna a 70 ogni settimana.</summary>
        private static void Settimane(Partita p, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Seguono(p, 0, Io, 7, 70);
                Avanza(p, 1);
            }

            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
        }

        private static Abitante A(Partita p, int isolato, int i) => p.Quartiere.Isolati[isolato].Abitanti[i];

        private static int[] Confinanti(Partita p, int isolato) =>
            p.Quartiere.Isolati.Where(b => b.Id != isolato && Rete.Confinanti(isolato, b.Id)).Select(b => b.Id).ToArray();

        private static int Legami(Partita p) => p.Quartiere.Abitanti.Sum(a => p.Quartiere.Rete.Conoscenti(a.Id).Count) / 2;

        private static EsitoAzione Fai(Partita p, Azione azione)
        {
            p.Fazione(Io).Tempo = 20;
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Fatta, Is.True, $"{azione}: {esito.Motivo}");
            return esito;
        }

        private static void Rifiuta(Partita p, Azione azione, MotivoRifiuto motivo)
        {
            p.Fazione(Io).Tempo = 20;
            Assert.AreEqual(motivo, p.PuoFare(azione), $"{azione}");
        }

        // --- 2a edifici nuovi ---

        [Test]
        public void CentroSociale_UnLegameOgniDueSettimane_AlMassimoSei_EAssembleePiuForti()
        {
            Partita p = Tua();
            Fai(p, Azione.Costruisci(Io, TipoAzione.CentroSocialeAPagamento, 0));
            Assert.AreEqual(1000 - 120, p.Fazione(Io).Denaro);
            Settimane(p, 4);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.CentroSociale), Is.True, "pronto in 4");
            Settimane(p, 20);
            Assert.AreEqual(6, I(p, 0).Edificio(TipoEdificio.CentroSociale).LegamiFatti, "al massimo 6");
            Assert.AreEqual(6, Legami(p));
            Assert.AreEqual(6, p.FattiLavori.Count(f => f.Tipo == TipoFattoLavori.LegameDalCentro));

            // Assemblea: chi viene prende 3 punti in piu' che senza centro.
            Partita senza = Tua();
            Settimane(senza, 24);
            Abitante x = A(p, 0, 1), y = A(senza, 0, 1); // ti segue: all'assemblea viene
            x.Imposta(Grandezza.Sostegno, Io, 60);
            y.Imposta(Grandezza.Sostegno, Io, 60);
            EsitoAzione con = Fai(p, Azione.Assemblea(Io, 0));
            EsitoAzione no = Fai(senza, Azione.Assemblea(Io, 0));
            Assert.That(con.Coinvolti, Does.Contain(x.Id));
            Assert.That(no.Coinvolti, Does.Contain(y.Id));
            Assert.AreEqual(3 * p.FattoreTestardaggine(x), x.Sostegno(Io) - y.Sostegno(Io), Tolleranza, "con il centro 3 in piu'");
        }

        [Test]
        public void CentroSocialePiccolo_UnLegameOgniQuattroSettimane_AlMassimoTre()
        {
            Partita p = Tua();
            Fai(p, Azione.Costruisci(Io, TipoAzione.CentroSocialeAPagamento, 0, piccolo: true));
            Settimane(p, 4 + 4);
            Assert.AreEqual(1, I(p, 0).Edificio(TipoEdificio.CentroSociale).LegamiFatti, "il primo dopo 4 settimane");
            Settimane(p, 4);
            Assert.AreEqual(2, I(p, 0).Edificio(TipoEdificio.CentroSociale).LegamiFatti, "uno ogni 4 settimane");
            Settimane(p, 20);
            Assert.AreEqual(3, I(p, 0).Edificio(TipoEdificio.CentroSociale).LegamiFatti, "al massimo 3");
        }

        [Test]
        public void CampoSportivo_LegamiConIConfinanti_ESostegnoAiSocievoli()
        {
            Partita p = Tua();
            int[] vicini = Confinanti(p, 0);
            Fai(p, Azione.Costruisci(Io, TipoAzione.CampoSportivoAPagamento, 0));
            Settimane(p, 3);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.CampoSportivo), Is.True, "pronto in 3");
            Settimane(p, 1);
            Assert.AreEqual(vicini.Length, Legami(p), "un legame con ogni confinante");
            foreach (int v in vicini)
                Assert.That(p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.LegameDalCampo
                                                   && p.Quartiere.Abitanti[f.Altro].Isolato == v), Is.True, $"confinante {v}");

            int DalCampo() => p.Cause.Di(A(p, 0, 9).Id).Count(v => v.Causa == Causa.Edifici && v.Quantita == 1);
            int prima = DalCampo();
            Settimane(p, 1);
            Assert.AreEqual(prima + 1, DalCampo(), "socievolezza 50: +1 a settimana a chi tiene l'isolato");
        }

        [Test]
        public void CampoSportivoPiccolo_LegamiConDueIsolati()
        {
            // L'isolato 0 sta in un angolo (2 confinanti): il campo piccolo va su un isolato di bordo, con 3 confinanti.
            Partita p = Tua();
            int bordo = p.Quartiere.Isolati.First(b => Confinanti(p, b.Id).Length == 3).Id;
            I(p, bordo).PassaA(Io, p.SettimanaInCorso);
            foreach (Abitante a in I(p, bordo).Abitanti) a.Incontra(Io);
            Fai(p, Azione.Costruisci(Io, TipoAzione.CampoSportivoAPagamento, bordo, piccolo: true));
            for (int i = 0; i < 4; i++)
            {
                Seguono(p, bordo, Io, 7, 70);
                Settimane(p, 1);
            }

            Assert.That(p.Aperto(I(p, bordo), TipoEdificio.CampoSportivo), Is.True);
            int[] isolati = p.FattiLavori.Where(f => f.Tipo == TipoFattoLavori.LegameDalCampo)
                .Select(f => p.Quartiere.Abitanti[f.Altro].Isolato).Distinct().ToArray();
            Assert.AreEqual(2, isolati.Length, "piccolo: al massimo 2 isolati");
            Assert.AreEqual(2, Legami(p));
        }

        [Test]
        public void Mensa_SoloDovESiEPoveri_SaluteInPiu_RestaSeLaRicchezzaRisale()
        {
            Partita p = Tua();
            I(p, 0).Ricchezza = 50;
            Rifiuta(p, Azione.Costruisci(Io, TipoAzione.MensaAPagamento, 0), MotivoRifiuto.IsolatoTroppoRicco);
            I(p, 0).Ricchezza = 30;
            double prima = p.AiutoSalute(0);
            Fai(p, Azione.Costruisci(Io, TipoAzione.MensaAPagamento, 0));
            Avanza(p, 2);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Mensa), Is.True);
            Assert.AreEqual(prima + 10, p.AiutoSalute(0), Tolleranza, "fondo della salute +10");
            I(p, 0).Ricchezza = 80;
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Mensa), Is.True, "resta aperta");
        }

        [Test]
        public void Mensa_AbbassaIlRancoreVersoChiTiene()
        {
            ParametriSimulazione par = new ParametriSimulazione { CasellePerIsolato = 12 };
            Partita con = Tua(par), senza = Tua(par);
            foreach (Partita p in new[] { con, senza })
            {
                I(p, 0).Ricchezza = 30;
                I(p, 0).ImpostaUomini(Io, 3);
                Fai(p, Azione.ChiedereIlPizzo(Io, 0)); // il pizzo alza il fondo del rancore
            }

            Fai(con, Azione.Costruisci(Io, TipoAzione.MensaAPagamento, 0));
            Avanza(con, 6);
            Avanza(senza, 6);
            Assert.That(A(con, 0, 9).Rancore(Io), Is.LessThan(A(senza, 0, 9).Rancore(Io)));
        }

        [Test]
        public void Covo_ServonoDueUomini_MaiConLaPolizia_PauraNeiConfinanti_SospettoEDenunceDiPiu()
        {
            Partita p = Tua();
            I(p, 0).ImpostaUomini(Io, 1);
            Rifiuta(p, Azione.Costruisci(Io, TipoAzione.Covo, 0), MotivoRifiuto.UominiPerIlCovo);
            Rifiuta(p, Azione.Costruisci(Io, TipoAzione.Covo, 1), MotivoRifiuto.IsolatoNonTuo);
            I(p, 0).ImpostaUomini(Io, 2);
            Fai(p, Azione.Costruisci(Io, TipoAzione.Covo, 0));
            Assert.AreEqual(1000 - 60, p.Fazione(Io).Denaro);
            Rifiuta(p, Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0), MotivoRifiuto.CovoEPolizia);
            Avanza(p, 2);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Covo), Is.True);

            int vicino = Confinanti(p, 0)[0];
            double paura = A(p, vicino, 0).Paura(Io), sospetto = p.Fazione(Io).Sospetto;
            Avanza(p, 1);
            Assert.That(A(p, vicino, 0).Paura(Io), Is.GreaterThan(paura), "paura nei confinanti non tuoi");
            Assert.That(p.Fazione(Io).Sospetto, Is.GreaterThan(sospetto), "sospetto");

            // Denuncia contro di te: con il covo vale 10 in piu'.
            Partita senza = Tua();
            foreach (Partita q in new[] { p, senza })
            {
                q.Fazione(Lui).Denaro = 1000;
                q.Fazione(Lui).Tempo = 20;
                Abitante testimone = A(q, 0, 8);
                testimone.Imposta(Grandezza.Sostegno, Lui, 100);
                testimone.Incontra(Lui);
            }

            double primaCon = p.Fazione(Io).Sospetto, primaSenza = senza.Fazione(Io).Sospetto;
            EsitoAzione e1 = p.Esegui(Azione.Denunciare(Lui, A(p, 0, 8).Id));
            EsitoAzione e2 = senza.Esegui(Azione.Denunciare(Lui, A(senza, 0, 8).Id));
            Assume.That(e1.Fatta && e2.Fatta, Is.True, $"{e1.Motivo} {e2.Motivo}");
            Assert.AreEqual(10, (p.Fazione(Io).Sospetto - primaCon) - (senza.Fazione(Io).Sospetto - primaSenza), Tolleranza);
        }

        // --- 2b illuminare ---

        [Test]
        public void Illuminare_AmbientePerSeiSettimane_ViaLeMacerie_MenoPaura()
        {
            Partita p = Tua();
            double ambiente = I(p, 0).Ambiente; // senza macerie
            I(p, 0).ImpostaMacerie(3, true);
            A(p, 0, 0).Imposta(Grandezza.Paura, Lui, 30);
            Fai(p, new Azione(Io, TipoAzione.IlluminareERipulire, 0));
            Assert.AreEqual(1000 - 15, p.Fazione(Io).Denaro);
            Assert.AreEqual(0, I(p, 0).CaselleConMacerie, "macerie sgomberate");
            Assert.AreEqual(ambiente + 10, I(p, 0).Ambiente, Tolleranza, "ambiente +10 e niente macerie");
            Assert.AreEqual(25, A(p, 0, 0).Paura(Lui), Tolleranza, "paura di tutti -5");
            Rifiuta(p, new Azione(Io, TipoAzione.IlluminareERipulire, 0), MotivoRifiuto.GiaIlluminato);
            Rifiuta(p, new Azione(Io, TipoAzione.IlluminareERipulire, 1), MotivoRifiuto.IsolatoNonTuo);
            Avanza(p, 5);
            Assert.That(p.Illuminato(0), Is.True, "ancora alla sesta settimana");
            Avanza(p, 1);
            Assert.That(p.Illuminato(0), Is.False, "spento dopo sei settimane");
            Assert.That(p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.LuciSpente), Is.True);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(new Azione(Io, TipoAzione.IlluminareERipulire, 0)), "si rifa'");
        }

        // --- 2c festa ---

        [Test]
        public void Festa_ServonoTreConTe_UnaOgniSeiSettimane_SostegnoCoesioneEDueLegami()
        {
            Partita p = Tua(seguono: 2);
            Rifiuta(p, new Azione(Io, TipoAzione.FestaDiQuartiere, 0), MotivoRifiuto.PocheConTe);
            Seguono(p, 0, Io, 3, 70);
            double coesione = I(p, 0).Coesione, sostegno = A(p, 0, 9).Sostegno(Io);
            EsitoAzione esito = Fai(p, new Azione(Io, TipoAzione.FestaDiQuartiere, 0));
            Assert.AreEqual(1000 - 40, p.Fazione(Io).Denaro);
            Assert.That(esito.Tiro, Is.Null, "senza uomini della banda niente rischio");
            Assert.AreEqual(10, esito.Coinvolti.Count, "chi ti conosce nell'isolato");
            Assert.AreEqual(sostegno + 6 * p.FattoreTestardaggine(A(p, 0, 9)), A(p, 0, 9).Sostegno(Io), Tolleranza, "+6 con la testardaggine");
            Assert.AreEqual(coesione + 5, I(p, 0).Coesione, Tolleranza);
            Assert.AreEqual(2, Legami(p));
            Rifiuta(p, new Azione(Io, TipoAzione.FestaDiQuartiere, 0), MotivoRifiuto.TroppoPresto);
            Avanza(p, 6);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(new Azione(Io, TipoAzione.FestaDiQuartiere, 0)));
        }

        [Test]
        public void Festa_VengonoIConoscentiSocievoliDeiConfinanti()
        {
            Partita p = Tua();
            int v = Confinanti(p, 0)[0];
            Abitante fuori = A(p, v, 0);
            p.Quartiere.Rete.Collega(A(p, 0, 0).Id, fuori.Id, 8);
            EsitoAzione esito = Fai(p, new Azione(Io, TipoAzione.FestaDiQuartiere, 0));
            Assert.That(esito.Coinvolti, Does.Contain(fuori.Id));
        }

        [Test]
        public void Festa_ConLaBandaLi_ATroviLaRovina_MetaEffettoEPaura()
        {
            int rovinate = 0, riuscite = 0;
            for (int seme = 1; seme <= 30; seme++)
            {
                Partita p = Tua(seme: seme);
                I(p, 0).ImpostaUomini(Lui, 2);
                double sostegno = A(p, 0, 9).Sostegno(Io), paura = A(p, 0, 9).Paura(Lui);
                Anteprima anteprima = p.Anteprima(new Azione(Io, TipoAzione.FestaDiQuartiere, 0));
                Assert.That(anteprima.Tiro?.Tipo, Is.EqualTo(TipoTiro.FestaRovinata));
                Assert.AreEqual(0.5, anteprima.Tiro.Probabilita, Tolleranza);
                EsitoAzione esito = Fai(p, new Azione(Io, TipoAzione.FestaDiQuartiere, 0));
                bool rovinata = p.FattiLavori.Single(f => f.Tipo == TipoFattoLavori.Festa).Rovinata;
                if (rovinata)
                {
                    rovinate++;
                    Assert.AreEqual(sostegno + 3 * p.FattoreTestardaggine(A(p, 0, 9)), A(p, 0, 9).Sostegno(Io), Tolleranza, "meta' effetto");
                    Assert.AreEqual(paura + 5, A(p, 0, 9).Paura(Lui), Tolleranza, "paura +5");
                    Assert.AreEqual(1, Legami(p));
                }
                else
                {
                    riuscite++;
                    Assert.AreEqual(sostegno + 6 * p.FattoreTestardaggine(A(p, 0, 9)), A(p, 0, 9).Sostegno(Io), Tolleranza);
                }
            }

            Assert.That(rovinate, Is.GreaterThan(0));
            Assert.That(riuscite, Is.GreaterThan(0));
        }

        [Test]
        public void Festa_ConLAttivistaRivale_ChiVieneDaDueAncheALui()
        {
            Partita p = Tua(rivale: TipoRivale.AttivistaRivale);
            p.Fazione(Lui).InScena = true;
            double prima = A(p, 0, 9).Sostegno(Lui);
            Fai(p, new Azione(Io, TipoAzione.FestaDiQuartiere, 0));
            Assert.AreEqual(prima + 2, A(p, 0, 9).Sostegno(Lui), Tolleranza);
        }

        // --- 2d volantini ---

        [Test]
        public void Volantini_DueAChiNonStaColRivale_MaiOltreQuaranta_ISocievoliTiConoscono()
        {
            Partita p = Tua(seguono: 0);
            foreach (Abitante a in I(p, 1).Abitanti) a.Imposta(Grandezza.Sostegno, Io, 10);
            A(p, 1, 0).Imposta(Grandezza.Sostegno, Io, 39);
            A(p, 1, 1).Imposta(Grandezza.Sostegno, Io, 40);
            Fai(p, new Azione(Io, TipoAzione.Volantini, 1));
            Assert.AreEqual(1000 - 10, p.Fazione(Io).Denaro);
            Assert.AreEqual(10 + 2 * p.FattoreTestardaggine(A(p, 1, 2)), A(p, 1, 2).Sostegno(Io), Tolleranza);
            Assert.AreEqual(40, A(p, 1, 0).Sostegno(Io), Tolleranza, "mai oltre 40");
            Assert.AreEqual(40, A(p, 1, 1).Sostegno(Io), Tolleranza);
            Assert.That(A(p, 1, 2).Conosce(Io), Is.True, "socievolezza 50: ti conosce");
            Rifiuta(p, new Azione(Io, TipoAzione.Volantini, 1), MotivoRifiuto.TroppoPresto);
            Avanza(p, 3);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(new Azione(Io, TipoAzione.Volantini, 1)));
        }

        // --- 2e collaboratori ---

        [Test]
        public void Collaboratore_SoloMilitanteOChiLavoraPerTe_UnoPerIsolato_AlMassimoUnoOgniDueIsolati()
        {
            Partita p = Tua();
            Rifiuta(p, new Azione(Io, TipoAzione.NominareCollaboratore, A(p, 0, 0).Id), MotivoRifiuto.NonPuoCollaborare);
            A(p, 0, 0).Imposta(Grandezza.Sostegno, Io, 90);
            A(p, 0, 1).Imposta(Grandezza.Sostegno, Io, 90);
            Assert.AreEqual(1, p.CollaboratoriPossibili(Io), "un isolato: uno");
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, A(p, 0, 0).Id));
            Rifiuta(p, new Azione(Io, TipoAzione.NominareCollaboratore, A(p, 0, 1).Id), MotivoRifiuto.GiaCollaboratore);
            I(p, 1).PassaA(Io, p.SettimanaInCorso);
            I(p, 2).PassaA(Io, p.SettimanaInCorso);
            Assert.AreEqual(2, p.CollaboratoriPossibili(Io), "tre isolati: due");
            A(p, 1, 0).Imposta(Grandezza.Sostegno, Io, 90);
            A(p, 2, 0).Imposta(Grandezza.Sostegno, Io, 90);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, A(p, 1, 0).Id));
            Rifiuta(p, new Azione(Io, TipoAzione.NominareCollaboratore, A(p, 2, 0).Id), MotivoRifiuto.TroppiCollaboratori);
        }

        [Test]
        public void Collaboratore_Convince_CostaCinque_SeSmetteLasciaLIncarico()
        {
            Partita p = Tua();
            Abitante lui = A(p, 0, 0);
            lui.Imposta(Grandezza.Sostegno, Io, 90);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, lui.Id, Quanti: (int)OrdineCollaboratore.Convincere));
            Rifiuta(p, new Azione(Io, TipoAzione.OrdineCollaboratore, lui.Id, Quanti: (int)OrdineCollaboratore.Convincere),
                MotivoRifiuto.OrdineGiaDato);
            double s7 = A(p, 0, 7).Sostegno(Io), s8 = A(p, 0, 8).Sostegno(Io);
            int denaro = p.Fazione(Io).Denaro;
            Avanza(p, 1);
            Assert.That(p.FattiLavori.Count(f => f.Tipo == TipoFattoLavori.CollaboratoreHaParlato), Is.EqualTo(2), "due persone");
            Assert.That(A(p, 0, 7).Sostegno(Io), Is.GreaterThan(s7), "i piu' vicini a seguirti (a pari, l'id piu' basso)");
            Assert.That(A(p, 0, 8).Sostegno(Io), Is.GreaterThan(s8));
            Assert.That(p.ContoAffari(Io).Any(v => v.Tipo == TipoVoceAffari.Collaboratore && v.Crediti == -5), Is.True);

            lui.Imposta(Grandezza.Sostegno, Io, 0);
            Avanza(p, 1);
            Assert.That(p.CollaboratoreDi(lui.Id), Is.Null, "non sta piu' con te: lascia");
            Assert.That(p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.CollaboratoreLascia), Is.True);
        }

        [Test]
        public void Collaboratore_SenzaCreditiNonLavora()
        {
            Partita p = Tua();
            Abitante lui = A(p, 0, 0);
            lui.Imposta(Grandezza.Sostegno, Io, 90);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, lui.Id));
            p.Fazione(Io).Denaro = -100; // anche con le entrate della settimana non bastano
            Avanza(p, 1);
            Assert.That(p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.CollaboratoreNonPagato), Is.True);
            Assert.That(p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.CollaboratoreHaParlato), Is.False);
        }

        [Test]
        public void Collaboratore_Difende_PauraDelRivaleGiu_IntimidireAMeta()
        {
            Partita p = Tua();
            Abitante lui = A(p, 0, 0);
            lui.Imposta(Grandezza.Sostegno, Io, 90);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, lui.Id, Quanti: (int)OrdineCollaboratore.Difendere));
            A(p, 0, 5).Imposta(Grandezza.Paura, Lui, 30);
            Avanza(p, 1);
            Assert.That(A(p, 0, 5).Paura(Lui), Is.LessThan(30 - 3 + Tolleranza), "paura del rivale -3");

            Partita senza = Tua();
            foreach (Partita q in new[] { p, senza })
            {
                I(q, 0).ImpostaUomini(Lui, 2);
                q.Fazione(Lui).Tempo = 20;
                q.Fazione(Lui).Denaro = 1000;
            }

            double prima = A(p, 0, 9).Paura(Lui), primaSenza = A(senza, 0, 9).Paura(Lui);
            Assume.That(p.Esegui(Azione.Intimidire(Lui, A(p, 0, 9).Id)).Fatta, Is.True);
            Assume.That(senza.Esegui(Azione.Intimidire(Lui, A(senza, 0, 9).Id)).Fatta, Is.True);
            Assert.AreEqual((A(senza, 0, 9).Paura(Lui) - primaSenza) / 2, A(p, 0, 9).Paura(Lui) - prima, Tolleranza);
        }

        [Test]
        public void Collaboratore_Aiuta_OgniDueSettimane_SoloSeRestanoQuaranta()
        {
            Partita p = Tua();
            Abitante lui = A(p, 0, 0);
            lui.Imposta(Grandezza.Sostegno, Io, 90);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, lui.Id, Quanti: (int)OrdineCollaboratore.Aiutare));
            Settimane(p, 4);
            Assert.AreEqual(2, p.FattiLavori.Count(f => f.Tipo == TipoFattoLavori.CollaboratoreHaAiutato), "ogni 2 settimane");

            Partita povera = Tua();
            Abitante l2 = A(povera, 0, 0);
            l2.Imposta(Grandezza.Sostegno, Io, 90);
            Fai(povera, new Azione(Io, TipoAzione.NominareCollaboratore, l2.Id, Quanti: (int)OrdineCollaboratore.Aiutare));
            povera.Fazione(Io).Denaro = 30; // con le entrate e il collaboratore ~40: dopo l'aiuto ne resterebbero meno di 40
            Avanza(povera, 1);
            Assert.That(povera.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.CollaboratoreHaAiutato), Is.False, "ne resterebbero meno di 40");
        }

        [Test]
        public void Collaboratore_SiRevocaGratis()
        {
            Partita p = Tua();
            Abitante lui = A(p, 0, 0);
            lui.Imposta(Grandezza.Sostegno, Io, 90);
            Fai(p, new Azione(Io, TipoAzione.NominareCollaboratore, lui.Id));
            int tempo = p.Fazione(Io).Tempo;
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.RevocareCollaboratore, lui.Id)).Fatta, Is.True);
            Assert.AreEqual(tempo, p.Fazione(Io).Tempo);
            Assert.That(p.CollaboratoreDi(lui.Id), Is.Null);
        }

        // --- 2f far incontrare ---

        [Test]
        public void FarIncontrare_DueCheTiConoscono_UnaStaConTe_VicineENonSiConoscono_UnaVoltaASettimana()
        {
            Partita p = Tua(seguono: 1);
            int a = A(p, 0, 0).Id, b = A(p, 0, 5).Id, c = A(p, 0, 6).Id;
            Rifiuta(p, new Azione(Io, TipoAzione.FarIncontrare, b, c), MotivoRifiuto.NessunaStaConTe);
            Abitante lontano = p.Quartiere.Abitanti.First(x => x.Isolato != 0 && !Rete.Confinanti(0, x.Isolato));
            lontano.Incontra(Io);
            Rifiuta(p, new Azione(Io, TipoAzione.FarIncontrare, a, lontano.Id), MotivoRifiuto.TroppoLontani);
            Abitante sconosciuto = A(p, Confinanti(p, 0)[0], 0);
            Rifiuta(p, new Azione(Io, TipoAzione.FarIncontrare, a, sconosciuto.Id), MotivoRifiuto.NonTiConoscono);
            Fai(p, new Azione(Io, TipoAzione.FarIncontrare, a, b));
            Assert.That(p.Quartiere.Rete.SiConoscono(a, b), Is.True);
            Rifiuta(p, new Azione(Io, TipoAzione.FarIncontrare, a, c), MotivoRifiuto.GiaFattoIncontrare);
            Avanza(p, 1);
            Rifiuta(p, new Azione(Io, TipoAzione.FarIncontrare, a, b), MotivoRifiuto.SiConosconoGia);
        }

        [Test]
        public void FarIncontrare_AlMassimoOttoConoscenti()
        {
            Partita p = Tua();
            Abitante a = A(p, 0, 0);
            int v = Confinanti(p, 0)[0];
            for (int i = 0; i < 8; i++) p.Quartiere.Rete.Collega(a.Id, A(p, v, i).Id, 100);
            Rifiuta(p, new Azione(Io, TipoAzione.FarIncontrare, a.Id, A(p, 0, 1).Id), MotivoRifiuto.TroppiConoscenti);
        }

        // --- 2g portare via un uomo ---

        [Test]
        public void PortareViaUnUomo_SoloControLaBanda_DoveHaUominiETiSegueQualcuno()
        {
            Partita attivista = Tua(rivale: TipoRivale.AttivistaRivale);
            Rifiuta(attivista, new Azione(Io, TipoAzione.PortareViaUnUomo, 0), MotivoRifiuto.SoloControLaBanda);
            Partita p = Tua(seguono: 0);
            Rifiuta(p, new Azione(Io, TipoAzione.PortareViaUnUomo, 0), MotivoRifiuto.NessunUomoDelRivale);
            I(p, 0).ImpostaUomini(Lui, 2);
            Rifiuta(p, new Azione(Io, TipoAzione.PortareViaUnUomo, 0), MotivoRifiuto.NessunoTiSegue);
            Seguono(p, 0, Io, 1, 70);
            Fai(p, new Azione(Io, TipoAzione.PortareViaUnUomo, 0));
            Assert.AreEqual(1000 - 30, p.Fazione(Io).Denaro);
            Rifiuta(p, new Azione(Io, TipoAzione.PortareViaUnUomo, 0), MotivoRifiuto.TroppoPresto);
            Avanza(p, 4);
            if (I(p, 0).Uomini(Lui) > 0)
                Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(new Azione(Io, TipoAzione.PortareViaUnUomo, 0)), "dopo 4 settimane");
        }

        [Test]
        public void PortareViaUnUomo_RiesceOImboscata()
        {
            int riuscite = 0, imboscate = 0;
            for (int seme = 1; seme <= 30; seme++)
            {
                Partita p = Tua(seme: seme);
                I(p, 0).ImpostaUomini(Lui, 2);
                bool conUomini = seme % 2 == 0;
                if (conUomini) I(p, 0).ImpostaUomini(Io, 1);
                double paura = A(p, 0, 0).Paura(Lui);
                Anteprima anteprima = p.Anteprima(new Azione(Io, TipoAzione.PortareViaUnUomo, 0));
                Assert.That(anteprima.Tiro?.Tipo, Is.EqualTo(TipoTiro.PortareViaUnUomo));
                Assert.AreEqual(0.6, anteprima.Tiro.Probabilita, Tolleranza);
                Fai(p, new Azione(Io, TipoAzione.PortareViaUnUomo, 0));
                if (p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.UomoPortatoVia))
                {
                    riuscite++;
                    Assert.AreEqual(1, I(p, 0).Uomini(Lui));
                    Assert.AreEqual(conUomini ? 1 : 0, p.Fazione(Io).UominiNonAssegnati, "passa con te solo se hai gia' avuto uomini");
                }
                else
                {
                    imboscate++;
                    Assert.AreEqual(2, I(p, 0).Uomini(Lui));
                    if (conUomini) Assert.AreEqual(0, I(p, 0).Uomini(Io), "perdi l'uomo");
                    else Assert.AreEqual(paura + 15, A(p, 0, 0).Paura(Lui), Tolleranza, "paura +15 a chi ti segue");
                }
            }

            Assert.That(riuscite, Is.GreaterThan(imboscate));
            Assert.That(imboscate, Is.GreaterThan(0));
        }

        // --- tutto spento ---

        [Test]
        public void ConLaParte2Spenta_LeAzioniNuoveNonSiPossonoFare()
        {
            Partita p = Tua(SenzaFermento());
            foreach (TipoAzione tipo in new[]
                     {
                         TipoAzione.IlluminareERipulire, TipoAzione.FestaDiQuartiere, TipoAzione.Volantini, TipoAzione.PortareViaUnUomo
                     })
                Rifiuta(p, new Azione(Io, tipo, 0), MotivoRifiuto.BersaglioNonValido);
            Assert.AreNotEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.Costruisci(Io, TipoAzione.CentroSocialeAPagamento, 0)));
        }
    }
}
