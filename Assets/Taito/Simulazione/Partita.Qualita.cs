using System;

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
            {
                double ambiente = isolato.AmbienteIniziale;
                if (isolato.Parco(settimana) == StatoParco.Pronto) ambiente += Parametri.AmbienteParco;

                foreach (Isolato vicino in Quartiere.Isolati)
                    if (Rete.Confinanti(isolato.Id, vicino.Id) && vicino.Parco(settimana) == StatoParco.Pronto)
                    {
                        ambiente += Parametri.AmbienteParcoVicino;
                        break;
                    }

                isolato.Ambiente = Entro100(ambiente);
            }
        }

        private double FondoSalute(Isolato isolato) =>
            Entro100(Parametri.SaluteBase + Parametri.SalutePerAmbiente * isolato.Ambiente + Parametri.SalutePerRicchezza * isolato.Ricchezza);

        /// <summary>Il fondo della ricchezza questa settimana: senza pizzo, meno il calo se qualcuno l'ha pagato.</summary>
        public double FondoRicchezza(Isolato isolato, bool pizzoPagato) =>
            Entro100(isolato.RicchezzaSenzaPizzo - (Parametri.PizzoImpoverisce && pizzoPagato ? Parametri.CaloRicchezzaPizzo : 0));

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
            foreach (Isolato isolato in Quartiere.Isolati) meriti[isolato.Id] = isolato.Merito;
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
                    if (sostegno > 0) AumentaSostegno(abitante, chi, sostegno, Causa.Merito);
                    else Varia(abitante, chi, Grandezza.Sostegno, sostegno, Causa.Merito);
                }
            }
        }

        /// <summary>
        /// Variante A, la voce gira: negli isolati che la fazione non teneva a inizio scatto, se confinano con un suo isolato
        /// con il parco pronto e merito positivo, sostegno a tutti verso di lei (il parco vicino migliore, con un massimo).
        /// Gli aumenti seguono le idee in concorrenza (V24), non la testardaggine (V23).
        /// </summary>
        private void VoceDelParco(IdFazione?[] tenuti, double?[] meriti)
        {
            if (!Parametri.VoceDelParco || !Parametri.QualitaEMerito || !Parametri.ParcoPossibile) return;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Fazione fazione in _fazioni)
                {
                    if (tenuti[isolato.Id] == fazione.Id) continue;
                    double sostegno = 0;
                    foreach (Isolato vicino in Quartiere.Isolati)
                        if (Rete.Confinanti(isolato.Id, vicino.Id) && tenuti[vicino.Id] == fazione.Id
                            && vicino.Parco(settimana) == StatoParco.Pronto && meriti[vicino.Id] > 0)
                            sostegno = Math.Max(sostegno,
                                Math.Min(Parametri.SostegnoVoceDelParcoMassimo, meriti[vicino.Id].Value * Parametri.MeritoPerVoceDelParco));
                    if (sostegno <= 0) continue;
                    foreach (Abitante abitante in isolato.Abitanti) AumentaSostegno(abitante, fazione.Id, sostegno, Causa.VoceDelParco);
                }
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
        private void ApriIlCantiere(Isolato isolato, IdFazione chi)
        {
            isolato.ParcoProntoDa = SettimanaInCorso + Parametri.SettimaneParco;
            isolato.ParcoDi = chi;
        }
    }
}
