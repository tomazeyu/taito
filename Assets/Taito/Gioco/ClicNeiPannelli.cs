using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>T60: un clic su una riga di «Da guardare» o di «Che cosa posso fare», per il registro.</summary>
    public sealed record ClicPannello(string Pannello, string Riga, TipoAzione? Tipo, int? Isolato, int Settimana);

    /// <summary>
    /// T60: il clic in attesa di sapere se l'azione e' stata poi fatta. Per «Che cosa posso fare» conta un'azione dello stesso
    /// tipo; per «Da guardare» un'azione nell'isolato dell'avviso. Si chiude come fatta alla prima azione che va bene, come
    /// non fatta al clic successivo o allo scatto. Solo per il registro: il gioco non cambia. C# puro.
    /// </summary>
    public sealed class ClicNeiPannelli
    {
        public const string DaGuardare = "daGuardare", CosaPossoFare = "cosaPossoFare";

        public ClicPannello InAttesa { get; private set; }

        /// <summary>Un clic nuovo: restituisce quello di prima ancora aperto (da chiudere come non fatto), o null.</summary>
        public ClicPannello Nuovo(ClicPannello clic)
        {
            ClicPannello prima = InAttesa;
            InAttesa = clic;
            return prima;
        }

        /// <summary>Dopo un'azione fatta: il clic che chiude (fatto), o null.</summary>
        public ClicPannello DopoLAzione(Partita p, Azione azione)
        {
            ClicPannello c = InAttesa;
            if (c == null || azione == null || p.SettimanaInCorso != c.Settimana) return null;
            bool va = c.Tipo.HasValue ? azione.Tipo == c.Tipo.Value : c.Isolato.HasValue && Cronaca.IsolatoDi(p, azione) == c.Isolato;
            if (!va) return null;
            InAttesa = null;
            return c;
        }

        /// <summary>Allo scatto: il clic rimasto aperto (non fatto), o null.</summary>
        public ClicPannello Scatto()
        {
            ClicPannello c = InAttesa;
            InAttesa = null;
            return c;
        }
    }
}
