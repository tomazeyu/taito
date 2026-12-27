using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Un rivale vivo, parte 2 (docs/PASSO_RIVALE_VIVO.md): sabotare, rinforzi, strappare, sindacato, riparare.</summary>
    public class RivaleVivoParte2Tests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static void Settimana(Partita p, int settimanaInCorso) =>
            typeof(Partita).GetProperty(nameof(Partita.Settimana)).SetValue(p, settimanaInCorso - 1);

        private static ParametriSimulazione Regole(bool sabotare = true) => new ParametriSimulazione
        {
            Bancarotta = false, SettimaneBancarella = 0, SettimanePolizia = 1, CasellePerIsolato = 12, Sabotare = sabotare
        };

        /// <summary>
        /// Tu tieni l'isolato 0 con una bancarella e il rivale l'isolato 1 con una bancarella e un posto di polizia, tutti
        /// pronti; il rivale non agisce da solo.
        /// </summary>
        private static Partita DueBancarelle(ParametriSimulazione par, TipoRivale rivale = TipoRivale.BandaDelMercato)
        {
            Partita p = VuotaCon(par, rivale);
            p.Comportamento = null;
            foreach ((IdFazione chi, int isolato) in new[] { (Io, 0), (Lui, 1) })
            {
                I(p, isolato).PassaA(chi, p.SettimanaInCorso);
                Seguono(p, isolato, chi, PerIsolato, 70);
                p.Fazione(chi).Denaro = 2000;
                p.Fazione(chi).Tempo = 20;
                Assert.That(p.Esegui(Azione.ApriBancarella(chi, isolato)).Fatta, Is.True);
            }

            Assert.That(p.Esegui(Azione.Costruisci(Lui, TipoAzione.PostoDiPolizia, 1)).Fatta, Is.True);
            Avanza(p);
            return p;
        }

        private static void Avanza(Partita p)
        {
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            p.Fazione(Io).Tempo = 20;
            p.Fazione(Lui).Tempo = 20;
        }

        private static Attivita Bancarella(Partita p, IdFazione di) => p.TutteLeAttivita().First(a => a.Di == di);

        // ------------------------------------------------------------------ 2.1 sabotare

        [Test]
        public void Sabotare_LaBancarellaDelRivale_ChiusaFinoAllaRiparazione_SospettoEPaura()
        {
            Partita p = DueBancarelle(Regole(), TipoRivale.AttivistaRivale); // la banda non paga i servizi: il posto sarebbe chiuso
            Attivita sua = Bancarella(p, Lui);
            Assert.That(p.PoliziaPulitaVicino(I(p, 1), Io), Is.True);
            I(p, 1).ImpostaUomini(Io, 2);
            double sospetto = p.Fazione(Io).Sospetto;
            double paura = I(p, 1).Abitanti[0].Paura(Io);
            int tempo = p.Fazione(Io).Tempo;

            EsitoAzione esito = p.Esegui(Azione.SabotaAttivita(Io, 1, sua.Id));

            Assert.That(esito.Fatta, Is.True, esito.Motivo.ToString());
            Assert.That(sua.Sabotata && sua.Chiusa(p.SettimanaInCorso), Is.True);
            Assert.That(p.Fazione(Io).Tempo, Is.EqualTo(tempo - 2));
            // Il posto di polizia del rivale nello stesso isolato e' aperto e pulito: +30, non +15.
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(sospetto + 30).Within(1e-9));
            Assert.That(I(p, 1).Abitanti[0].Paura(Io), Is.EqualTo(paura + 5).Within(1e-9));

            Avanza(p);
            Assert.That(sua.Chiusa(p.SettimanaInCorso), Is.True, "resta chiusa finche' non si ripara");
            Assert.That(p.PuoFare(Azione.RiparaAttivita(Io, 1, sua.Id)), Is.EqualTo(MotivoRifiuto.NienteDaRiparare), "la ripara chi la possiede");
            Assert.That(p.Esegui(Azione.RiparaAttivita(Lui, 1, sua.Id)).Fatta, Is.True);
            Assert.That(sua.Sabotata, Is.False);
        }

        [Test]
        public void Sabotare_SenzaPoliziaVicino_Sospetto15()
        {
            Partita p = DueBancarelle(Regole(), TipoRivale.AttivistaRivale);
            I(p, 1).Edificio(TipoEdificio.Polizia).Incendiato = true; // bruciato: chiuso
            Assert.That(p.PoliziaPulitaVicino(I(p, 1), Io), Is.False);
            I(p, 1).ImpostaUomini(Io, 2);
            double sospetto = p.Fazione(Io).Sospetto;
            Assert.That(p.Esegui(Azione.SabotaAttivita(Io, 1, Bancarella(p, Lui).Id)).Fatta, Is.True);
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(sospetto + 15).Within(1e-9));
        }

        [Test]
        public void Sabotare_IRifiuti_UnUomo_Difeso_TroppoPresto_NienteDaSabotare()
        {
            Partita p = DueBancarelle(Regole());
            Attivita sua = Bancarella(p, Lui);
            Azione sabota = Azione.SabotaAttivita(Io, 1, sua.Id);
            Assert.That(p.PuoFare(sabota), Is.EqualTo(MotivoRifiuto.NessunUomoNellIsolato));
            I(p, 1).ImpostaUomini(Io, 1);
            Assert.That(p.PuoFare(sabota), Is.EqualTo(MotivoRifiuto.UominiInsufficienti));
            I(p, 1).ImpostaUomini(Io, 2);
            Assert.That(p.PuoFare(Azione.SabotaAttivita(Io, 0, Bancarella(p, Io).Id)), Is.EqualTo(MotivoRifiuto.NienteDaSabotare), "non la tua");

            I(p, 1).Difendi(Lui, p.SettimanaInCorso);
            Assert.That(p.PuoFare(sabota), Is.EqualTo(MotivoRifiuto.IsolatoDifeso));

            Partita q = DueBancarelle(Regole());
            I(q, 1).ImpostaUomini(Io, 2);
            Assert.That(q.Esegui(Azione.SabotaAttivita(Io, 1, Bancarella(q, Lui).Id)).Fatta, Is.True);
            Assert.That(q.PuoFare(Azione.SabotaEdificio(Io, 1, TipoEdificio.Polizia)), Is.EqualTo(MotivoRifiuto.TroppoPresto));
            Assert.That(q.ProssimoSabotaggio(Io), Is.EqualTo(q.SettimanaInCorso + 6));
            Settimana(q, q.SettimanaInCorso + 6);
            q.Fazione(Io).Tempo = 20;
            Assert.That(q.PuoFare(Azione.SabotaEdificio(Io, 1, TipoEdificio.Polizia)), Is.EqualTo(MotivoRifiuto.Nessuno));
        }

        [Test]
        public void Riparare_LEdificio_LoRiparaChiTieneLIsolato_SenzaSabotareSoloChiLHaCostruito()
        {
            foreach (bool sabotare in new[] { true, false })
            {
                Partita p = DueBancarelle(Regole(sabotare));
                Edificio posto = I(p, 1).Edificio(TipoEdificio.Polizia);
                posto.Incendiato = true;
                I(p, 1).PassaA(Io, p.SettimanaInCorso);
                Assert.That(p.PuoFare(Azione.RiparaEdificio(Io, 1, TipoEdificio.Polizia)),
                    Is.EqualTo(sabotare ? MotivoRifiuto.Nessuno : MotivoRifiuto.NienteDaRiparare), $"Sabotare {sabotare}: chi tiene");
                Assert.That(p.PuoFare(Azione.RiparaEdificio(Lui, 1, TipoEdificio.Polizia)),
                    Is.EqualTo(sabotare ? MotivoRifiuto.NienteDaRiparare : MotivoRifiuto.Nessuno), $"Sabotare {sabotare}: chi l'ha costruito");
            }
        }

        // ------------------------------------------------------------------ 2.2 rinforzi

        [Test]
        public void Rinforzi_TreUominiOltreIlLimite_PerQuattroSettimane_PoiSeNeVanno()
        {
            Partita p = DueBancarelle(Regole());
            Assert.That(p.PuoFare(Azione.Rinforzi(Io)), Is.EqualTo(MotivoRifiuto.MaiAvutoUomini));
            int limite = p.LimiteUomini(Io);
            p.Fazione(Io).UominiNonAssegnati = limite;
            Assert.That(p.PuoFare(Azione.Reclutare(Io)), Is.EqualTo(MotivoRifiuto.TroppiUomini));
            int denaro = p.Fazione(Io).Denaro;
            double sospetto = p.Fazione(Io).Sospetto;

            Assert.That(p.Esegui(Azione.Rinforzi(Io)).Fatta, Is.True);
            int arrivo = p.SettimanaInCorso;
            Assert.That(p.UominiTotali(Io), Is.EqualTo(limite + 3));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - 80));
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(sospetto + 10).Within(1e-9));
            Assert.That(p.LimiteUomini(Io), Is.EqualTo(limite + 3), "oltre il limite di V138");
            Assert.That(p.RinforziFinoA(Io), Is.EqualTo(arrivo + 3));
            Assert.That(p.PuoFare(Azione.Rinforzi(Io)), Is.EqualTo(MotivoRifiuto.TroppoPresto));

            for (int s = 0; s < 3; s++)
            {
                Avanza(p);
                Assert.That(p.UominiTotali(Io), Is.EqualTo(limite + 3), $"ancora qui alla settimana {p.SettimanaInCorso}");
            }

            Avanza(p);
            Assert.That(p.UominiTotali(Io), Is.EqualTo(limite), "dopo 4 settimane se ne vanno");
            Assert.That(p.UominiDeiRinforzi(Io), Is.EqualTo(0));
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.RinforziSeNeVanno && f.Quanti == 3), Is.True);
            Assert.That(p.ProssimiRinforzi(Io), Is.EqualTo(arrivo + 8));
        }

        // ------------------------------------------------------------------ 2.3 strappare un dipendente

        [Test]
        public void Strappare_IlDipendenteDelRivale_Costa20InPiu_IlFedeleRifiuta()
        {
            ParametriSimulazione par = Regole();
            Partita p = DueBancarelle(par);
            Attivita sua = Bancarella(p, Lui);
            Abitante a = I(p, 1).Abitanti[3], fedele = I(p, 1).Abitanti[4];
            p.Fazione(Lui).Tempo = 20;
            Assert.That(p.Esegui(new Azione(Lui, TipoAzione.Assumere, a.Id, sua.Id)).Fatta, Is.True);
            // La mia bancarella e' nell'isolato 0: per strappare serve un'attivita' mia nello stesso isolato.
            I(p, 1).PassaA(null, p.SettimanaInCorso);
            p.Fazione(Io).Tempo = 20;
            Assert.That(p.Esegui(Azione.ApriBancarella(Io, 1)).Fatta, Is.True);
            Avanza(p);
            Attivita mia = I(p, 1).Attivita.First(x => x.Di == Io);
            a.Imposta(Grandezza.Sostegno, Lui, 59);

            Azione strappa = new Azione(Io, TipoAzione.Assumere, a.Id, mia.Id);
            Assert.That(p.CostoDi(strappa).Denaro, Is.EqualTo(par.CostoStrappare));
            int denaro = p.Fazione(Io).Denaro;
            Assert.That(p.Esegui(strappa).Fatta, Is.True);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - 20));
            Assert.That(a.ImpiegoDi, Is.EqualTo(Io));
            Assert.That(sua.Dipendenti, Has.No.Member(a.Id));
            Assert.That(mia.Dipendenti, Has.Member(a.Id));

            Assert.That(p.Esegui(new Azione(Lui, TipoAzione.Assumere, fedele.Id, sua.Id)).Fatta, Is.True);
            fedele.Imposta(Grandezza.Sostegno, Lui, 60);
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Assumere, fedele.Id, mia.Id)), Is.EqualTo(MotivoRifiuto.FedeleAlPadrone),
                "si vede prima di pagare");
            Assert.That(p.Anteprima(new Azione(Io, TipoAzione.Assumere, fedele.Id, mia.Id)).Possibile, Is.False);
        }

        [Test]
        public void Strappare_Spento_ChiLavoraPerLAltroNonSiAssume()
        {
            ParametriSimulazione par = Regole();
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.StrappareDipendenti)).SetValue(par, false);
            Partita p = DueBancarelle(par);
            Abitante a = I(p, 1).Abitanti[3];
            Assert.That(p.Esegui(new Azione(Lui, TipoAzione.Assumere, a.Id, Bancarella(p, Lui).Id)).Fatta, Is.True);
            I(p, 1).PassaA(null, p.SettimanaInCorso);
            Assert.That(p.Esegui(Azione.ApriBancarella(Io, 1)).Fatta, Is.True);
            Avanza(p);
            Attivita mia = I(p, 1).Attivita.First(x => x.Di == Io);
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Assumere, a.Id, mia.Id)), Is.EqualTo(MotivoRifiuto.LavoraGia));
        }

        // ------------------------------------------------------------------ 2.4 sindacato e scioperi

        [Test]
        public void Sindacato_LaTuaAssembleaDoveIlRivaleHaDipendenti_RancoreVersoDiLui()
        {
            double Rancore(bool acceso)
            {
                ParametriSimulazione par = Regole();
                typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.SindacatoPerTutti)).SetValue(par, acceso);
                Partita p = DueBancarelle(par);
                Abitante dipendente = I(p, 1).Abitanti[9];
                Assert.That(p.Esegui(new Azione(Lui, TipoAzione.Assumere, dipendente.Id, Bancarella(p, Lui).Id)).Fatta, Is.True);
                Abitante viene = I(p, 1).Abitanti[0];
                viene.Imposta(Grandezza.Sostegno, Io, 80);
                viene.Incontra(Io);
                Assert.That(p.Esegui(Azione.Assemblea(Io, 1)).Fatta, Is.True);
                Assert.That(p.Assemblee.Last().Partecipanti, Has.Member(viene.Id));
                return viene.Rancore(Lui);
            }

            Assert.That(Rancore(true), Is.EqualTo(Rancore(false) + new ParametriSimulazione().RancoreSindacato).Within(1e-9));
        }

        [Test]
        public void Sciopero_IlRivaleLoRisolve_LaBandaConUnUomo_LAttivistaPagaOAscolta()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                Partita p = DueBancarelle(Regole(), rivale);
                Attivita sua = Bancarella(p, Lui);
                sua.InSciopero = true;
                p.Fazione(Lui).UominiNonAssegnati = rivale == TipoRivale.BandaDelMercato ? 1 : 0;
                new ComportamentoRivale().Agisci(p);
                AzioneFatta fatta = p.Azioni.Last(a => a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.RisolvereSciopero && a.Fatta);
                Assert.That(sua.InSciopero, Is.False, rivale.ToString());
                if (rivale == TipoRivale.BandaDelMercato) Assert.That(fatta.Azione.Quanti, Is.EqualTo(2), "manda un uomo");
                else Assert.That(fatta.Azione.Quanti, Is.Not.EqualTo(2));
            }
        }

        // ------------------------------------------------------------------ 2.5 la banda usa sabotaggi e rinforzi

        [Test]
        public void Banda_SabotaLaTuaBancarella_DoveHaUomini()
        {
            Partita p = DueBancarelle(Regole());
            I(p, 0).ImpostaUomini(Lui, 4); // prima risponde (punizione, uno spostato), poi sabota con quelli che restano
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.Azioni.Any(a => a.Fatta && a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.Sabotare), Is.True);
            Assert.That(Bancarella(p, Io).Sabotata, Is.True);
        }

        [Test]
        public void Banda_ConIlSospettoAlto_NonSabota()
        {
            Partita p = DueBancarelle(Regole());
            I(p, 0).ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Sospetto = p.Parametri.SospettoMassimoSabotaggioRivale - p.Parametri.SospettoSabotare; // nessuna polizia qui
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.Azioni.Any(a => a.Fatta && a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.Sabotare), Is.False);
        }

        [Test]
        public void Banda_AlLimite_ConUnPianoEICrediti_ChiamaIRinforzi_SenzaCreditiNo()
        {
            foreach (int denaro in new[] { 5000, 50 })
            {
                Partita p = DueBancarelle(Regole());
                p.Fazione(Lui).UominiNonAssegnati = p.LimiteUomini(Lui) - I(p, 1).Uomini(Lui);
                p.Fazione(Lui).Denaro = denaro;
                new ComportamentoRivale().Agisci(p);
                bool chiamati = p.Azioni.Any(a => a.Fatta && a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.Rinforzi);
                Assert.That(chiamati, Is.EqualTo(denaro == 5000), $"{denaro} crediti");
            }
        }

        [Test]
        public void LAttivista_NonSabotaENonChiamaRinforzi()
        {
            Partita p = DueBancarelle(Regole(), TipoRivale.AttivistaRivale);
            I(p, 0).ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Denaro = 5000;
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.Azioni.Any(a => a.Azione.Chi == Lui && (a.Azione.Tipo == TipoAzione.Sabotare || a.Azione.Tipo == TipoAzione.Rinforzi)),
                Is.False);
        }
    }
}
