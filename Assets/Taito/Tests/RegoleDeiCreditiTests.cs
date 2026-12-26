using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Regole dei crediti: congedare un uomo (1) e contributi di chi ti segue (2) [inventate per il gioco].</summary>
    public class RegoleDeiCreditiTests
    {
        private static Partita Pronta(ParametriSimulazione parametri = null)
        {
            Partita p = VuotaCon(parametri ?? new ParametriSimulazione(), TipoRivale.AttivistaRivale);
            p.Comportamento = null; // il rivale resta fermo: i suoi crediti cambiano solo con lo scatto
            return p;
        }

        // ---------------------------------------------------------------- 1. congedo

        [Test]
        public void Congedare_UnUomoLibero_GratisSubitoENonPassaAlRivale()
        {
            Partita p = Pronta();
            p.Fazione(Io).UominiNonAssegnati = 2;
            int tempo = p.Fazione(Io).Tempo, denaro = p.Fazione(Io).Denaro, delRivale = p.UominiTotali(Lui);

            EsitoAzione esito = p.Esegui(Azione.Congedare(Io));

            Assert.That(esito.Fatta, Is.True);
            Assert.That(p.Fazione(Io).UominiNonAssegnati, Is.EqualTo(1));
            Assert.That(p.Fazione(Io).Tempo, Is.EqualTo(tempo), "0 tempo");
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro), "0 crediti, e non ne rende");
            Assert.That(p.UominiTotali(Lui), Is.EqualTo(delRivale), "non passa al rivale");

            // Dallo scatto di questa settimana si paga un uomo solo.
            PrevisioneCrediti previsione = p.PrevisioneCrediti(Io);
            Assert.That(previsione.Uomini, Is.EqualTo(1));
            p.AvanzaScatto();
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro + p.Parametri.CreditiLavoro - p.Parametri.StipendioUomo));
        }

        [Test]
        public void Congedare_NessunUomoLibero_Rifiutata_QuelliNegliIsolatiSiRitiranoPrima()
        {
            Partita p = Pronta();
            p.Quartiere.Isolati[3].ImpostaUomini(Io, 2);
            Assert.That(p.PuoFare(Azione.Congedare(Io)), Is.EqualTo(MotivoRifiuto.UominiInsufficienti));
            Assert.That(p.Esegui(Azione.Congedare(Io)).Fatta, Is.False);
            Assert.That(p.Quartiere.Isolati[3].Uomini(Io), Is.EqualTo(2));

            // Ritirati con l'azione che c'e' gia', diventano liberi e si possono congedare.
            Assert.That(p.Esegui(Azione.Presidiare(Io, 3, Azione.NonAssegnati, 1)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.Congedare(Io)).Fatta, Is.True);
            Assert.That(p.UominiTotali(Io), Is.EqualTo(1));
        }

        [Test]
        public void Congedare_RegolaSpenta_Rifiutata()
        {
            Partita p = Pronta(new ParametriSimulazione { CongedoPossibile = false });
            p.Fazione(Io).UominiNonAssegnati = 2;
            Assert.That(p.PuoFare(Azione.Congedare(Io)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
            Assert.That(p.Fazione(Io).UominiNonAssegnati, Is.EqualTo(2));
        }

        // ---------------------------------------------------------------- 2. contributi

        /// <summary>
        /// Isolato 1 tuo: 3 ti seguono, 2 si piegano (contribuisce). Isolato 2 tuo: 2 e 2, pari (no). Isolato 3 tuo
        /// senza nessuno (no). Isolato 5 del rivale: 4 lo seguono (contribuisce, a lui).
        /// </summary>
        private static void Prepara(Partita p)
        {
            foreach (Isolato i in p.Quartiere.Isolati) i.PassaA(null);
            p.Quartiere.Isolati[1].PassaA(Io);
            Seguono(p, 1, Io, 3);
            for (int k = 3; k < 5; k++) p.Quartiere.Isolati[1].Abitanti[k].Imposta(Grandezza.Paura, Io, 80);
            p.Quartiere.Isolati[2].PassaA(Io);
            Seguono(p, 2, Io, 2);
            for (int k = 2; k < 4; k++) p.Quartiere.Isolati[2].Abitanti[k].Imposta(Grandezza.Paura, Io, 80);
            p.Quartiere.Isolati[3].PassaA(Io);
            p.Quartiere.Isolati[5].PassaA(Lui);
            Seguono(p, 5, Lui, 4);
        }

        [Test]
        public void Contributi_PerIsolatoConPiuSeguaciChePiegati_PariNiente_ATeEAlRivale()
        {
            Partita p = Pronta();
            Prepara(p);
            int mio = p.Fazione(Io).Denaro, suo = p.Fazione(Lui).Denaro;
            PrevisioneCrediti io = p.PrevisioneCrediti(Io), lui = p.PrevisioneCrediti(Lui);
            Assert.That(io.IsolatiCheContribuiscono, Is.EqualTo(1), "1 si', 2 pari no, 3 vuoto no");
            Assert.That(io.Contributi, Is.EqualTo(p.Parametri.CreditiContributo));
            Assert.That(lui.IsolatiCheContribuiscono, Is.EqualTo(1));

            p.AvanzaScatto();
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(io.DenaroDopo));
            Assert.That(p.Fazione(Lui).Denaro, Is.EqualTo(lui.DenaroDopo));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(mio + p.Parametri.CreditiLavoro + p.Parametri.CreditiContributo));
            Assert.That(p.Fazione(Lui).Denaro, Is.EqualTo(suo + p.Parametri.CreditiLavoro + p.Parametri.CreditiContributo));
        }

        [Test]
        public void Contributi_PrimaDegliStipendi()
        {
            // 0 crediti e 1 uomo: lavoro 10 + contributo 5 pagano lo stipendio; l'uomo resta.
            Partita p = Pronta();
            Prepara(p);
            p.Fazione(Io).Denaro = 0;
            p.Fazione(Io).UominiNonAssegnati = 3; // 15 di stipendi: senza il contributo uno non sarebbe pagato
            p.AvanzaScatto();
            Assert.That(p.UominiTotali(Io), Is.EqualTo(3));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(p.Parametri.CreditiLavoro + p.Parametri.CreditiContributo - 3 * p.Parametri.StipendioUomo));
        }

        [Test]
        public void Contributi_IsolatoPersoNelloStessoScatto_ContaLaSituazioneDiInizioScatto()
        {
            // L'isolato 1 e' tuo a inizio scatto (3 ti seguono) ma gli altri 7 seguono il rivale, che arriva al 70% e
            // lo prende in questo scatto. Il contributo di questo scatto arriva lo stesso, come il pizzo.
            Partita p = Pronta();
            Prepara(p);
            for (int k = 3; k < PerIsolato; k++)
            {
                p.Quartiere.Isolati[1].Abitanti[k].Imposta(Grandezza.Paura, Io, 0);
                p.Quartiere.Isolati[1].Abitanti[k].Imposta(Grandezza.Sostegno, Lui, 100);
            }
            int mio = p.Fazione(Io).Denaro;
            PrevisioneCrediti io = p.PrevisioneCrediti(Io);
            Assert.That(io.IsolatiCheContribuiscono, Is.EqualTo(1));

            p.AvanzaScatto();
            Assert.That(p.Quartiere.Isolati[1].TenutoDa, Is.Not.EqualTo(Io), "perso in questo scatto");
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(mio + p.Parametri.CreditiLavoro + p.Parametri.CreditiContributo));
            Assert.That(p.Quartiere.Isolati[1].TenutoDa, Is.EqualTo(Lui));
            Assert.That(p.PrevisioneCrediti(Io).IsolatiCheContribuiscono, Is.EqualTo(0), "dal prossimo scatto niente");
        }

        [Test]
        public void Contributi_RegolaSpenta_Niente()
        {
            Partita p = Pronta(new ParametriSimulazione { CreditiContributo = 0 });
            Prepara(p);
            int mio = p.Fazione(Io).Denaro;
            Assert.That(p.PrevisioneCrediti(Io).Contributi, Is.EqualTo(0));
            p.AvanzaScatto();
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(mio + p.Parametri.CreditiLavoro));
        }

        [Test]
        public void Contributi_LaBandaCheTieneConLaPaura_Niente()
        {
            Partita p = Pronta();
            foreach (Isolato i in p.Quartiere.Isolati) i.PassaA(null);
            p.Quartiere.Isolati[4].PassaA(Io);
            Temono(p, 4, Io, 8);
            Seguono(p, 4, Io, 1);
            Assert.That(p.PrevisioneCrediti(Io).IsolatiCheContribuiscono, Is.EqualTo(0));
        }
    }
}
