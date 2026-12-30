using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Lo scatto settimanale. L'ordine delle fasi e' quello di docs/REGOLE_PRIMO_PEZZO.md §10.
    public sealed partial class Partita
    {
        /// <summary>Fa passare una settimana. Tutti reagiscono alle posizioni di inizio settimana.</summary>
        public void AvanzaScatto()
        {
            if (Esito != EsitoPartita.InCorso)
                throw new InvalidOperationException("La partita e' finita.");
            if (EventoInAttesa != null)
                throw new InvalidOperationException("Prima si sceglie che cosa fare per l'evento.");

            // Durante lo scatto Settimana vale ancora quella di prima: si chiude la SettimanaInCorso.
            QuoteInVigore();
            Posizione[] inizio = Posizioni();

            // Quartiere vivo: il giudizio guarda chi tiene l'isolato e la qualita' di inizio scatto.
            var tenuti = new IdFazione?[Quartiere.Isolati.Count];
            foreach (Isolato isolato in Quartiere.Isolati) tenuti[isolato.Id] = isolato.TenutoDa;
            double?[] meriti = MeritiAllInizio();
            bool[] pizzoPagato = PizzoPagatoAllInizio(inizio);
            List<VoceAffari>[] conti = { ContoAffari(IdFazione.Giocatore), ContoAffari(IdFazione.Rivale) }; // fermento 1

            Passaparola(inizio);
            DiffondiSostegno(inizio);
            CalaPaura();
            PauraDellaPolizia();
            PresidioEPizzo(inizio);
            Giudizio(tenuti, meriti);
            VoceDelParco(tenuti, meriti);
            QuoteLimitiEScuola(tenuti);
            int[] contributi = { Contributi(IdFazione.Giocatore, inizio), Contributi(IdFazione.Rivale, inizio) };
            ControllaArrestoDelRivale();
            AssestaRancore(inizio, tenuti, meriti);

            // Prima del calo settimanale: chi tocca 100 e' preso.
            bool arrestato = Fazione(IdFazione.Giocatore).Sospetto >= Parametri.SospettoArresto;

            bool rovesciato = Rivolte(Posizioni());
            SiUnisceUnIsolato(); // T71, solo senza scadenza: prima di guardare chi tiene che cosa
            AggiornaIsolati(Posizioni());
            RinforziCheSeNeVanno(); // rivale vivo 2.2: prima degli stipendi, non pagano la settimana dopo
            GliInformatori(); // rivale vivo 3: il tiro della settimana, con un generatore suo
            LaTregua(); // rivale vivo 4: finisce alla sua ultima settimana o a 5 isolati
            bool[] nonPagati = Stipendi(contributi, conti);
            UominiOltreIlLimite(); // fermento 5a
            Ricarica();
            AssestaLaQualita(pizzoPagato);
            LaGenteSiAbitua(); // T71, solo senza scadenza
            if (Parametri.Attivita) AttivitaNelloScatto(pizzoPagato, tenuti);
            if (Parametri.Lavori) LavoriNelloScatto(tenuti); // fermento 2
            ContaLeSettimaneAperte();
            AggiornaLeRichieste();
            bool[] edificiNonPagati = Mantenimento();
            foreach (Fazione fazione in _fazioni)
            {
                int i = (int)fazione.Id;
                bool nonPagato = nonPagati[i] | edificiNonPagati[i];
                if (conti[i].Count > 0) nonPagato |= PagaGliAffari(fazione, conti[i]);
                ContaLaBancarotta(fazione, nonPagato);
            }

            BancarottaDelRivale(); // rivale vivo 5: l'imprenditore perde l'ultima attivita'

            CollaboratoriAlLavoro(); // fermento 2e, dopo i pagamenti
            IncarichiAlLavoro(); // T61, dopo i pagamenti
            SituazioniNelloScatto(); // fermento 4: la corruzione

            Settimana++;
            Contagi(); // fermento 4
            AggiornaAmbienti();
            Inaugurazioni();
            OpereInaugurate(); // rivale vivo 6
            InauguraIlCampo(); // fermento 2a
            Vota(); // fermento 4: le elezioni a meta' partita
            Esito = ControllaFine(arrestato, rovesciato, Posizioni());
            if (Esito != EsitoPartita.InCorso) return;
            ITraguardi(); // T71, solo senza scadenza
            IlRivaleSiRiorganizza(); // T71, solo senza scadenza

            ApriEventi();
            _turnoDelRivale = true;
            if (EventoInAttesa == null) TurnoDelRivale();
        }

        private Posizione[] Posizioni()
        {
            var posizioni = new Posizione[Quartiere.Abitanti.Count];
            for (int i = 0; i < posizioni.Length; i++)
                posizioni[i] = PosizioneDi(Quartiere.Abitanti[i]);
            return posizioni;
        }

        /// <summary>§3.1.1: ti conosce chi ha un conoscente che sta con te. I divisi tacciono (V12).</summary>
        private void Passaparola(Posizione[] inizio)
        {
            foreach (Abitante abitante in Quartiere.Abitanti)
                foreach (int conoscente in Quartiere.Rete.Conoscenti(abitante.Id))
                    foreach (Fazione fazione in _fazioni)
                        if (inizio[conoscente].SegueOSiPiega(fazione.Id)) // fermento 1c: chi lavora soltanto non ne parla
                            abitante.Incontra(fazione.Id);
        }

        /// <summary>§2.1, V10: contagio con almeno due conoscenti, calo per chi non ne ha nessuno.</summary>
        private void DiffondiSostegno(Posizione[] inizio)
        {
            var aumenti = new double[2];
            foreach (Abitante abitante in Quartiere.Abitanti)
            {
                foreach (Fazione fazione in _fazioni)
                {
                    int seguaci = 0;
                    double spinta = 0;
                    Abitante piuAscoltato = null;
                    foreach (int id in Quartiere.Rete.Conoscenti(abitante.Id))
                    {
                        if (!inizio[id].Segue(fazione.Id)) continue;
                        Abitante conoscente = Quartiere.Abitanti[id];
                        seguaci++;
                        spinta += Parametri.ContagioPerConoscente * (0.5 + conoscente.Socievolezza / 100.0) * QuotaVoceDa(abitante, conoscente); // T62
                        if (piuAscoltato == null || conoscente.Socievolezza > piuAscoltato.Socievolezza)
                            piuAscoltato = conoscente;
                    }

                    double variazione = 0;
                    if (seguaci >= Parametri.ConoscentiPerContagio)
                    {
                        double coesione = Quartiere.Isolati[abitante.Isolato].Coesione;
                        spinta *= FattoreTestardaggine(abitante) * (0.5 + coesione / 100.0);
                        variazione = Varia(abitante, fazione.Id, Grandezza.Sostegno,
                            Math.Min(spinta, ContagioMassimo), Causa.Contagio, piuAscoltato.Id);
                    }
                    else if (seguaci == 0)
                    {
                        Varia(abitante, fazione.Id, Grandezza.Sostegno, -Parametri.CaloSostegno, Causa.NessunConoscenteCheSegue);
                    }

                    aumenti[(int)fazione.Id] = variazione;
                }

                if (!RivaleCheConvince) continue;

                // §4.3: due attivisti si contendono le stesse idee.
                foreach (Fazione fazione in _fazioni)
                {
                    double aumentoAltro = aumenti[(int)Altra(fazione.Id)];
                    if (aumentoAltro > 0)
                        Varia(abitante, fazione.Id, Grandezza.Sostegno,
                            -aumentoAltro * Parametri.QuotaIdeeInConcorrenza, Causa.IdeeInConcorrenza);
                }
            }
        }

        /// <summary>§2.2: senza uomini nell'isolato la paura cala.</summary>
        private void CalaPaura()
        {
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Fazione fazione in _fazioni)
                {
                    if (isolato.Uomini(fazione.Id) > 0) continue;
                    foreach (Abitante abitante in isolato.Abitanti)
                        Varia(abitante, fazione.Id, Grandezza.Paura, -Parametri.CaloPaura, Causa.NessunUomoNellIsolato);
                }
        }

        /// <summary>§3.3, effetti settimanali di B2 (V11) e B4 su paura, sospetto e denaro.</summary>
        private void PresidioEPizzo(Posizione[] inizio)
        {
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Fazione fazione in _fazioni)
                {
                    int uomini = isolato.Uomini(fazione.Id);
                    if (uomini > 0)
                    {
                        fazione.Sospetto = Math.Min(100, fazione.Sospetto + Parametri.SospettoPresidio);
                        foreach (Abitante abitante in isolato.Abitanti)
                        {
                            double paura = Parametri.PauraPerUomo * uomini
                                * (0.5 + abitante.Prudenza / 100.0) * (1.5 - isolato.Coesione / 100.0);
                            if (fazione.Id == IdFazione.Rivale && isolato.FabbricaChiusaFinoA >= SettimanaInCorso)
                                paura *= Parametri.MoltiplicatorePauraFabbrica; // V46
                            Varia(abitante, fazione.Id, Grandezza.Paura, paura, Causa.Presidio);
                        }
                    }

                    fazione.Denaro += PaganoIlPizzo(isolato, fazione.Id, inizio) * Parametri.CreditiPizzo;
                }
        }

        private static bool PagaIlPizzo(Isolato isolato, IdFazione fazione, Posizione posizione) =>
            isolato.PizzoAttivo && RendeIlPizzo(isolato, fazione, posizione);

        /// <summary>B4: paga chi si piega alla fazione in un isolato suo; chi la segue no.</summary>
        private static bool RendeIlPizzo(Isolato isolato, IdFazione fazione, Posizione posizione) =>
            isolato.TenutoDa == fazione && posizione.SiPiega(fazione);

        /// <summary>V20: il rancore si sposta di una quota verso il livello di fondo.</summary>
        private void AssestaRancore(Posizione[] inizio, IdFazione?[] tenuti, double?[] meriti)
        {
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Fazione fazione in _fazioni)
                {
                    bool presidiato = isolato.Uomini(fazione.Id) > 0;
                    double pizzo = Parametri.FondoRancorePizzo
                        * (1 - Parametri.RiduzioneRancoreRicchezza * isolato.Ricchezza / 100.0); // V19
                    double daQuota = FondoRancoreDellaQuota(isolato, fazione.Id, tenuti); // parte 3

                    foreach (Abitante abitante in isolato.Abitanti)
                    {
                        Posizione posizione = inizio[abitante.Id];
                        double daPresidio = presidiato && posizione.SiPiega(fazione.Id) ? Parametri.FondoRancorePresidio : 0;
                        double daPizzo = PagaIlPizzo(isolato, fazione.Id, posizione) ? pizzo : 0;
                        double daLavoro = FondoRancoreDelLavoro(abitante, fazione.Id); // fermento 1e
                        double fondo = daQuota > 0 ? daPresidio + daPizzo + daQuota : daPresidio + daPizzo;
                        fondo += daLavoro;
                        double somma = fondo; // le parti che salgono, prima della mensa
                        double mensa = RiduzioneRancoreMensa(isolato, fazione.Id, tenuti); // fermento 2a
                        if (mensa > 0) fondo = Math.Max(0, fondo - mensa);
                        double passo = (fondo - abitante.Rancore(fazione.Id)) * Parametri.QuotaRancoreASettimana;

                        if (passo < 0)
                        {
                            Varia(abitante, fazione.Id, Grandezza.Rancore, passo, Causa.RancoreCheSiSmorza);
                        }
                        else if (passo > 0)
                        {
                            // Se sale, ogni causa prende la sua parte del fondo.
                            Varia(abitante, fazione.Id, Grandezza.Rancore, passo * daPresidio / somma, Causa.Presidio);
                            Varia(abitante, fazione.Id, Grandezza.Rancore, passo * daPizzo / somma, Causa.Pizzo);
                            if (daQuota > 0) Varia(abitante, fazione.Id, Grandezza.Rancore, passo * daQuota / somma, Causa.Quota);
                            if (daLavoro > 0) Varia(abitante, fazione.Id, Grandezza.Rancore, passo * daLavoro / somma, Causa.Lavoro);
                        }

                        // Quartiere vivo: il merito sposta il fondo verso chi tiene l'isolato (mai sotto 0), con la sua causa.
                        if (tenuti[isolato.Id] != fazione.Id || meriti[isolato.Id] == null) continue;
                        double fondoConMerito = Math.Max(0, fondo + FondoRancoreDalMerito(meriti[isolato.Id].Value));
                        double daMerito = (fondoConMerito - fondo) * Parametri.QuotaRancoreASettimana;
                        if (daMerito != 0) Varia(abitante, fazione.Id, Grandezza.Rancore, daMerito, Causa.Merito);
                    }
                }
        }

        /// <summary>§5.2: rivolte negli isolati tenuti con la paura. Vero se tocca l'isolato di casa del giocatore.</summary>
        private bool Rivolte(Posizione[] posizioni)
        {
            bool rovesciato = false;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.TenutoDa == null) continue;
                IdFazione id = isolato.TenutoDa.Value;
                Conta(isolato, id, posizioni, out int seguaci, out int piegati);
                if (piegati <= seguaci) continue; // V13

                int oltreSoglia = 0;
                foreach (Abitante abitante in isolato.Abitanti)
                    if (abitante.Rancore(id) > abitante.Prudenza) oltreSoglia++;
                if (oltreSoglia * 100 <= isolato.Abitanti.Count * Parametri.PercentualeRivolta) continue;

                foreach (Abitante abitante in isolato.Abitanti)
                    Varia(abitante, id, Grandezza.Paura, -abitante.Paura(id), Causa.Rivolta);
                isolato.ImpostaUomini(id, 0);
                isolato.PassaA(null, SettimanaInCorso);
                isolato.ChiudiA(id, SettimanaInCorso + Parametri.DurataRivolta);

                if (isolato.Id != Fazione(id).IsolatoDiPartenza) continue;
                if (id == IdFazione.Giocatore) rovesciato = true;
                else EsceDiScena(Fazione(id));
            }

            return rovesciato;
        }

        /// <summary>§2: un isolato si prende al 60% e si perde sotto il 40%.</summary>
        private void AggiornaIsolati(Posizione[] posizioni)
        {
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                int abitanti = isolato.Abitanti.Count;
                IdFazione? nuovo = null;
                if (ProtettoPer(isolato, out IdFazione protetto)) // rivale vivo 4: lo scambio protegge per 6 settimane
                {
                    isolato.PassaA(protetto, SettimanaInCorso);
                    continue;
                }

                foreach (Fazione fazione in _fazioni)
                {
                    if (isolato.ChiusoA(fazione.Id, SettimanaInCorso)) continue; // V14
                    Conta(isolato, fazione.Id, posizioni, out int seguaci, out int piegati, out int lavorano);
                    int conLei = (seguaci + piegati + lavorano) * 100;

                    // Chi arriva al 60% lo prende anche se l'altro e' ancora al 40% esatto.
                    if (conLei >= abitanti * Parametri.PercentualeConquista)
                    {
                        nuovo = fazione.Id;
                        break;
                    }

                    if (isolato.TenutoDa == fazione.Id && conLei >= abitanti * Parametri.PercentualePerdita)
                        nuovo = fazione.Id;
                }

                isolato.PassaA(nuovo, SettimanaInCorso);
            }
        }

        /// <summary>§3.1, V15, V16: lavoro, stipendi, uomini che se ne vanno.</summary>
        /// <param name="contributi">Regole dei crediti, 2: i contributi di ogni fazione, contati a inizio scatto.</param>
        /// <param name="conti">Fermento 1: il conto degli affari, contato a inizio scatto; qui entrano le entrate.</param>
        /// <returns>Le fazioni che non hanno pagato tutti gli uomini.</returns>
        private bool[] Stipendi(int[] contributi, List<VoceAffari>[] conti)
        {
            var nonPagati = new bool[2];
            foreach (Fazione fazione in _fazioni)
            {
                if (!fazione.InScena) continue;
                fazione.Denaro += Parametri.CreditiLavoro + contributi[(int)fazione.Id] + Entrate(conti[(int)fazione.Id]);
                int uomini = UominiTotali(fazione.Id);
                int pagati = StipendiPagabili(fazione.Denaro, uomini);
                fazione.Denaro -= pagati * Parametri.StipendioUomo;
                fazione.Spende(VoceSpesa.Uomini, pagati * Parametri.StipendioUomo); // rivale vivo 6
                nonPagati[(int)fazione.Id] = pagati < uomini;
            }

            foreach (Fazione fazione in _fazioni)
            {
                if (!nonPagati[(int)fazione.Id]) continue;
                PerdeUnUomo(fazione);

                Fazione altra = Fazione(Altra(fazione.Id));
                if (altra.InScena && UominiTotali(altra.Id) > 0 && altra.Denaro >= Parametri.StipendioUomo
                    && !OltreIlLimite(altra.Id, 1)) // fermento 5a
                    altra.UominiNonAssegnati++;
            }

            return nonPagati;
        }

        /// <summary>V15: prima tra i non assegnati, poi dall'isolato con piu' uomini. Falso se non ne ha.</summary>
        private bool PerdeUnUomo(Fazione fazione)
        {
            if (UominiTotali(fazione.Id) == 0) return false;
            if (fazione.UominiNonAssegnati > 0)
            {
                fazione.UominiNonAssegnati--;
                return true;
            }

            Isolato conPiuUomini = Quartiere.Isolati[0];
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.Uomini(fazione.Id) > conPiuUomini.Uomini(fazione.Id)) conPiuUomini = isolato;
            conPiuUomini.ImpostaUomini(fazione.Id, conPiuUomini.Uomini(fazione.Id) - 1);
            return true;
        }

        /// <summary>§3.1: il sospetto cala, il tempo si azzera e si ricarica.</summary>
        private void Ricarica()
        {
            foreach (Fazione fazione in _fazioni)
            {
                fazione.Sospetto = Math.Max(0, fazione.Sospetto - Parametri.CaloSospetto);
                int tempo = fazione.Id == IdFazione.Rivale ? Impostazioni.TempoRivale : Parametri.TempoSettimanale;
                fazione.Tempo = fazione.InScena ? tempo : 0;
            }
        }

        /// <summary>§5: prima le sconfitte, poi la vittoria, poi la fine della durata.</summary>
        private EsitoPartita ControllaFine(bool arrestato, bool rovesciato, Posizione[] posizioni)
        {
            foreach (Fazione fazione in _fazioni)
            {
                if (!fazione.InScena) continue;

                bool nessuno = !Array.Exists(posizioni, posizione => posizione.StaCon(fazione.Id));
                fazione.SettimaneSenzaNessuno =
                    nessuno && Settimana >= Parametri.PrimaSettimanaAbbandono ? fazione.SettimaneSenzaNessuno + 1 : 0;

                if (fazione.Id == IdFazione.Rivale && fazione.SettimaneSenzaNessuno >= Parametri.SettimanePerAbbandono)
                {
                    EsceDiScena(fazione);
                    continue;
                }

                fazione.SettimaneInVantaggio =
                    IsolatiTenuti(fazione.Id) >= IsolatiDaTenere ? fazione.SettimaneInVantaggio + 1 : 0;
            }

            ContaIlRivale(); // T71, solo senza scadenza: se lascia il quartiere, se domina

            Fazione giocatore = Fazione(IdFazione.Giocatore);
            if (arrestato) return EsitoPartita.Arrestato;
            if (rovesciato) return EsitoPartita.RovesciatoDaUnaRivolta;
            if (giocatore.SettimaneSenzaNessuno >= Parametri.SettimanePerAbbandono) return EsitoPartita.Abbandonato;
            if (Parametri.Bancarotta && giocatore.SettimaneSenzaPagare >= Parametri.SettimaneBancarotta) return EsitoPartita.Bancarotta;
            if (Fazione(IdFazione.Rivale).SettimaneInVantaggio >= Parametri.SettimanePerVittoria || IlRivaleDomina) return EsitoPartita.BattutoDalRivale;
            if (giocatore.SettimaneInVantaggio >= Parametri.SettimanePerVittoria)
                return Impostazioni.SenzaScadenza ? EsitoPartita.QuartiereConquistato : EsitoPartita.VittoriaPerControllo;
            if (Impostazioni.SenzaScadenza) return EsitoPartita.InCorso; // T71
            if (Settimana < Impostazioni.Durata) return EsitoPartita.InCorso;

            int miei = IsolatiTenuti(IdFazione.Giocatore);
            return miei >= Parametri.IsolatiMinimiAllaFine && miei > IsolatiTenuti(IdFazione.Rivale)
                ? EsitoPartita.VittoriaAllaFine
                : EsitoPartita.SconfittaAllaFine;
        }

        /// <summary>§4.1, V18: il rivale perde uomini e isolati e non conta piu' per le posizioni.</summary>
        private void EsceDiScena(Fazione fazione)
        {
            fazione.InScena = false;
            fazione.Tempo = 0;
            fazione.UominiNonAssegnati = 0;
            fazione.SettimaneInVantaggio = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                isolato.ImpostaUomini(fazione.Id, 0);
                if (isolato.TenutoDa == fazione.Id) isolato.PassaA(null, SettimanaInCorso);
            }
        }

        private static void Conta(Isolato isolato, IdFazione fazione, Posizione[] posizioni, out int seguaci, out int piegati) =>
            Conta(isolato, fazione, posizioni, out seguaci, out piegati, out _);

        /// <summary>Fermento 1c: chi lavora per la fazione conta a parte (per il 60% e il 40%, non per le rivolte).</summary>
        private static void Conta(Isolato isolato, IdFazione fazione, Posizione[] posizioni, out int seguaci, out int piegati, out int lavorano)
        {
            seguaci = 0;
            piegati = 0;
            lavorano = 0;
            foreach (Abitante abitante in isolato.Abitanti)
            {
                if (posizioni[abitante.Id].Segue(fazione)) seguaci++;
                else if (posizioni[abitante.Id].SiPiega(fazione)) piegati++;
                else if (posizioni[abitante.Id].LavoraPer(fazione)) lavorano++;
            }
        }
    }
}
