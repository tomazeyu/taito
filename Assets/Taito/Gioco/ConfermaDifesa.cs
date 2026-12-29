using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T59: una Difesa che l'anteprima del nucleo da' per respinta non parte al primo clic: si dice perche' (uomini contro
    /// militanti, cala solo la paura) e serve un secondo clic sullo stesso isolato, senza altre azioni in mezzo. Vale per ogni
    /// Difesa respinta, dalla barra o dalla scheda. Le regole non cambiano. C# puro. [inventata per il gioco]
    /// </summary>
    public sealed class ConfermaDifesa
    {
        private (int Isolato, int Settimana, int Azioni)? _attesa;

        /// <summary>La frase da mostrare se l'azione va fermata (primo clic su una Difesa respinta); null se si fa.</summary>
        public string Controlla(Partita p, Azione azione)
        {
            if (p == null || azione == null || azione.Tipo != TipoAzione.OrganizzareLaDifesa || azione.Chi != IdFazione.Giocatore)
            {
                _attesa = null;
                return null;
            }

            Anteprima a = p.Anteprima(azione);
            string inutile = a.Possibile ? Frasi.NonServeControIlRivale(p, azione.Tipo) : null; // T60: contro chi non ha uomini
            if (!a.Possibile || (inutile == null && (a.Difesa == null || !a.Difesa.Respinta)))
            {
                _attesa = null;
                return null;
            }

            var chiave = (azione.Bersaglio, p.SettimanaInCorso, p.Azioni.Count);
            if (_attesa == chiave)
            {
                _attesa = null; // secondo clic: la fa
                return null;
            }

            _attesa = chiave;
            return inutile != null ? $"{inutile}. Clicca di nuovo per farla lo stesso." : Frasi.DifesaSaraRespinta(a.Difesa);
        }
    }
}
