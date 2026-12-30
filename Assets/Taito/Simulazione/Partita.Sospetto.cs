using System;

namespace Taito.Simulazione
{
    /// <summary>
    /// T72: da dove viene il sospetto della prossima fine settimana, senza le azioni. <see cref="Attivita"/> sono quelle che
    /// contano per il pizzo; gli altri valori sono punti di sospetto a settimana (<see cref="Calo"/> positivo: quanto scende da solo).
    /// <see cref="SettimaneAllArresto"/>: tra quante fine settimana arriva a <see cref="ParametriSimulazione.SospettoArresto"/>
    /// se niente cambia; 0 se c'e' gia', null se non sale fin li'.
    /// </summary>
    public sealed record ContoSospetto(double Ora, int Attivita, double DalleAttivita, double DallaCopertura, int Presidi,
        double DaiPresidi, double DalCovo, double Calo, int? SettimaneAllArresto)
    {
        public double Sale => DalleAttivita + DallaCopertura + DaiPresidi + DalCovo;

        /// <summary>Quanto cambia a settimana (lontano da 0 e da 100).</summary>
        public double Totale => Sale - Calo;
    }

    // T72 [inventata per il gioco]: il sospetto si spiega e si puo' fermare.
    public sealed partial class Partita
    {
        /// <summary>Oltre queste settimane non si dice quando arriva l'arresto.</summary>
        private const int SettimaneDiPrevisione = 60;

        /// <summary>Il pizzo finisce nell'isolato. Senza piu' pizzo da nessuna parte la copertura non ha niente da coprire.</summary>
        private void SmetteIlPizzo(Isolato isolato, IdFazione chi)
        {
            isolato.PizzoAttivo = false;
            if (IncassaIlPizzo(chi)) return;
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == chi) a.Copertura = false;
        }

        /// <summary>Quanto sospetto da' a settimana un'attivita' pronta: per il pizzo e per la copertura.</summary>
        private double SospettoDellAttivita(Attivita a, IdFazione di, bool pagano)
        {
            if (!Parametri.SospettoSoloSePagano)
                return IncassaIlPizzo(di) ? Parametri.SospettoAttivitaConPizzo + (a.Copertura ? Parametri.SospettoCopertura : 0) : 0;
            return (pagano ? Parametri.SospettoAttivitaConPizzo : 0) + (a.Copertura ? Parametri.SospettoCopertura : 0);
        }

        /// <summary>Se lo scatto cominciasse adesso, qualcuno pagherebbe il pizzo alla fazione.</summary>
        public bool QualcunoPagaIlPizzo(IdFazione chi)
        {
            Posizione[] posizioni = Posizioni();
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == chi && PaganoIlPizzo(isolato, chi, posizioni) > 0) return true;
            return false;
        }

        /// <summary>T72: il conto del sospetto con le cose come stanno adesso. Solo lettura.</summary>
        public ContoSospetto ContoDelSospetto(IdFazione chi)
        {
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            int contano = 0, presidi = 0;
            double daAttivita = 0, daCopertura = 0, daCovo = 0;
            if (p.AttivitaPossibili && p.CoperturaPossibile)
            {
                bool perIlPizzo = p.SospettoSoloSePagano ? QualcunoPagaIlPizzo(chi) : IncassaIlPizzo(chi);
                foreach (Attivita a in TutteLeAttivita())
                {
                    if (a.Di != chi || !a.Pronta(settimana)) continue;
                    if (perIlPizzo)
                    {
                        contano++;
                        daAttivita += p.SospettoAttivitaConPizzo;
                    }

                    if (a.Copertura && (p.SospettoSoloSePagano || perIlPizzo)) daCopertura += p.SospettoCopertura;
                }
            }

            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.Uomini(chi) > 0) presidi++;
                if (p.CovoPossibile && Aperto(isolato, TipoEdificio.Covo) && isolato.Edificio(TipoEdificio.Covo).Di == chi) daCovo += p.SospettoCovo;
            }

            double daPresidi = presidi * p.SospettoPresidio, ora = Fazione(chi).Sospetto;
            return new ContoSospetto(ora, contano, daAttivita, daCopertura, presidi, daPresidi, daCovo, p.CaloSospetto,
                QuandoArrivaLArresto(ora, daPresidi, daAttivita + daCopertura + daCovo));
        }

        /// <summary>Nell'ordine dello scatto: prima i presidi, poi il calo, poi attivita' e covo.</summary>
        private int? QuandoArrivaLArresto(double ora, double daPresidi, double dopoIlCalo)
        {
            double arresto = Parametri.SospettoArresto, s = ora;
            if (s >= arresto) return 0;
            for (int n = 1; n <= SettimaneDiPrevisione; n++)
            {
                s += daPresidi;
                if (s >= arresto) return n;
                s = Math.Max(0, s - Parametri.CaloSospetto) + dopoIlCalo;
                if (s >= arresto) return n;
            }

            return null;
        }
    }
}