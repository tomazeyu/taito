using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>"Il rivale": chi e', quanto e' forte e l'ultima voce (§4.1, V49).</summary>
    public sealed class PannelloRivale
    {
        private readonly VisualElement _contenuto;

        public PannelloRivale(VisualElement colonna)
        {
            colonna.Add(Testo("IL RIVALE", "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        public void Ridisegna(Partita p)
        {
            _contenuto.Clear();
            Fazione rivale = p.Fazione(IdFazione.Rivale);
            int uomini = p.UominiTotali(IdFazione.Rivale);
            string forza = uomini > 0 ? $" · {uomini} uomini" : "";
            _contenuto.Add(Testo($"{Frasi.NomeRivale(p.Rivale)}{forza}", "piccolo"));
            if (!rivale.InScena) _contenuto.Add(Testo(Frasi.RivaleFuoriScena, "piccolo", "attenuato"));

            Voce ultima = null;
            foreach (Voce voce in p.Voci)
                if (voce.Fazione == IdFazione.Rivale) ultima = voce;

            _contenuto.Add(ultima == null
                ? Testo(Frasi.NessunaVoce, "piccolo", "attenuato")
                : Testo($"Settimana {ultima.Settimana}: {Frasi.Voce(ultima, p.Rivale)}", "piccolo", "voce"));
        }
    }
}
