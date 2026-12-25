using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// "Che cosa e' successo" (T20): gli ultimi fatti della <see cref="Cronaca"/>, dal piu' recente, con un pallino
    /// del colore della parte di cui parlano. Clic su una riga: seleziona il suo isolato.
    /// Con un evento aperto sale subito sotto l'evento, con le ultime <see cref="RigheConEvento"/> righe: in fondo
    /// alla colonna finirebbe fuori vista.
    /// </summary>
    public sealed class PannelloCronaca
    {
        public const int Righe = 5;
        public const int RigheConEvento = 2;

        private readonly VisualElement _blocco, _contenuto, _colonna;
        private readonly System.Action<int> _seleziona;

        public PannelloCronaca(VisualElement colonna, System.Action<int> seleziona)
        {
            _seleziona = seleziona;
            _colonna = colonna;
            _blocco = Blocco();
            _blocco.Add(Testo(Frasi.CheCosaESuccesso, "sezione"));
            _contenuto = Blocco();
            _blocco.Add(_contenuto);
            colonna.Add(_blocco);
        }

        /// <param name="sottoLEvento">L'elemento dell'evento, se e' aperto: la cronaca va subito dopo. Null: in fondo.</param>
        public void Ridisegna(Cronaca cronaca, VisualElement sottoLEvento = null)
        {
            if (sottoLEvento != null)
            {
                VisualElement genitore = sottoLEvento.parent;
                genitore.Insert(genitore.IndexOf(sottoLEvento) + 1, _blocco);
            }
            else if (_blocco.parent != _colonna)
            {
                _colonna.Add(_blocco);
            }

            int righe = sottoLEvento != null ? RigheConEvento : Righe;
            _contenuto.Clear();
            if (cronaca == null || cronaca.Fatti.Count == 0)
            {
                _contenuto.Add(Testo(Frasi.NienteAncora, "piccolo", "attenuato"));
                return;
            }

            foreach (FattoCronaca fatto in cronaca.Ultimi(righe))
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
