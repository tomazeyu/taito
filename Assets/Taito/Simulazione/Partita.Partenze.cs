namespace Taito.Simulazione
{
    /// <summary>T63: chi sei all'inizio. Valori di partenza diversi e una regola sua, solo per te. [inventata per il gioco]</summary>
    public enum TipoPartenza
    {
        /// <summary>Come prima.</summary>
        Attivista,
        Negoziante,
        DallaStrada,

        /// <summary>Lo decide il seme, con un generatore suo.</summary>
        ACaso
    }

    // T63, chi sei. La partenza cambia i tuoi seguaci, i crediti, gli uomini e il sospetto, senza estrazioni in piu' dal generatore
    // della partita: la mappa e le persone restano quelle del seme. Le regole di ognuna hanno l'interruttore RegoleDellePartenze.
    // [inventata per il gioco]
    public sealed partial class Partita
    {
        private const int SemeDellaPartenza = 0x3C55A7E1;

        /// <summary>T63: chi sei: mai ACaso.</summary>
        public TipoPartenza TipoDiPartenza { get; }

        /// <summary>T63: "a caso" lo decide il seme, con un generatore suo che fa sempre la stessa estrazione.</summary>
        private static TipoPartenza ScegliLaPartenza(ImpostazioniPartita impostazioni)
        {
            var aCaso = (TipoPartenza)new Rng(impostazioni.Seme ^ SemeDellaPartenza).ProssimoIntero((int)TipoPartenza.ACaso);
            return impostazioni.Partenza == TipoPartenza.ACaso ? aCaso : impostazioni.Partenza;
        }

        /// <summary>T63: i seguaci con cui parti.</summary>
        internal static int SeguaciDiPartenza(ParametriSimulazione p, TipoPartenza tipo) =>
            tipo == TipoPartenza.Negoziante ? p.SeguaciNegoziante
            : tipo == TipoPartenza.DallaStrada ? p.SeguaciDallaStrada
            : p.SeguaciInizialiGiocatore;

        /// <summary>T63: i crediti con cui parti.</summary>
        internal static int DenaroDiPartenza(ParametriSimulazione p, TipoPartenza tipo) =>
            tipo == TipoPartenza.Negoziante ? p.DenaroNegoziante
            : tipo == TipoPartenza.DallaStrada ? p.DenaroDallaStrada
            : p.DenaroInizialeAttivista;

        /// <summary>
        /// T63, dopo la bancarella dell'imprenditore: il negoziante ha la sua bancarella nell'isolato di partenza; chi viene dalla
        /// strada ha i suoi uomini (non assegnati) e un po' di sospetto.
        /// </summary>
        private void PreparaLaPartenza()
        {
            Fazione tu = Fazione(IdFazione.Giocatore);
            switch (TipoDiPartenza)
            {
                case TipoPartenza.Negoziante:
                {
                    if (!Parametri.AttivitaPossibili) return;
                    Isolato casa = Quartiere.Isolati[tu.IsolatoDiPartenza];
                    (int costo, _, _) = CostoLivello(Ramo.Commercio, 1);
                    casa.Aggiungi(new Attivita(_prossimaAttivita++, Ramo.Commercio, IdFazione.Giocatore, casa.Id, 1, 0) { CostoUltimoLivello = costo });
                    break;
                }

                case TipoPartenza.DallaStrada:
                    tu.UominiNonAssegnati += Parametri.UominiDallaStrada;
                    tu.Sospetto = Parametri.SospettoDallaStrada;
                    break;
            }
        }

        /// <summary>T63: valgono le regole di questa partenza.</summary>
        internal bool RegolaDellaPartenza(TipoPartenza tipo) => Parametri.RegoleDellePartenze && TipoDiPartenza == tipo;

        /// <summary>T63: il negoziante, per le prime settimane, convince meno con le assemblee.</summary>
        internal double QuotaAssembleaDellaPartenza(IdFazione chi) =>
            chi == IdFazione.Giocatore && RegolaDellaPartenza(TipoPartenza.Negoziante) && SettimanaInCorso <= Parametri.SettimaneAssembleaNegoziante
                ? Parametri.QuotaAssembleaNegoziante : 1;

        /// <summary>T63: chi viene dalla strada convince meno, parlando, chi e' prudente.</summary>
        internal double QuotaParlareDellaPartenza(Abitante abitante, IdFazione chi) =>
            chi == IdFazione.Giocatore && RegolaDellaPartenza(TipoPartenza.DallaStrada) && abitante.Prudenza >= Parametri.PrudenzaPrudenti
                ? Parametri.QuotaParlarePrudenti : 1;
    }
}
