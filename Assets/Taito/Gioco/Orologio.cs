using System;

namespace Taito.Gioco
{
    /// <summary>Perche' l'orologio e' fermo.</summary>
    public enum MotivoPausa
    {
        /// <summary>Non e' fermo.</summary>
        Nessuno,

        /// <summary>L'ha fermato il giocatore.</summary>
        Giocatore,

        /// <summary>Un evento aspetta la scelta: riparte da solo dopo la scelta.</summary>
        Evento,

        /// <summary>§5.1: prima settimana con 5 isolati. Riparte solo il giocatore.</summary>
        CinqueIsolati,

        FinePartita,

        /// <summary>"Pausa a ogni settimana" (T19): dopo ogni scatto. Riparte solo il giocatore.</summary>
        FineSettimana,

        /// <summary>La guida del giocatore e' aperta (T20): chiusa, si riparte alla velocita' di prima.</summary>
        Guida
    }

    /// <summary>
    /// Il tempo reale del gioco: decide quando chiedere uno scatto alla partita.
    /// C# puro, senza UnityEngine: la grafica gli passa i secondi di ogni fotogramma.
    /// Come una clessidra da 15 secondi: quando e' vuota si fa uno scatto e la si gira.
    /// </summary>
    public sealed class Orologio
    {
        /// <summary>Secondi reali tra due scatti a velocita' 1x.</summary>
        public const double SecondiPerScatto = 15;

        public const int VelocitaMassima = 3;

        private const double Tolleranza = 1e-9;

        private readonly IPartitaInCorso _partita;

        /// <summary>Dopo un evento resta da mostrare la pausa dei 5 isolati, se lo scatto l'aveva fatta scattare insieme.</summary>
        private bool _cinqueInSospeso;

        /// <summary>Lo scatto ha chiesto la pausa di fine settimana, ma un evento ha la precedenza: arriva dopo la scelta.</summary>
        private bool _settimanaInSospeso;

        private bool _pausaOgniSettimana;

        /// <summary>
        /// Acceso: dopo ogni scatto l'orologio si ferma e riparte solo il giocatore (T19).
        /// Evento, pausa dei 5 isolati e fine partita hanno la precedenza.
        /// </summary>
        public bool PausaOgniSettimana
        {
            get => _pausaOgniSettimana;
            set
            {
                _pausaOgniSettimana = value;
                if (!value) _settimanaInSospeso = false;
            }
        }

        /// <param name="inPausa">Si comincia fermi, con il tempo di guardare la mappa.</param>
        public Orologio(IPartitaInCorso partita, int velocita = 1, bool inPausa = true)
        {
            _partita = partita ?? throw new ArgumentNullException(nameof(partita));
            Velocita = Limita(velocita);
            Motivo = inPausa ? MotivoPausa.Giocatore : MotivoPausa.Nessuno;
            Controlla(false);
        }

        /// <summary>1, 2 o 3. Resta quella scelta anche in pausa: alla ripresa si riparte con questa.</summary>
        public int Velocita { get; private set; }

        public MotivoPausa Motivo { get; private set; }

        public bool InPausa => Motivo != MotivoPausa.Nessuno;

        /// <summary>Quanto e' passato della settimana in corso, da 0 a 1.</summary>
        public double Frazione { get; private set; }

        /// <summary>Scatti chiesti finora.</summary>
        public int Scatti { get; private set; }

        /// <summary>Secondi reali di uno scatto alla velocita' attuale (15, 7,5, 5).</summary>
        public double SecondiDelloScatto => SecondiPerScatto / Velocita;

        /// <summary>
        /// Fa passare il tempo reale. Al massimo uno scatto per chiamata: se un fotogramma e' lunghissimo,
        /// il tempo oltre lo scatto si perde invece di accumularsi. Restituisce true se c'e' stato uno scatto.
        /// </summary>
        public bool Avanza(double secondi)
        {
            if (InPausa || secondi <= 0) return false;

            Frazione += secondi * Velocita / SecondiPerScatto;
            if (Frazione < 1 - Tolleranza) return false;

            Frazione -= 1;
            if (Frazione >= 1 - Tolleranza || Frazione < 0) Frazione = 0;

            _partita.AvanzaScatto();
            Scatti++;
            Controlla(true);
            return true;
        }

