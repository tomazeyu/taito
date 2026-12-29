using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T60: una proposta che il rivale rifiutera' di sicuro (previsione 0) non parte al primo clic su «Proponi»: si dice e serve
    /// un secondo clic sulla stessa proposta, nella stessa settimana e senza altre azioni in mezzo, come la Difesa respinta.
    /// Le regole non cambiano. C# puro. [inventata per il gioco]
    /// </summary>
    public sealed class ConfermaTratta
    {
        private (Azione Azione, int Settimana, int Azioni)? _attesa;

        /// <summary>La frase da mostrare se la proposta va fermata (primo clic con previsione 0); null se si fa.</summary>
        public string Controlla(Partita p, Azione azione)
        {
            if (p == null || azione == null || azione.Tipo != TipoAzione.Trattare || p.PuoFare(azione) != MotivoRifiuto.Nessuno
                || p.Prevedi(azione).Probabilita > 0)
            {
                _attesa = null;
                return null;
            }

            var chiave = (azione, p.SettimanaInCorso, p.Azioni.Count);
            if (_attesa.HasValue && _attesa.Value.Equals(chiave))
            {
                _attesa = null; // secondo clic: la propone
                return null;
            }

            _attesa = chiave;
            return Frasi.ProponiLoStesso(p.Rivale);
        }

        /// <summary>C'e' una proposta in attesa del secondo clic.</summary>
        public bool InAttesa => _attesa.HasValue;

        public void Annulla() => _attesa = null;
    }
}
