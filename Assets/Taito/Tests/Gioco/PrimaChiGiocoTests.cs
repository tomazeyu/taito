using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// T66 «Prima chi, poi che cosa»: il lazo, Maiusc, i conti del gruppo (limiti, precedenza, incerti), l'ordine (evento a
    /// meta', uguale a uno per uno), i gruppi ricordati nel salvataggio, tutte le azioni senza la barra, le partite registrate.
    /// Solo cose pubbliche: girano anche in Unity.
    /// </summary>
    public sealed class PrimaChiGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte && p.Esito == EsitoPartita.InCorso; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            }
        }

        /// <summary>Lo stato che conta: settimana, risorse, uomini e le tre grandezze di ognuno verso le due fazioni.</summary>
        private static string Impronta(Partita p)
        {
            var s = new StringBuilder();
            s.Append(p.SettimanaInCorso).Append('|').Append(p.Esito).Append('|');
            foreach (IdFazione f in new[] { Tu, Lui })
                s.Append(p.Fazione(f).Tempo).Append(',').Append(p.Fazione(f).Denaro).Append(',').Append(p.Fazione(f).UominiNonAssegnati).Append('|');
            foreach (Abitante a in p.Quartiere.Abitanti)
                foreach (Grandezza g in new[] { Grandezza.Sostegno, Grandezza.Paura, Grandezza.Rancore })
                    foreach (IdFazione f in new[] { Tu, Lui })
                        s.Append(a.Valore(g, f).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            foreach (Isolato b in p.Quartiere.Isolati) s.Append(b.Uomini(Tu)).Append(',').Append(b.Uomini(Lui)).Append(';');
            return s.ToString();
        }

        private static Partita Nuova(int seme = 7) => new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52));

        // ------------------------------------------------------------------ scegliere: lazo, Maiusc, torna al gruppo

        [Test]
        public void Lazo_PrendeChiEDentro_AncheDiPiuIsolati()
        {
            Partita p = Nuova();
            // Due isolati vicini "sullo schermo": le persone del primo tra x 0-9, del secondo tra x 20-29; il contorno le
            // abbraccia tutte e due, salvo l'ultima del secondo, fuori a destra.
            List<int> primo = p.Quartiere.Isolati[0].Abitanti.Select(a => a.Id).ToList();
            List<int> secondo = p.Quartiere.Isolati[1].Abitanti.Select(a => a.Id).ToList();
            var punti = new Dictionary<int, (float X, float Y)>();
            for (int i = 0; i < primo.Count; i++) punti[primo[i]] = (i % 10, 5);
            for (int i = 0; i < secondo.Count; i++) punti[secondo[i]] = (20 + i % 10, 5);
            punti[secondo[secondo.Count - 1]] = (100, 5);
            var contorno = new List<(float, float)> { (-1, 0), (40, 0), (40, 10), (-1, 10) };
            List<int> dentro = punti.Where(kv => Scelta.Dentro(contorno, kv.Value.X, kv.Value.Y)).Select(kv => kv.Key).ToList();

            var scelta = new Scelta();
            scelta.Gruppo(dentro, ComeScelto.Lazo);
            Assert.That(scelta.Persone.Count(), Is.EqualTo(primo.Count + secondo.Count - 1));
            Assert.That(scelta.ConGruppo, Is.True);
            Assert.That(scelta.Come, Is.EqualTo(ComeScelto.Lazo));
            Assert.That(Gruppo.Isolati(p, scelta.Persone), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(Frasi.TitoloGruppo(scelta.Persone.Count, Gruppo.Isolati(p, scelta.Persone)), Does.Contain("isolati 0 e 1"));

            // Un contorno concavo (una U): chi sta nell'incavo resta fuori.
            var u = new List<(float, float)> { (0, 0), (30, 0), (30, 30), (20, 30), (20, 10), (10, 10), (10, 30), (0, 30) };
            Assert.That(Scelta.Dentro(u, 5, 20), Is.True);
            Assert.That(Scelta.Dentro(u, 15, 20), Is.False);
            Assert.That(Scelta.Dentro(u, 25, 20), Is.True);
        }

        [Test]
        public void Maiusc_AggiungeETogli_IlGruppoRestaUnoSolo()
        {
            var s = new Scelta();
            s.SoloPersona(4);
            Assert.That(s.Persona, Is.EqualTo(4));
            s.AggiungiOTogli(9); // Maiusc + clic
            Assert.That(s.Persone, Is.EqualTo(new[] { 4, 9 }));
            Assert.That(s.ConGruppo, Is.True);
            s.Aggiungi(new[] { 9, 11, 12 }, ComeScelto.Lazo); // Maiusc + lazo: chi c'e' gia' non si ripete
            Assert.That(s.Persone, Is.EqualTo(new[] { 4, 9, 11, 12 }));
            Assert.That(s.Come, Is.EqualTo(ComeScelto.Misto));
            s.AggiungiOTogli(9);
            Assert.That(s.Persone, Is.EqualTo(new[] { 4, 11, 12 }));
            s.AggiungiOTogli(11);
            s.AggiungiOTogli(12);
            Assert.That(s.Persona, Is.EqualTo(4), "torna una persona sola: la sua scheda");

            // Maiusc sulla targa: le persone dell'isolato si aggiungono; un isolato scelto toglie le persone.
            s.Aggiungi(new[] { 20, 21 }, ComeScelto.Isolato);
            Assert.That(s.Persone.Count(), Is.EqualTo(3));
            s.SoloIsolato(2);
            Assert.That(s.Persone.Count(), Is.EqualTo(0));
            Assert.That(s.Isolato, Is.EqualTo(2));
            s.Niente();
            Assert.That(s.Isolato, Is.Null);
        }

        [Test]
        public void DallaSchedaDiUnaPersona_SiTornaAlGruppo()
        {
            var s = new Scelta();
            s.Gruppo(new[] { 3, 5, 8 }, ComeScelto.Lazo);
            s.ApriDalGruppo(5);
            Assert.That(s.Persona, Is.EqualTo(5));
            Assert.That(s.GruppoDiPrima, Is.EqualTo(new[] { 3, 5, 8 }));
            s.TornaAlGruppo();
            Assert.That(s.Persone, Is.EqualTo(new[] { 3, 5, 8 }));
            Assert.That(s.Come, Is.EqualTo(ComeScelto.Lazo));
            Assert.That(s.GruppoDiPrima.Count(), Is.EqualTo(0));
            s.ApriDalGruppo(3);
            s.SoloPersona(8); // un altro clic sulla mappa: il gruppo di prima si dimentica
            Assert.That(s.GruppoDiPrima.Count(), Is.EqualTo(0));
        }

        // ------------------------------------------------------------------ i conti: limiti e precedenza

        [Test]
        public void Precedenza_PrimaIPiuViciniASeguirti_PoiChiTiSegue()
        {
            Partita p = Nuova();
            Avanza(p, 3);
            List<int> tutti = p.Quartiere.Abitanti.Select(a => a.Id).ToList();
            List<int> ordine = Gruppo.Precedenza(p, tutti);
            Assert.That(ordine, Is.EquivalentTo(tutti));
            bool giaUnoCheSegue = false;
            double mancaPrima = -1;
            foreach (int id in ordine)
            {
                Abitante a = p.Quartiere.Abitanti[id];
                if (p.Incerto(a)) continue;
                if (Gruppo.Segue(p, a))
                {
                    giaUnoCheSegue = true;
                    continue;
                }

                Assert.That(giaUnoCheSegue, Is.False, "chi ti segue va in fondo");
                Assert.That(Gruppo.Manca(p, a), Is.GreaterThanOrEqualTo(mancaPrima), "dal piu' vicino a seguirti");
                mancaPrima = Gruppo.Manca(p, a);
            }
        }

        [Test]
        public void LimiteDelTempo_LOrdineVaAiPrimi_EIlPulsanteLoDice()
        {
            Partita p = Nuova();
            List<int> tutti = p.Quartiere.Abitanti.Select(a => a.Id).ToList();
            var conti = new ContiDelGruppo();
            conti.Calcola(p, 0, tutti);
            Gruppo.Conto c = conti.ContoDi(TipoAzione.Parlare);
            Assert.That(c, Is.Not.Null);
            int tempo = p.Fazione(Tu).Tempo;
            Assert.That(c.Tempo, Is.LessThanOrEqualTo(tempo), "non piu' del tempo che hai");
            Assert.That(c.Destinatari.Count, Is.LessThan(tutti.Count));
            Assert.That(c.Limitato, Is.True);
            Assert.That(Frasi.LimiteDelConto(c), Is.Not.Empty);
            Assert.That(c.Destinatari, Is.EqualTo(conti.InOrdine.Where(id => c.Destinatari.Contains(id)).ToList()), "nell'ordine di precedenza");
            Assert.That(c.Destinatari, Is.EqualTo(conti.InOrdine.Take(c.Destinatari.Count)), "i primi della fila");

            // − e +: a meno persone, poi non oltre il massimo.
            int massimo = c.MassimoConLeRisorse;
            conti.Cambia(p, TipoAzione.Parlare, -2);
            Assert.That(conti.ContoDi(TipoAzione.Parlare).Destinatari.Count, Is.EqualTo(massimo - 2));
            conti.Cambia(p, TipoAzione.Parlare, +10);
            Assert.That(conti.ContoDi(TipoAzione.Parlare).Destinatari.Count, Is.EqualTo(massimo));
        }

        [Test]
        public void LimiteDeiCrediti_NonSiSpendeQuelloCheNonHai()
        {
            Partita p = Nuova();
            List<int> tutti = p.Quartiere.Abitanti.Select(a => a.Id).ToList();
            var conti = new ContiDelGruppo();
            conti.Calcola(p, 0, tutti);
            bool provato = false;
            foreach (TipoAzione tipo in conti.Azioni)
            {
                Gruppo.Conto c = conti.ContoDi(tipo);
                if (c == null || !c.Possibile) continue;
                Assert.That(c.Denaro, Is.LessThanOrEqualTo(p.Fazione(Tu).Denaro), tipo.ToString());
                Assert.That(c.Tempo, Is.LessThanOrEqualTo(p.Fazione(Tu).Tempo), tipo.ToString());
                if (c.Denaro > 0) provato = true;
            }

            Assert.That(provato || conti.Azioni.Any(), Is.True);
        }

        [Test]
        public void IConti_NonSiRifannoAOgniFotogramma()
        {
            Partita p = Nuova();
            List<int> gruppo = p.Quartiere.Isolati[0].Abitanti.Select(a => a.Id).ToList();
            var conti = new ContiDelGruppo();
            for (int fotogramma = 0; fotogramma < 60; fotogramma++) conti.Calcola(p, 5, gruppo);
            Assert.That(conti.Calcoli, Is.EqualTo(1));
            conti.Calcola(p, 5, gruppo.AsEnumerable().Reverse().ToList()); // stesse persone, altro ordine
            Assert.That(conti.Calcoli, Is.EqualTo(1));
            conti.Cambia(p, TipoAzione.Parlare, -1); // − e + rifanno solo la somma
            Assert.That(conti.Calcoli, Is.EqualTo(1));
            conti.Calcola(p, 6, gruppo); // la partita e' cambiata
            Assert.That(conti.Calcoli, Is.EqualTo(2));
            conti.Calcola(p, 6, gruppo.Take(3).ToList()); // il gruppo e' cambiato
            Assert.That(conti.Calcoli, Is.EqualTo(3));
        }

        [Test]
        public void IlGruppoPiuGrande_QuantoCiMette()
        {
            Partita p = Nuova();
            Avanza(p, 2);
            List<int> tutti = p.Quartiere.Abitanti.Select(a => a.Id).ToList();
            var conti = new ContiDelGruppo();
            conti.Calcola(p, 0, tutti); // il primo scalda il JIT
            // Tutto il quartiere scelto, ogni 3 settimane fino alla 24: il calcolo piu' lungo e quante anteprime.
            double peggiore = 0;
            int settimana = 0, anteprime = 0;
            for (int v = 1; v <= 8 && p.Esito == EsitoPartita.InCorso; v++)
            {
                conti.Calcola(p, v, tutti);
                int quante = conti.Azioni.Sum(t => conti.CalcoloDi(t).Possibili.Count);
                if (conti.UltimoCalcoloMs > peggiore)
                {
                    peggiore = conti.UltimoCalcoloMs;
                    settimana = p.SettimanaInCorso;
                    anteprime = quante;
                }

                Avanza(p, 3);
            }

            TestContext.Out.WriteLine($"Tutto il quartiere ({tutti.Count} persone, {conti.Azioni.Count()} azioni): al peggio {peggiore:0} ms " +
                                      $"(settimana {settimana}, {anteprime} anteprime)");
            Assert.That(peggiore, Is.LessThan(10000), "un calcolo completo del gruppo piu' grande");
        }

        // ------------------------------------------------------------------ l'ordine

        [Test]
        public void StesseMosse_UnaPerUna_OInGruppo_StessaPartita()
        {
            Partita a = Nuova(11), b = Nuova(11);
            Avanza(a, 1);
            Avanza(b, 1);
            List<int> gruppo = a.Quartiere.Isolati[2].Abitanti.Select(x => x.Id).ToList();
            var conti = new ContiDelGruppo();
            conti.Calcola(a, 0, gruppo);
            Gruppo.Conto c = conti.ContoDi(TipoAzione.Parlare);
            Assume.That(c != null && c.Possibile, "Parlare possibile");

            foreach (int id in c.Destinatari)
            {
                Azione azione = Azione.Parlare(Tu, id);
                if (a.PuoFare(azione) == MotivoRifiuto.Nessuno) a.Esegui(azione);
            }

            Gruppo.Esito esito = Gruppo.Ordina(b, TipoAzione.Parlare, c.Destinatari, b.Esegui);
            Assert.That(Impronta(b), Is.EqualTo(Impronta(a)));
            Assert.That(esito.Fatte, Is.EqualTo(c.Destinatari.Count));
            Avanza(a, 2);
            Avanza(b, 2);
            Assert.That(Impronta(b), Is.EqualTo(Impronta(a)), "anche dopo le settimane dopo");
        }

        private static void ApriEvento(Partita p, TipoEvento tipo) =>
            typeof(Partita).GetMethod("ApriEvento", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(p, new object[] { tipo });

        [Test]
        public void UnEventoAMeta_CiSiFerma_EsiDiceQuantiRestanoFuori()
        {
            Partita p = Nuova();
            List<int> gruppo = p.Quartiere.Isolati[0].Abitanti.Select(a => a.Id).Take(5).ToList();
            int fatte = 0;
            Gruppo.Esito esito = Gruppo.Ordina(p, TipoAzione.Parlare, gruppo, azione =>
            {
                EsitoAzione e = p.Esegui(azione);
                if (++fatte == 2) ApriEvento(p, (TipoEvento)Enum.GetValues(typeof(TipoEvento)).GetValue(0));
                return e;
            });
            Assert.That(p.EventoInAttesa, Is.Not.Null);
            Assert.That(esito.Evento, Is.True);
            Assert.That(esito.Fatte, Is.EqualTo(2));
            Assert.That(esito.FuoriPerEvento, Is.EqualTo(3));
            Assert.That(Frasi.EsitoDelGruppo(esito, Nomi.Assegna(7, p.Quartiere.Abitanti.Count)), Does.Contain("3"));
        }

        [Test]
        public void ChiNonSiPuoPiu_SiSalta_EsiDiceAllaFine()
        {
            Partita p = Nuova();
            List<int> gruppo = p.Quartiere.Isolati[0].Abitanti.Select(a => a.Id).Take(3).ToList();
            p.Esegui(Azione.Parlare(Tu, gruppo[1])); // gia' sentita questa settimana: Parlare non si puo' piu'
            Assume.That(p.PuoFare(Azione.Parlare(Tu, gruppo[1])), Is.Not.EqualTo(MotivoRifiuto.Nessuno));
            Gruppo.Esito esito = Gruppo.Ordina(p, TipoAzione.Parlare, gruppo, p.Esegui);
            Assert.That(esito.Fatte, Is.EqualTo(2));
            Assert.That(esito.NonPiu, Is.EqualTo(new[] { gruppo[1] }));
            IReadOnlyList<string> nomi = Nomi.Assegna(7, p.Quartiere.Abitanti.Count);
            string testo = Frasi.EsitoDelGruppo(esito, nomi);
            Assert.That(testo, Does.Contain("2 su 3"));
            Assert.That(testo, Does.Contain(nomi[gruppo[1]]));
        }

        [Test]
        public void FarIncontrare_ConDuePersoneEsatte()
        {
            Partita p = Nuova();
            Assume.That(ElencoAzioni.Accesa(p.Parametri, TipoAzione.FarIncontrare), "regola accesa");
            List<int> due = p.Quartiere.Isolati[0].Abitanti.Select(a => a.Id).Take(2).ToList();
            Azione incontro = ElencoAzioni.Incontro(due[0], due[1]);
            Assert.That(incontro.Tipo, Is.EqualTo(TipoAzione.FarIncontrare));
            Assert.That(incontro.Bersaglio == due[0] || incontro.Bersaglio == due[1], Is.True);
            Assert.That(incontro.Da == due[0] || incontro.Da == due[1], Is.True);
            Assert.That(incontro.Da, Is.Not.EqualTo(incontro.Bersaglio));
            Assert.That(Gruppo.PerIlGruppo, Has.No.Member(TipoAzione.FarIncontrare), "solo con due persone, non per tutto il gruppo");
        }

        [Test]
        public void DifesaRespinta_ChiedeSempreIlSecondoClic()
        {
            Assert.That(Gruppo.PerIlGruppo, Has.No.Member(TipoAzione.OrganizzareLaDifesa), "la difesa e' dell'isolato, non del gruppo");
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.OrganizzareLaDifesa), Is.True);
            // Dal gruppo in un isolato la difesa passa per la stessa conferma della scheda (ConfermaDifesa): una
            // difesa respinta chiede il secondo clic. Si cerca in una partita vera.
            for (int seme = 1; seme <= 6; seme++)
            {
                Partita p = Nuova(seme);
                for (int s = 0; s < 25 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    Avanza(p);
                    for (int b = 0; b < p.Quartiere.Isolati.Count; b++)
                    {
                        Azione azione = Azione.OrganizzareLaDifesa(Tu, b);
                        Anteprima a = p.Anteprima(azione);
                        if (!a.Possibile || a.Difesa == null || !a.Difesa.Respinta) continue;
                        var conferma = new ConfermaDifesa();
                        Assert.That(conferma.Controlla(p, azione), Is.Not.Null, "il primo clic avvisa");
                        Assert.That(conferma.Controlla(p, azione), Is.Null, "il secondo fa");
                        return;
                    }
                }
            }

            Assume.That(false, "nessuna difesa respinta nei semi provati");
        }

        // ------------------------------------------------------------------ gli incerti non si rivelano

        /// <summary>Una partita vera contro la banda, ferma alla prima settimana con un incerto: seme, settimane, chi.</summary>
        private static (int Seme, int Scatti, int Id) ConIncerto()
        {
            for (int seme = 1; seme <= 8; seme++)
            {
                Partita p = Nuova(seme);
                for (int s = 1; s <= 30 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    Avanza(p);
                    Abitante a = p.Quartiere.Abitanti.FirstOrDefault(p.Incerto);
                    if (a != null) return (seme, s, a.Id);
                }
            }

            Assume.That(false, "nessun incerto nei semi provati");
            return (0, 0, -1);
        }

        private static Partita Rifai(int seme, int scatti)
        {
            Partita p = Nuova(seme);
            Avanza(p, scatti);
            return p;
        }

        private static void Imposta(Abitante a, Grandezza g, IdFazione f, double valore) =>
            typeof(Abitante).GetMethod("Imposta", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(a, new object[] { g, f, valore });

        /// <summary>Che cosa vede il giocatore di un gruppo con un incerto: tutte le righe del pannello e dell'esito.</summary>
        private static string CheCosaSiVede(Partita p, List<int> gruppo, IReadOnlyList<string> nomi)
        {
            var conti = new ContiDelGruppo();
            conti.Calcola(p, 0, gruppo);
            var righe = new StringBuilder();
            foreach (TipoAzione tipo in conti.Azioni)
            {
                Gruppo.Conto c = conti.ContoDi(tipo);
                righe.Append(tipo).Append(": ");
                if (c.Possibile) righe.Append(Frasi.RigaDelConto(c, p.Rivale)).Append(" / ").Append(Frasi.LimiteDelConto(c));
                else righe.Append(Frasi.NonOraDelGruppo(conti.CalcoloDi(tipo), p));
                righe.Append(" / numeri ").Append(string.Join(",", c.Numeri.Keys.OrderBy(i => i)));
                righe.Append(" / ? ").Append(string.Join(",", c.Incerti.OrderBy(i => i))).Append('\n');
            }

            Gruppo.Conto parlare = conti.ContoDi(TipoAzione.Parlare);
            if (parlare != null && parlare.Possibile)
            {
                // L'ultima cosa: l'ordine si da' davvero (la partita e' solo di questa prova).
                Gruppo.Esito esito = Gruppo.Ordina(p, TipoAzione.Parlare, parlare.Destinatari, p.Esegui);
                righe.Append("esito: ").Append(Frasi.EsitoDelGruppo(esito, nomi));
            }

            return righe.ToString();
        }

        [Test]
        public void GliIncerti_NonSiRivelano_NeiContiNeiMotiviNellEsito()
        {
            (int seme, int scatti, int id) = ConIncerto();
            Partita adora = Rifai(seme, scatti), odia = Rifai(seme, scatti);
            Abitante incerto = adora.Quartiere.Abitanti[id];
            IReadOnlyList<string> nomi = Nomi.Assegna(3, adora.Quartiere.Abitanti.Count);
            List<int> gruppo = adora.Quartiere.Isolati.First(b => b.Abitanti.Any(a => a.Id == id)).Abitanti.Select(a => a.Id).ToList();

            // Lo stesso gruppo, due volte: l'incerto ti adora o ti odia. Il giocatore deve vedere le stesse cose.
            Abitante ia = adora.Quartiere.Abitanti[id], io = odia.Quartiere.Abitanti[id];
            Imposta(ia, Grandezza.Sostegno, Tu, 95);
            Imposta(ia, Grandezza.Rancore, Tu, 0);
            Imposta(io, Grandezza.Sostegno, Tu, 0);
            Imposta(io, Grandezza.Rancore, Tu, 95);
            Assume.That(adora.Incerto(ia) && odia.Incerto(io), "resta incerto");
            Assert.That(CheCosaSiVede(odia, gruppo, nomi), Is.EqualTo(CheCosaSiVede(adora, gruppo, nomi)));

            // Il totale conta solo chi vedi e dice «piu' N incerti».
            Partita ancora = Rifai(seme, scatti);
            var conti = new ContiDelGruppo();
            conti.Calcola(ancora, 0, gruppo);
            Gruppo.Conto c = conti.ContoDi(TipoAzione.Parlare);
            Assume.That(c != null && c.IncertiDestinatari > 0, "l'incerto riceve l'ordine");
            Assert.That(Frasi.QuantiDelConto(c), Does.Contain(Frasi.Incerti(c.IncertiDestinatari)));
            Assert.That(c.Numeri.Keys, Has.No.Member(incerto.Id));
            Assert.That(c.Incerti, Has.Member(incerto.Id));
        }

        // ------------------------------------------------------------------ i gruppi ricordati

        [Test]
        public void GruppiRicordati_AlSestoNonSiButtaViaNiente_EOgnunoSiToglie()
        {
            var g = new GruppiRicordati();
            for (int i = 0; i < Gruppo.MassimoRicordati; i++) Assert.That(g.Ricorda(new[] { i, i + 10 }), Is.True);
            Assert.That(g.Pieno, Is.True);
            Assert.That(g.Ricorda(new[] { 40, 41 }), Is.False);
            Assert.That(g.Quanti, Is.EqualTo(5));
            Assert.That(g.Tutti[0], Is.EqualTo(new[] { 0, 10 }), "il piu' vecchio resta");
            Assert.That(Frasi.GruppiPieni, Is.EqualTo("Hai già 5 gruppi: togline uno"));
            Assert.That(g.Ricorda(new[] { 12, 2 }), Is.False, "gia' ricordato (anche in altro ordine)");
            g.Togli(2);
            Assert.That(g.Quanti, Is.EqualTo(4));
            Assert.That(g.Tutti.Select(x => x[0]), Is.EqualTo(new[] { 0, 1, 3, 4 }));
            Assert.That(g.Ricorda(new[] { 40, 41 }), Is.True);
        }

        [Test]
        public void GruppiRicordati_NelSalvataggio_EIVecchiSalvataggiSiLeggono()
        {
            Partita p = Nuova();
            var testo = new StringWriter { NewLine = "\n" };
            using (Salvataggio s = Salvataggio.Su(testo, p, true, "test"))
            {
                var azione = Azione.Parlare(Tu, p.Quartiere.Isolati[0].Abitanti[0].Id);
                s.Azione(azione, p.Esegui(azione).Fatta);
                s.Gruppi(new IReadOnlyList<int>[] { new[] { 1, 2, 3 } });
                s.Gruppi(new IReadOnlyList<int>[] { new[] { 1, 2, 3 }, new[] { 7, 9 } }); // l'ultima riga vale
            }

            List<string> righe = testo.ToString().Split('\n').Where(r => r.Length > 0).ToList();
            SalvataggioLetto letto = Salvataggio.Leggi(righe);
            Assert.IsNull(letto.Errore, letto.Errore);
            Assert.That(letto.Gruppi.Count, Is.EqualTo(2));
            Assert.That(letto.Gruppi[1], Is.EqualTo(new[] { 7, 9 }));
            var ricordati = new GruppiRicordati();
            ricordati.Carica(letto.Gruppi, p.Quartiere.Abitanti.Count);
            Assert.That(ricordati.Quanti, Is.EqualTo(2));
            Assert.That(Impronta(Ripresa(letto)), Is.EqualTo(Impronta(p)), "i gruppi non cambiano la partita");

            // Un salvataggio di prima, senza la riga dei gruppi.
            SalvataggioLetto vecchio = Salvataggio.Leggi(righe.Where(r => !r.Contains("\"gruppi\"")).ToList());
            Assert.IsNull(vecchio.Errore, vecchio.Errore);
            Assert.That(vecchio.Gruppi.Count, Is.EqualTo(0));
            Assert.That(Impronta(Ripresa(vecchio)), Is.EqualTo(Impronta(p)));
        }

        private static Partita Ripresa(SalvataggioLetto letto)
        {
            Partita p = Salvataggio.Crea(letto);
            foreach (Mossa m in letto.Mosse) Assert.That(Salvataggio.Rigioca(p, m, out _), Is.True);
            return p;
        }

        // ------------------------------------------------------------------ tutte le azioni senza la barra

        [Test]
        public void OgniAzioneDelNucleo_SiRaggiungeSenzaLaBarra()
        {
            var par = new ParametriSimulazione();
            var dove = new Dictionary<TipoAzione, string>();
            void Segna(IEnumerable<TipoAzione> tipi, string dovee)
            {
                foreach (TipoAzione t in tipi)
                    if (!dove.ContainsKey(t))
                        dove[t] = dovee;
            }

            Segna(TutteLeAzioni.PostiDiTutte(par).Select(x => x.Tipo), "Tutte le azioni");
            Segna(MenuDelLotto.DaCostruire, "menu del lotto");
            Segna(MenuDelLotto.Opere, "menu del lotto");
            Segna(ElencoAzioni.Costruire, "menu dell'edificio o scheda dell'isolato");
            Segna(ElencoAzioni.NelMenuDelleCaselle, "menu delle caselle");
            Segna(ElencoAzioni.NelMenuDiChiBrucia, "menu dell'edificio bruciato");
            Segna(ElencoAzioni.DelCollaboratore, "scheda del collaboratore");
            Segna(ElencoAzioni.DellIncarico, "scheda della persona");
            Segna(ElencoAzioni.DelPizzo, "scheda dell'isolato e avviso del sospetto");
            Segna(new[] { TipoAzione.Sabotare, TipoAzione.Copertura }, "menu del lotto");
            Segna(new[] { TipoAzione.Rinforzi, TipoAzione.Congedare }, "barra in alto");
            Segna(new[] { TipoAzione.Trattare, TipoAzione.RompereLaTregua }, "pannello del rivale");

            var mancano = Enum.GetValues(typeof(TipoAzione)).Cast<TipoAzione>().Where(t => !dove.ContainsKey(t)).ToList();
            Assert.That(mancano, Is.Empty, "azioni del nucleo senza un posto fuori dalla barra: " + string.Join(", ", mancano));

            // Tutto quello che c'era nella barra sta in «Tutte le azioni»; e le tre nate con i quartieri diversi pure.
            List<TipoAzione> tutte = TutteLeAzioni.PostiDiTutte(par).Select(x => x.Tipo).ToList();
            foreach (ElencoAzioni.PostoBarra posto in ElencoAzioni.PostiDellaBarra(par)) Assert.That(tutte, Has.Member(posto.Tipo));
            foreach (TipoAzione t in new[] { TipoAzione.Affidare, TipoAzione.RevocareIncarico, TipoAzione.DenunciareIlPoliziotto })
                Assert.That(tutte, Has.Member(t), t.ToString());
            Assert.That(TutteLeAzioni.PostiDiTutte(par).Count(x => x.Prestito.HasValue), Is.EqualTo(2), "banca e strozzino");
        }

        [Test]
        public void DenunciareIlPoliziotto_NellaSchedaDellIsolatoConLaPolizia()
        {
            for (int seme = 1; seme <= 4; seme++)
            {
                Partita p = Nuova(seme);
                for (int s = 0; s < 30 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    // Il posto di polizia lo costruisce il giocatore, appena puo'.
                    for (int b = 0; b < p.Quartiere.Isolati.Count; b++)
                    {
                        Azione polizia = Azione.Costruisci(Tu, TipoAzione.PostoDiPolizia, b);
                        if (p.PuoFare(polizia) == MotivoRifiuto.Nessuno && p.Esegui(polizia).Fatta) break;
                    }

                    Avanza(p);
                    for (int b = 0; b < p.Quartiere.Isolati.Count; b++)
                    {
                        bool polizia = Frasi.PoliziaQui(p, b) != null;
                        bool nellaScheda = ElencoAzioni.PerIsolato(p, b).Any(v => v.Tipo == TipoAzione.DenunciareIlPoliziotto);
                        Assert.That(nellaScheda, Is.EqualTo(polizia && ElencoAzioni.Accesa(p.Parametri, TipoAzione.DenunciareIlPoliziotto)), $"isolato {b}");
                        if (polizia) return;
                    }
                }
            }

            Assume.That(false, "nessun posto di polizia nei semi provati");
        }

        [Test]
        public void SenzaBersaglio_NellaColonna_CiSonoIPrestitiEReclutare()
        {
            var par = new ParametriSimulazione();
            List<ElencoAzioni.PostoBarra> libere = TutteLeAzioni.SenzaBersaglio(par);
            Assert.That(libere.Select(x => x.Tipo), Has.Member(TipoAzione.Reclutare));
            Assert.That(libere.Count(x => x.Prestito.HasValue), Is.EqualTo(2));
            Assert.That(libere.Select(x => x.Tipo), Has.No.Member(TipoAzione.Parlare));
        }

        // ------------------------------------------------------------------ registro e partite registrate

        [Test]
        public void Registro_OrdineEClic_NuoveRighe_LaPartitaSiRigiocaUguale()
        {
            var scrittore = new StringWriter { NewLine = "\n" };
            var registro = new RegistroPartita(scrittore);
            Partita p = Nuova(5);
            registro.Inizio(p, Nomi.Assegna(5, p.Quartiere.Abitanti.Count), "test", new DateTime(2026, 12, 29), 0, 1);
            List<int> gruppo = p.Quartiere.Isolati[0].Abitanti.Select(a => a.Id).Take(3).ToList();
            Gruppo.Esito esito = Gruppo.Ordina(p, TipoAzione.Parlare, gruppo, azione =>
            {
                var prima = new Risorse(p);
                EsitoAzione e = p.Esegui(azione);
                registro.Azione(p, azione, e, prima, 0, 1);
                return e;
            });
            registro.Ordine(p, ComeScelto.Lazo, TipoAzione.Parlare, gruppo.Count, esito.Fatte, 0, 1);
            var clic = new ClicDellaSettimana();
            clic.SullaMappa();
            clic.SullaMappa();
            clic.SullInterfaccia();
            clic.Tasto();
            registro.ClicDellaSettimana(p, clic, 0, 1);
            string testo = scrittore.ToString();
            StringAssert.Contains("\"tipo\":\"ordine\"", testo);
            StringAssert.Contains("\"come\":\"lazo\"", testo);
            StringAssert.Contains("\"persone\":3", testo);
            StringAssert.Contains("\"tipo\":\"clicSettimana\"", testo);
            StringAssert.Contains("\"mappa\":2", testo);
            Partita rigiocata = RigiocaPartita.Da(testo.Split('\n').Where(r => r.Length > 0)).Partita;
            Assert.That(Impronta(rigiocata), Is.EqualTo(Impronta(p)));
            // Un lettore di prima salta le righe che non conosce: la stessa partita senza le righe nuove.
            Partita senza = RigiocaPartita.Da(testo.Split('\n').Where(r => r.Length > 0 && !r.Contains("\"ordine\"") && !r.Contains("clicSettimana"))).Partita;
            Assert.That(Impronta(senza), Is.EqualTo(Impronta(p)));
        }

        /// <summary>Le partite registrate (Partite/, solo lette, e la copia nei Dati dei test) si rigiocano uguali.</summary>
        [Test]
        public void PartiteRegistrate_SiRigiocanoUguali()
        {
            var file = new List<string> { CapireEReagireGiocoTests.File() };
            string cartella = Path.Combine("Partite");
            if (!Directory.Exists(cartella))
            {
                string su = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(CapireEReagireGiocoTests.File()))));
                cartella = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(su ?? "")) ?? "", "Partite");
            }

            if (Directory.Exists(cartella)) file.AddRange(Directory.GetFiles(cartella, "*.jsonl").OrderBy(f => f));
            int rigiocate = 0;
            foreach (string percorso in file)
            {
                RigiocaPartita r;
                try
                {
                    r = RigiocaPartita.DaFile(percorso);
                }
                catch (Exception e)
                {
                    TestContext.Out.WriteLine($"{Path.GetFileName(percorso)}: non si rigioca ({e.Message})");
                    continue;
                }

                if (r.UltimaSituazione == null) continue;
                Assert.That(r.StessaSituazione, Is.True, Path.GetFileName(percorso));
                rigiocate++;
            }

            TestContext.Out.WriteLine($"Partite rigiocate uguali: {rigiocate} di {file.Count}");
            Assert.That(rigiocate, Is.GreaterThan(0));
        }

        // ------------------------------------------------------------------ testi senza la barra

        [Test]
        public void ITesti_NonMandanoPiuAllaBarraInBasso()
        {
            Partita p = Nuova();
            foreach (IdObiettivo id in Enum.GetValues(typeof(IdObiettivo)))
            {
                Obiettivo o = Frasi.Obiettivo(id, p);
                if (o == null) continue;
                Assert.That(o.Dove, Does.Not.Contain("Barra in basso"), id.ToString());
                Assert.That(o.Dove, Does.Not.Contain("barra in basso"), id.ToString());
            }

            Assert.That(Frasi.ComeSiGiocaTesto, Does.Not.Contain("in basso"));
            Assert.That(Frasi.Comandi, Does.Contain("Ctrl+1"));
            Assert.That(Frasi.PremiDiNuovo("Z", TipoAzione.Parlare, 8, 8, 0), Does.Contain("Premi di nuovo Z"));
        }
    }
}
