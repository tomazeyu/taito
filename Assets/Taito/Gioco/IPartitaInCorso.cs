using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Quello che l'<see cref="Orologio"/> legge della partita. Nei test lo sostituisce una partita finta,
    /// cosi' le pause si provano senza giocare decine di settimane.
    /// </summary>
    public interface IPartitaInCorso
    {
        void AvanzaScatto();

        /// <summary>C'e' un evento che aspetta la scelta: niente scatti finche' non si sceglie.</summary>
        bool EventoInAttesa { get; }

        bool Finita { get; }

        /// <summary>§5.1: la prima settimana in cui il giocatore tiene 5 isolati.</summary>
        bool PrimaSettimanaConCinque { get; }
    }

    /// <summary>Adattatore della <see cref="Simulazione.Partita"/> vera. Legge soltanto: le regole restano nel nucleo.</summary>
    public sealed class PartitaInCorso : IPartitaInCorso
    {
        public PartitaInCorso(Partita partita) => Partita = partita;

        public Partita Partita { get; }

        public void AvanzaScatto() => Partita.AvanzaScatto();

        public bool EventoInAttesa => Partita.EventoInAttesa != null;

        public bool Finita => Partita.Esito != EsitoPartita.InCorso;

        public bool PrimaSettimanaConCinque => Partita.Fazione(IdFazione.Giocatore).SettimaneInVantaggio == 1;
    }
}
