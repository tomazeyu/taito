using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>Il menu di partenza: rivale (anche a caso), durata, difficolta', seme, registro della partita.</summary>
    public sealed class Menu
    {
        private static readonly string[] Rivali = { "Banda del mercato", "Attivista rivale", "A caso" };
        private static readonly string[] Difficolta = { "Facile (8)", "Normale (10)", "Difficile (12)" };

        private readonly Avvio _avvio;
        private readonly VisualElement _schermo;
        private readonly Button[] _rivali = new Button[3];
        private readonly Button[] _durate = new Button[Avvio.Durate.Length];
        private readonly Button[] _difficolta = new Button[Avvio.TempiDelRivale.Length];
        private readonly TextField _seme;
        private readonly Label _errore;
        private readonly Button _inizia;
        private readonly Button _registro, _incerti;
        private readonly Button _voceSchermo;
        private bool? _tuttoSchermo;

        public Menu(VisualElement schermo, Avvio avvio)
        {
            _avvio = avvio;
            _schermo = schermo;
            VisualElement scatola = Blocco("menu");
            schermo.Add(scatola);
            scatola.Add(Testo("Taitō", "titolo-grande"));
            scatola.Add(Testo("Il quartiere", "piccolo", "attenuato"));
            if (Frasi.NotaSulRivale != null) scatola.Add(Testo(Frasi.NotaSulRivale, "piccolo", "attenuato"));

            scatola.Add(Testo("Rivale", "sezione"));
            VisualElement rivali = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _rivali.Length; i++)
            {
                var tipo = (TipoRivale)i;
                _rivali[i] = Pulsante(Rivali[i], () => { _avvio.Rivale = tipo; Aggiorna(); }, "scelta-menu");
                rivali.Add(_rivali[i]);
            }

            scatola.Add(rivali);

            scatola.Add(Testo("Durata (settimane)", "sezione"));
            VisualElement durate = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _durate.Length; i++)
            {
                int durata = Avvio.Durate[i];
                _durate[i] = Pulsante(durata.ToString(), () => { _avvio.Durata = durata; Aggiorna(); }, "scelta-menu");
                durate.Add(_durate[i]);
            }

            scatola.Add(durate);

            scatola.Add(Testo("Difficoltà (mezze giornate del rivale a settimana)", "sezione"));
            VisualElement difficolta = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _difficolta.Length; i++)
            {
                int tempo = Avvio.TempiDelRivale[i];
                _difficolta[i] = Pulsante(Difficolta[i], () => { _avvio.TempoRivale = tempo; Aggiorna(); }, "scelta-menu");
                difficolta.Add(_difficolta[i]);
            }

            scatola.Add(difficolta);

            scatola.Add(Testo("Seme (stesso seme, stessa partita)", "sezione"));
            _seme = new TextField { maxLength = 9 };
            _seme.AddToClassList("seme");
            _seme.RegisterValueChangedCallback(_ => Aggiorna());
            scatola.Add(_seme);
            _errore = Testo("Il seme deve essere un numero intero.", "piccolo", "errore");
            scatola.Add(_errore);

            // Fermento 3c: si puo' giocare vedendo tutto.
            scatola.Add(Testo("Incerti", "sezione"));
            _incerti = Pulsante("", () => { Avvio.IncertiNascosti = !Avvio.IncertiNascosti; Aggiorna(); }, "scelta-menu");
            scatola.Add(_incerti);

            scatola.Add(Testo("Registro", "sezione"));
            _registro = Pulsante("", () => { Avvio.RegistroAcceso = !Avvio.RegistroAcceso; Aggiorna(); }, "scelta-menu");
            scatola.Add(_registro);
            scatola.Add(Testo(Avvio.CartellaPartite, "piccolo", "attenuato"));

            // T33: tutto schermo o finestra; anche con F11 e Alt+Invio, e con il pulsante nella barra in alto.
            scatola.Add(Testo("Schermo", "sezione"));
            _voceSchermo = Pulsante("", () => { _avvio.Schermo.Cambia(); AggiornaSchermo(); }, "scelta-menu");
            _voceSchermo.SetEnabled(Schermo.Attivo);
            scatola.Add(_voceSchermo);
            if (!Schermo.Attivo) scatola.Add(Testo("Solo nel gioco compilato: nell'Editor la finestra è quella di Unity.", "piccolo", "attenuato"));

            _inizia = Pulsante("Inizia", Inizia, "principale");
            scatola.Add(_inizia);
#if !UNITY_EDITOR
            // Solo nel gioco compilato (T24): nell'Editor si esce da Play.
            scatola.Add(Pulsante("Esci", UnityEngine.Application.Quit, "scelta-menu", "esci"));
#endif
        }

        /// <summary>Si apre con le scelte dell'ultima partita: lo stesso seme si rigioca subito.</summary>
        public void Apri()
        {
            _seme.SetValueWithoutNotify(_avvio.Seme.ToString());
            Aggiorna();
        }

        public void Mostra(bool visibile) => Elementi.Mostra(_schermo, visibile);

        /// <summary>Ogni fotogramma: F11 o Alt+Invio possono cambiare il modo anche con il menu aperto.</summary>
        public void AggiornaSchermo()
        {
            bool tutto = _avvio.Schermo.TuttoSchermo;
            if (_tuttoSchermo == tutto) return;
            _tuttoSchermo = tutto;
            _voceSchermo.text = Frasi.VoceSchermo(tutto);
            _voceSchermo.EnableInClassList("scelto", tutto);
        }

        private void Aggiorna()
        {
            for (int i = 0; i < _rivali.Length; i++) _rivali[i].EnableInClassList("scelto", (int)_avvio.Rivale == i);
            for (int i = 0; i < _durate.Length; i++) _durate[i].EnableInClassList("scelto", _avvio.Durata == Avvio.Durate[i]);
            for (int i = 0; i < _difficolta.Length; i++) _difficolta[i].EnableInClassList("scelto", _avvio.TempoRivale == Avvio.TempiDelRivale[i]);
            bool incerti = Avvio.IncertiNascosti;
            _incerti.text = Frasi.VoceIncerti(incerti);
            _incerti.EnableInClassList("scelto", incerti);
            bool registro = Avvio.RegistroAcceso;
            _registro.text = registro ? "Registra la partita: sì" : "Registra la partita: no";
            _registro.EnableInClassList("scelto", registro);
            bool valido = int.TryParse(_seme.value, out _);
            Elementi.Mostra(_errore, !valido);
            _inizia.SetEnabled(valido);
        }

        private void Inizia()
        {
            if (!int.TryParse(_seme.value, out int seme)) return;
            _avvio.Seme = seme;
            _avvio.Inizia();
        }
    }
}
