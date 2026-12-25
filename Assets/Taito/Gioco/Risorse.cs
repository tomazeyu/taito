using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Le risorse del giocatore in un momento: la barra mostra la differenza dopo una mossa (reazione immediata),
    /// il registro le scrive prima e dopo ogni azione e scelta.
    /// </summary>
    public readonly struct Risorse
    {
        public readonly int Tempo, Denaro, Uomini, Liberi;
        public readonly double Sospetto;

        public Risorse(Partita p)
        {
            Fazione tu = p.Fazione(IdFazione.Giocatore);
            Tempo = tu.Tempo;
            Denaro = tu.Denaro;
            Uomini = p.UominiTotali(IdFazione.Giocatore);
            Liberi = tu.UominiNonAssegnati;
            Sospetto = tu.Sospetto;
        }
    }
}
