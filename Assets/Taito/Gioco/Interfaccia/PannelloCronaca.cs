using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// "Che cosa e' successo" (T20): gli ultimi fatti della <see cref="Cronaca"/>, dal piu' recente, con un pallino
    /// del colore della parte di cui parlano. Clic su una riga: seleziona il suo isolato.
    /// </summary>
    public sealed class PannelloCronaca
    {
        public const int Righe = 5;

        private readonly VisualElement _contenuto;
        private readonly System.Action<int> _seleziona;

        public PannelloCronaca(VisualElement colonna, System.Action<int> seleziona)
        {
            _seleziona = seleziona;
            colonna.Add(Testo(Frasi.CheCosaESuccesso, "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        public void Ridisegna(Cronaca cronaca)
        {
            _contenuto.Clear();
            if (cronaca == null || cronaca.Fatti.Count == 0)
            {
                _contenuto.Add(Testo(Frasi.NienteAncora, "piccolo", "attenuato"));
                return;
            }

            foreach (FattoCronaca fatto in cronaca.Ultimi(Righe))
            {
                VisualElement riga = Blocco("riga", "riga-cronaca");
                VisualElement pallino = Blocco("pallino-cronaca");
                pallino.style.backgroundColor = fatto.Fazione == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci;
                riga.Add(pallino);
                riga.Add(Testo($"Sett. {fatto.Settimana} · {fatto.Testo}", "piccolo", "testo-cronaca"));
                if (fatto.Isolato.HasValue)
                {
                    int isolato = fatto.Isolato.Value;
                    riga.AddToClassList("cliccabile");
                    riga.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(isolato));
                }

                _contenuto.Add(riga);
            }
        }
    }
}
