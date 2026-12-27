namespace Taito.Simulazione
{
    /// <summary>
    /// Fermento 3a: il carattere di una persona, al massimo uno. Cambia quanto valgono alcune azioni su di lei, per te e
    /// per il rivale allo stesso modo. [inventata per il gioco]
    /// </summary>
    public enum Carattere
    {
        Nessuno,

        /// <summary>Sente doppio l'aiuto, il favore e l'intimidazione a un suo conoscente.</summary>
        Altruista,

        /// <summary>Assunto: sostegno +10; da collaboratore rende la meta' in piu'; Parlare x 0,75.</summary>
        Ambizioso,

        /// <summary>Merito e richieste valgono doppio, nel bene e nel male; Parlare x 0,5.</summary>
        Brontolone,

        /// <summary>Parlare x 1,25; aiuti e favori a meta'; intimidito: paura a meta', rancore doppio.</summary>
        Orgoglioso,

        /// <summary>Assemblee, feste e volantini x 1,5; Parlare x 0,75.</summary>
        Festaiolo,

        /// <summary>Parlare x 1,5; assemblee, feste e volantini a meta'.</summary>
        Riservato
    }
}
