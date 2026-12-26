using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// In alto al centro della mappa, sotto la riga dell'azione in mano (T27): chi tiene abbastanza isolati, tra quante
    /// settimane finisce, una casella per settimana. Arancione se perdi, azzurro se vinci. Un clic seleziona l'isolato
    /// di quella fazione piu' vicino a essere perso.
    /// </summary>
    public sealed class AvvisoDelConto
    {
        private readonly VisualElement _elemento, _caselle;
        private readonly Label _titolo, _riga;
        private int? _isolato;

        public AvvisoDelConto(VisualElement contenitore, System.Action<int> seleziona)
        {
            _elemento = new VisualElement { name = "avviso-conto" };
            _elemento.AddToClassList("avviso-conto");
            _titolo = Testo("", "avviso-conto-titolo");
            _caselle = new VisualElement();
            _caselle.AddToClassList("avviso-conto-caselle");
            _riga = Testo("", "avviso-conto-riga");
            var sopra = new VisualElement();
            sopra.AddToClassList("avviso-conto-sopra");
            sopra.Add(_titolo);
            sopra.Add(_caselle);
            _elemento.Add(sopra);
            _elemento.Add(_riga);
            _elemento.RegisterCallback<ClickEvent>(_ =>
            {
                if (_isolato.HasValue) seleziona(_isolato.Value);
            });
            contenitore.Add(_elemento);
            Mostra(_elemento, false);
        }

        public Conto Conto { get; private set; }

        public void Ridisegna(Partita p)
        {
            Conto = p == null ? null : ContoDellaVittoria.Di(p);
            Mostra(_elemento, Conto != null);
            if (Conto == null) return;

            _isolato = Conto.IsolatoDebole;
            _elemento.EnableInClassList("tuo", Conto.Fazione == IdFazione.Giocatore);
            _titolo.text = Conto.Titolo;
            _riga.text = Conto.Riga;
            _caselle.Clear();
            for (int i = 0; i < Conto.Servono; i++)
            {
                var casella = new VisualElement();
                casella.AddToClassList("avviso-conto-casella");
                casella.EnableInClassList("piena", i < Conto.DiFila);
                _caselle.Add(casella);
            }
        }
    }
}