        /// <summary>
        /// Sceglie la velocita' e, se l'aveva fermato il giocatore o la pausa dei 5 isolati, riparte.
        /// Con un evento in attesa o a partita finita cambia solo la velocita' della ripresa.
        /// </summary>
        public void ImpostaVelocita(int velocita)
        {
            Velocita = Limita(velocita);
            Riprendi();
        }

        public void Pausa()
        {
            if (Motivo == MotivoPausa.Nessuno) Motivo = MotivoPausa.Giocatore;
        }

        /// <summary>Riparte solo dalle pause che il giocatore puo' togliere.</summary>
        public void Riprendi()
        {
            if (Motivo == MotivoPausa.Giocatore || Motivo == MotivoPausa.CinqueIsolati || Motivo == MotivoPausa.FineSettimana)
                Motivo = MotivoPausa.Nessuno;
        }

        /// <summary>
        /// Guida aperta: ferma il tempo, ma solo se scorreva. Se c'era gia' un'altra pausa resta quella,
        /// e chiudendo la guida non riparte niente.
        /// </summary>
        public void ApriGuida()
        {
            if (Motivo == MotivoPausa.Nessuno) Motivo = MotivoPausa.Guida;
        }

        /// <summary>Guida chiusa: riparte alla velocita' di prima, se l'aveva fermata la guida.</summary>
        public void ChiudiGuida()
        {
            if (Motivo == MotivoPausa.Guida) Motivo = MotivoPausa.Nessuno;
        }

        /// <summary>Il tasto Spazio.</summary>
        public void PausaORiprendi()
        {
            if (InPausa) Riprendi();
            else Pausa();
        }

        /// <summary>Da chiamare dopo aver scelto per l'evento: la scelta puo' chiudere la partita o aprirne un altro.</summary>
        public void DopoLaScelta()
        {
            if (Motivo != MotivoPausa.Evento) return;
            Motivo = MotivoPausa.Nessuno;
            Controlla(false);
        }

        /// <summary>
        /// Da chiamare dopo un'azione del giocatore: anche un'azione puo' chiudere la partita
        /// (l'arresto per sospetto) e allora l'orologio si ferma. Una pausa del giocatore resta com'e'.
        /// </summary>
        public void DopoLAzione()
        {
            if (Motivo == MotivoPausa.FinePartita) return;
            Controlla(false);
        }

        /// <param name="dopoUnoScatto">Solo dopo uno scatto si guarda se e' la prima settimana con 5 isolati.</param>
        private void Controlla(bool dopoUnoScatto)
        {
            if (dopoUnoScatto && _partita.PrimaSettimanaConCinque) _cinqueInSospeso = true;
            if (dopoUnoScatto && PausaOgniSettimana) _settimanaInSospeso = true;

            if (_partita.Finita)
            {
                Motivo = MotivoPausa.FinePartita;
                _cinqueInSospeso = false;
                _settimanaInSospeso = false;
            }
            else if (_partita.EventoInAttesa)
            {
                Motivo = MotivoPausa.Evento;
            }
            else if (_cinqueInSospeso)
            {
                // Anche questa la toglie solo il giocatore: vale come pausa di fine settimana.
                Motivo = MotivoPausa.CinqueIsolati;
                _cinqueInSospeso = false;
                _settimanaInSospeso = false;
            }
            else if (_settimanaInSospeso)
            {
                if (Motivo == MotivoPausa.Nessuno) Motivo = MotivoPausa.FineSettimana;
                _settimanaInSospeso = false;
            }
        }

        private static int Limita(int velocita) => Math.Max(1, Math.Min(VelocitaMassima, velocita));
    }
}
