using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Quartiere vivo, primo pezzo: qualita' della vita, giudizio della gente e parco.
    // Con QualitaEMerito, PizzoImpoverisce e ParcoPossibile spenti niente di qui cambia la partita.
    public sealed partial class Partita
    {
        /// <summary>Salute al suo fondo e qualita' alla presa per gli isolati gia' tenuti: senza novita' la salute non si muove.</summary>
        internal void PreparaLaQualita()
        {
            AggiornaAmbienti();
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                isolato.Salute = FondoSalute(isolato);
                if (isolato.TenutoDa != null) isolato.QualitaAllaPresa = isolato.Qualita;
            }
        }

        /// <summary>L'ambiente cambia subito quando un parco e' pronto: qui o in un isolato confinante (una volta sola).</summary>
        private void AggiornaAmbienti()
        {
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
                isolato.Ambiente = AmbienteCon(isolato, isolato.Parco(settimana) == StatoParco.Pronto);
        }

        /// <summary>L'ambiente dell'isolato con o senza il suo parco pronto (e con il parco pronto di un confinante, se c'e').</summary>
        private double AmbienteCon(Isolato isolato, bool parcoPronto)
        {
            double parco = !parcoPronto ? 0
                : isolato.ParcoPiccolo(SettimanaInCorso) ? EffettoPiccolo(Parametri.AmbienteParco) // fermento 1.0
                : Parametri.AmbienteParco;
            double ambiente = isolato.AmbienteIniziale + parco;
            if (ParcoProntoAccanto(isolato.Id)) ambiente += Parametri.AmbienteParcoVicino;
            ambiente -= AmbienteDalleMacerie(isolato) + AmbienteDalleOfficine(isolato); // fermento 1.0b, 1b
            ambiente += AmbienteIlluminato(isolato); // fermento 2b
            ambiente += EffettoOpera(isolato, TipoEdificio.Piazza); // rivale vivo 6
            ambiente -= AmbienteAlBuio(isolato); // fermento 4
            ambiente -= isolato.CaselleConPalazzo * Parametri.AmbientePalazzo; // T64
            return Entro100(ambiente);
        }

        /// <summary>C'e' un parco pronto in almeno un isolato confinante (conta una volta sola).</summary>
        public bool ParcoProntoAccanto(int isolato)
        {
            int settimana = SettimanaInCorso;
            foreach (Isolato vicino in Quartiere.Isolati)
                if (Rete.Confinanti(isolato, vicino.Id) && vicino.Parco(settimana) == StatoParco.Pronto)
                    return true;
            return false;
        }

        /// <summary>Dove va la salute: base + ambiente e ricchezza pesati.</summary>
        public double FondoSalute(Isolato isolato) =>
            Entro100(Parametri.SaluteBase + Parametri.SalutePerAmbiente * isolato.Ambiente + Parametri.SalutePerRicchezza * isolato.Ricchezza
                     + AiutoSalute(isolato.Id) + EffettoOpera(isolato, TipoEdificio.Poliambulatorio)); // rivale vivo 6

        /// <summary>
        /// Se lo scatto cominciasse adesso, almeno una persona pagherebbe il pizzo a chi tiene l'isolato: allora la ricchezza
        /// va verso il fondo meno il calo (con <see cref="ParametriSimulazione.PizzoImpoverisce"/>). Solo lettura.
        /// </summary>
        public bool PizzoPagatoQui(int isolato)
        {
            Isolato b = Quartiere.Isolati[isolato];
            return b.TenutoDa != null && PaganoIlPizzo(b, b.TenutoDa.Value, Posizioni()) > 0;
        }

        /// <summary>Il fondo della ricchezza questa settimana: senza pizzo, meno il calo se qualcuno l'ha pagato.</summary>
        public double FondoRicchezza(Isolato isolato, bool pizzoPagato) =>
            Entro100(isolato.RicchezzaSenzaPizzo - (Parametri.PizzoImpoverisce && pizzoPagato ? Parametri.CaloRicchezzaPizzo : 0)
                     + EffettoOpera(isolato, TipoEdificio.MercatoCoperto)); // rivale vivo 6

        /// <summary>Quanto sostegno a settimana da' il merito a chi tiene l'isolato, entro i limiti.</summary>
        public double SostegnoDalMerito(double merito) =>
            Math.Max(-Parametri.SostegnoMeritoMassimo, Math.Min(Parametri.SostegnoMeritoMassimo, merito * Parametri.MeritoPerSostegno));

        /// <summary>Quanto il merito aggiunge al fondo del rancore verso chi tiene l'isolato (merito positivo: lo abbassa).</summary>
        public double FondoRancoreDalMerito(double merito) =>
            -Math.Max(-Parametri.RancoreMeritoMassimo, Math.Min(Parametri.RancoreMeritoMassimo, merito * Parametri.MeritoPerRancore));

        /// <summary>Il merito di ogni isolato tenuto a inizio scatto (null: di nessuno o regola spenta).</summary>
        private double?[] MeritiAllInizio()
        {
            var meriti = new double?[Quartiere.Isolati.Count];
            if (!Parametri.QualitaEMerito) return meriti;
            foreach (Isolato isolato in Quartiere.Isolati)
                meriti[isolato.Id] = isolato.Merito is double m ? MeritoCheConta(isolato, m) : (double?)null; // T62: in crisi doppio
            return meriti;
        }

        /// <summary>Gli isolati dove a inizio scatto almeno una persona paga il pizzo a chi lo tiene.</summary>
        private bool[] PizzoPagatoAllInizio(Posizione[] inizio)
        {
            var pagato = new bool[Quartiere.Isolati.Count];
            foreach (Isolato isolato in Quartiere.Isolati)
                pagato[isolato.Id] = isolato.TenutoDa != null && PaganoIlPizzo(isolato, isolato.TenutoDa.Value, inizio) > 0;
            return pagato;
        }

        /// <summary>
        /// Il giudizio della gente sul sostegno: a tutti gli abitanti di un isolato tenuto a inizio scatto, verso chi lo
        /// teneva. Gli aumenti seguono le idee in concorrenza (V24), non la testardaggine (V23).
        /// </summary>
        private void Giudizio(IdFazione?[] tenuti, double?[] meriti)
        {
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (tenuti[isolato.Id] == null || meriti[isolato.Id] == null) continue;
                IdFazione chi = tenuti[isolato.Id].Value;
                double sostegno = SostegnoDalMerito(meriti[isolato.Id].Value);
                if (sostegno == 0) continue;
                foreach (Abitante abitante in isolato.Abitanti)
                {
                    double s = sostegno * FattoreBrontolone(abitante); // fermento 3a
                    if (s > 0) AumentaSostegno(abitante, chi, s, Causa.Merito);
                    else Varia(abitante, chi, Grandezza.Sostegno, s, Causa.Merito);
                }
            }
        }

        /// <summary>
        /// La voce gira (T34): negli isolati che la fazione non teneva a inizio scatto, se confinano con un suo isolato con il
        /// parco pronto e merito positivo, sostegno a tutti verso di lei: il parco vicino migliore (a pari merito l'id piu'
        /// basso), con un massimo. Gli aumenti seguono le idee in concorrenza (V24), non la testardaggine (V23).
        /// Ogni voce arrivata finisce in <see cref="VociDelParco"/>, con il sostegno arrivato davvero.
        /// </summary>
        private void VoceDelParco(IdFazione?[] tenuti, double?[] meriti)
        {
            if (!VoceAccesa) return;
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Fazione fazione in _fazioni)
                {
                    if (tenuti[isolato.Id] == fazione.Id) continue;
                    (double sostegno, int parco) = VoceMigliore(isolato.Id, fazione.Id, tenuti, meriti);
                    if (sostegno <= 0) continue;
                    double arrivato = 0;
                    foreach (Abitante abitante in isolato.Abitanti) arrivato += AumentaSostegno(abitante, fazione.Id, sostegno, Causa.VoceDelParco);
                    _vociDelParco.Add(new VoceArrivata(SettimanaInCorso, parco, isolato.Id, fazione.Id, sostegno, arrivato));
                }
        }

        private bool VoceAccesa => Parametri.VoceDelParco && Parametri.QualitaEMerito && Parametri.ParcoPossibile;

        /// <summary>Quanto sostegno a persona porta la voce di un parco con questo merito (0 se il merito non e' positivo).</summary>
        public double SostegnoDallaVoce(double merito) =>
            merito > 0 ? Math.Min(Parametri.SostegnoVoceDelParcoMassimo, merito * Parametri.MeritoPerVoceDelParco) : 0;

        /// <summary>
        /// Il parco migliore della fazione tra i confinanti dell'isolato: suo, pronto, con merito positivo. Restituisce il
        /// sostegno a persona e l'isolato del parco (-1 se nessuno); a pari sostegno vince l'id piu' basso.
        /// </summary>
        private (double Sostegno, int Parco) VoceMigliore(int isolato, IdFazione fazione, IdFazione?[] tenuti, double?[] meriti)
        {
            int settimana = SettimanaInCorso;
            double migliore = 0;
            int parco = -1;
            foreach (Isolato vicino in Quartiere.Isolati)
            {
                if (!Rete.Confinanti(isolato, vicino.Id) || tenuti[vicino.Id] != fazione || vicino.Parco(settimana) != StatoParco.Pronto
                    || !(meriti[vicino.Id] > 0))
                    continue;
                double sostegno = SostegnoDallaVoce(meriti[vicino.Id].Value);
                if (sostegno > migliore)
                {
                    migliore = sostegno;
                    parco = vicino.Id;
                }
            }

            return (migliore, parco);
        }

        /// <summary>
        /// Dove arriverebbe adesso la voce del parco di questo isolato, per chi lo tiene, con lo stesso calcolo dello scatto
        /// (tenuti e meriti di adesso). Per ogni isolato confinante: il sostegno previsto a persona (prima delle idee in
        /// concorrenza e del limite a 100) oppure perche' no. Solo lettura.
        /// </summary>
        public PrevisioneVoce DoveArrivaLaVoce(int isolato)
        {
            Isolato parco = Quartiere.Isolati[isolato];
            IdFazione? chi = parco.TenutoDa;
            double? merito = Parametri.QualitaEMerito ? parco.Merito : null;
            var vicini = new List<VoceVerso>();

            MotivoVoce generale = !VoceAccesa ? MotivoVoce.RegolaSpenta
                : parco.Parco(SettimanaInCorso) != StatoParco.Pronto ? MotivoVoce.ParcoNonPronto
                : chi == null ? MotivoVoce.IsolatoDiNessuno
                : !(merito > 0) ? MotivoVoce.MeritoNonPositivo
                : MotivoVoce.Arriva;

            var tenuti = new IdFazione?[Quartiere.Isolati.Count];
            foreach (Isolato b in Quartiere.Isolati) tenuti[b.Id] = b.TenutoDa;
            double?[] meriti = MeritiAllInizio();

            foreach (Isolato vicino in Quartiere.Isolati)
            {
                if (!Rete.Confinanti(isolato, vicino.Id)) continue;
                if (generale != MotivoVoce.Arriva)
                {
                    vicini.Add(new VoceVerso(vicino.Id, generale, 0, null));
                    continue;
                }

                if (vicino.TenutoDa == chi)
                {
                    vicini.Add(new VoceVerso(vicino.Id, MotivoVoce.VicinoGiaSuo, 0, null));
                    continue;
                }

                (double sostegno, int migliore) = VoceMigliore(vicino.Id, chi.Value, tenuti, meriti);
                vicini.Add(migliore == isolato
                    ? new VoceVerso(vicino.Id, MotivoVoce.Arriva, sostegno, isolato)
                    : new VoceVerso(vicino.Id, MotivoVoce.ArrivaDaUnAltroParco, 0, migliore));
            }

            return new PrevisioneVoce(isolato, chi, merito, generale, vicini);
        }

        /// <summary>
        /// Il merito stimato con il parco pronto, a parita' del resto: l'ambiente con il parco (e con un parco vicino gia'
        /// pronto, come adesso), ricchezza, salute e qualita' alla presa di adesso. Null se l'isolato non e' di nessuno o
        /// la regola e' spenta. E' una stima: nelle settimane del cantiere ricchezza e salute si muovono.
        /// </summary>
        public double? MeritoStimatoConIlParco(int isolato)
        {
            Isolato b = Quartiere.Isolati[isolato];
            if (!Parametri.QualitaEMerito || b.TenutoDa == null) return null;
            return (b.Ricchezza + AmbienteCon(b, true) + b.Salute) / 3.0 - b.QualitaAllaPresa;
        }

        /// <summary>Fine scatto: ricchezza e salute si spostano di una quota verso il loro fondo (con i valori di prima del passo).</summary>
        private void AssestaLaQualita(bool[] pizzoPagato)
        {
            if (!Parametri.QualitaEMerito) return;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                double fondoRicchezza = FondoRicchezza(isolato, pizzoPagato[isolato.Id]);
                double fondoSalute = FondoSalute(isolato);
                isolato.Ricchezza = Entro100(isolato.Ricchezza + (fondoRicchezza - isolato.Ricchezza) * Parametri.QuotaRicchezzaASettimana);
                isolato.Salute = Entro100(isolato.Salute + (fondoSalute - isolato.Salute) * Parametri.QuotaSaluteASettimana);
            }
        }

        private static double Entro100(double valore) => Math.Max(0, Math.Min(100, valore));

        // --- Parco ---

        private MotivoRifiuto RequisitiParco(Azione azione, Isolato isolato)
        {
            if (!Parametri.ParcoPossibile || (azione.Chi == IdFazione.Rivale && !Parametri.ParcoDelRivale) || isolato == null)
                return MotivoRifiuto.BersaglioNonValido;
            if (isolato.TenutoDa != azione.Chi) return MotivoRifiuto.IsolatoNonTuo;
            if (isolato.ParcoProntoDa != 0) return MotivoRifiuto.ParcoGiaPresente;
            if (azione.EPiccolo && !Parametri.CaselleEPiccoli) return MotivoRifiuto.SenzaVersionePiccola;
            if (Parametri.Costruire && !CePosto(isolato, LarghezzaAzione(azione))) return MotivoRifiuto.LottiPieni;
            if (Parametri.Costruire && LottoChiesto(azione, isolato) is MotivoRifiuto lotto && lotto != MotivoRifiuto.Nessuno) return lotto;
            if (azione.Tipo == TipoAzione.ParcoConIVicini && SeguaciNellIsolato(isolato, azione.Chi) < Parametri.SeguaciParcoVicini)
                return MotivoRifiuto.SeguaciInsufficienti;
            return MotivoRifiuto.Nessuno;
        }

        public int SeguaciNellIsolato(Isolato isolato, IdFazione fazione)
        {
            int seguaci = 0;
            foreach (Abitante abitante in isolato.Abitanti)
                if (PosizioneDi(abitante).Segue(fazione)) seguaci++;
            return seguaci;
        }

        /// <summary>Apre il cantiere: il parco e' pronto dopo <see cref="ParametriSimulazione.SettimaneParco"/> scatti.</summary>
        private void ApriIlCantiere(Isolato isolato, IdFazione chi, int lotto, bool piccolo)
        {
            isolato.ParcoProntoDa = SettimanaInCorso + (piccolo ? Dimezza(Parametri.SettimaneParco) : Parametri.SettimaneParco);
            isolato.ParcoDi = chi;
            isolato.LottoParco = lotto;
            isolato.ParcoNatoPiccolo = piccolo;
            isolato.ParcoAmpliatoDa = 0;
            SgomberaSotto(isolato);
            Esaudisci(chi, isolato, VoceRichiesta.Parco, -1, piccolo);
        }
    }
}
