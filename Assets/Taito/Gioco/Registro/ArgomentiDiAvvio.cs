using System;
using System.Collections.Generic;
using System.IO;

namespace Taito.Gioco
{
    /// <summary>
    /// Gli argomenti di avvio del gioco compilato (T24). Per ora uno solo, facoltativo:
    /// <c>-partite &lt;cartella&gt;</c>, la cartella dove il registro scrive le partite (Gioca.bat passa Partite/ del progetto).
    /// </summary>
    public static class ArgomentiDiAvvio
    {
        public const string Partite = "-partite";

        /// <summary>Fermento 6d: <c>-salvataggio &lt;cartella&gt;</c>, dove sta il salvataggio (per le prove: non toccano quello vero).</summary>
        public const string CartellaDelSalvataggio = "-salvataggio";

        /// <summary>
        /// La cartella data con <c>-partite</c>, come percorso completo; null se l'argomento manca o non ha valore
        /// (allora vale il percorso di sempre). Il percorso puo' avere spazi: arriva gia' intero dalla riga di comando.
        /// </summary>
        public static string CartellaPartite(IReadOnlyList<string> argomenti) => Cartella(argomenti, Partite);

        /// <summary>Fermento 6d: la cartella data con <c>-salvataggio</c>, o null.</summary>
        public static string CartellaSalvataggio(IReadOnlyList<string> argomenti) => Cartella(argomenti, CartellaDelSalvataggio);

        private static string Cartella(IReadOnlyList<string> argomenti, string nome)
        {
            if (argomenti == null) return null;
            for (int i = 0; i < argomenti.Count; i++)
            {
                if (!string.Equals(argomenti[i], nome, StringComparison.OrdinalIgnoreCase)) continue;
                if (i + 1 >= argomenti.Count) return null;
                string cartella = argomenti[i + 1]?.Trim().Trim('"');
                if (string.IsNullOrEmpty(cartella) || cartella.StartsWith("-", StringComparison.Ordinal)) return null;
                return Path.GetFullPath(cartella);
            }

            return null;
        }

        /// <summary>
        /// Il valore iniziale di "Registra la partita" (T18, T30), finche' il giocatore non lo cambia nel menu: acceso
        /// nell'Editor e nelle build di sviluppo, o quando c'e' <c>-partite</c> con una cartella (Gioca.bat lo passa).
        /// </summary>
        public static bool RegistroAccesoAllInizio(bool editorOSviluppo, IReadOnlyList<string> argomenti) =>
            editorOSviluppo || CartellaPartite(argomenti) != null;

        /// <summary>Gli argomenti di Unity che dicono gia' come aprire la finestra.</summary>
        public static readonly string[] ModiDelloSchermo = { "-screen-fullscreen", "-popupwindow", "-window-mode" };

        /// <summary>
        /// T33: vero se la riga di comando dice gia' finestra o tutto schermo (lo fanno le prove e le schermate): allora
        /// all'avvio non si applica la scelta ricordata.
        /// </summary>
        public static bool ModoSchermoDato(IReadOnlyList<string> argomenti)
        {
            if (argomenti == null) return false;
            foreach (string argomento in argomenti)
                foreach (string modo in ModiDelloSchermo)
                    if (string.Equals(argomento, modo, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
