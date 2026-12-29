using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>Il menu di partenza: rivale (anche a caso), durata, difficolta', seme, registro della partita.</summary>
    public sealed class Menu
    {
        // Rivale vivo 5: l'imprenditore prima di "A caso" (nel nucleo viene dopo, per non cambiare i numeri di oggi).
        private static readonly string[] Rivali = { "Banda del mercato", "Attivista rivale", "Imprenditore", "A caso" };
        private static readonly TipoRivale[] TipiRivali =
            { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore, TipoRivale.ACaso };
        private static readonly string[] Difficolta = { "Facile (8)", "Normale (10)", "Difficile (12)" };

        private readonly Avvio _avvio;
        private readonly VisualElement _schermo;
        private readonly Button[] _rivali = new Button[4];

        /// <summary>T62: il tipo di quartiere, con la sua regola sotto.</summary>
        private static readonly TipoQuartiere[] TipiQuartieri =
        {
            TipoQuartiere.Misto, TipoQuartiere.Povero, TipoQuartiere.Benestante, TipoQuartiere.MoltoUnito,
            TipoQuartiere.Diviso, TipoQuartiere.InCrisi, TipoQuartiere.ACaso
        };
        private readonly Button[] _quartieri = new Button[TipiQuartieri.Length];
        private readonly Label _regolaQuartiere;

        /// <summary>T63: chi sei, con la sua regola sotto.</summary>
        private static readonly TipoPartenza[] TipiPartenze = { TipoPartenza.Attivista, TipoPartenza.Negoziante, TipoPartenza.DallaStrada, TipoPartenza.ACaso };
        private readonly Button[] _partenze = new Button[TipiPartenze.Length];
        private readonly Label _regolaPartenza;
        private readonly Button[] _durate = new Button[Avvio.Durate.Length];
        private readonly Label _regolaDurata; // T71
        private readonly Button[] _difficolta = new Button[Avvio.TempiDelRivale.Length];
        private readonly TextField _seme;
        private readonly Label _errore;
        private readonly Button _inizia;

        /// <summary>Fermento 6d: "Riprendi" e il messaggio se non si puo'.</summary>
        private readonly Button _riprendi;
        private readonly Label _messaggioRiprendi;
        private readonly Button _registro, _incerti, _obiettivi, _muto, _barraAzioni, _mappaDiLegno, _sfocatura;
        private readonly Button _voceSchermo;
        private bool? _tuttoSchermo;

        public Menu(VisualElement schermo, Avvio avvio)
        {
            _avvio = avvio;
            _schermo = schermo;
            VisualElement scatola = Blocco("menu");
            // Quartieri diversi: con "Quartiere" e "Chi sei" il menu puo' essere piu' alto dello schermo: allora scorre.
            var scorre = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scorre.AddToClassList("menu-scorre");
            scorre.Add(scatola);
            // T66: «Inizia» e «Riprendi» sempre visibili, in fondo, fuori dalla parte che scorre.
            VisualElement colonna = Blocco("menu-colonna");
            colonna.Add(scorre);
            VisualElement piede = Blocco("menu", "menu-piede");
            colonna.Add(piede);
            schermo.Add(colonna);
            scatola.Add(Testo("Taitō", "titolo-grande"));
            scatola.Add(Testo("Il quartiere", "piccolo", "attenuato"));

            scatola.Add(Testo("Rivale", "sezione"));
            VisualElement rivali = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _rivali.Length; i++)
            {
                TipoRivale tipo = TipiRivali[i];
                _rivali[i] = Pulsante(Rivali[i], () => { _avvio.Rivale = tipo; Aggiorna(); }, "scelta-menu");
                rivali.Add(_rivali[i]);
            }

            scatola.Add(rivali);

            scatola.Add(Testo("Quartiere", "sezione"));
            VisualElement quartieri = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _quartieri.Length; i++)
            {
                TipoQuartiere tipo = TipiQuartieri[i];
                _quartieri[i] = Pulsante(Frasi.NomeQuartiere(tipo), () => { _avvio.Quartiere = tipo; Aggiorna(); }, "scelta-menu");
                quartieri.Add(_quartieri[i]);
            }

            scatola.Add(quartieri);
            _regolaQuartiere = Testo("", "piccolo", "attenuato", "regola-menu");
            scatola.Add(_regolaQuartiere);

            scatola.Add(Testo("Chi sei", "sezione"));
            VisualElement partenze = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _partenze.Length; i++)
            {
                TipoPartenza tipo = TipiPartenze[i];
                _partenze[i] = Pulsante(Frasi.NomePartenza(tipo), () => { _avvio.Partenza = tipo; Aggiorna(); }, "scelta-menu");
                partenze.Add(_partenze[i]);
            }

            scatola.Add(partenze);
            _regolaPartenza = Testo("", "piccolo", "attenuato", "regola-menu");
            scatola.Add(_regolaPartenza);

            scatola.Add(Testo("Durata (settimane)", "sezione"));
            VisualElement durate = Blocco("riga", "scelte-menu");
            for (int i = 0; i < _durate.Length; i++)
            {
                int durata = Avvio.Durate[i];
                _durate[i] = Pulsante(Frasi.VoceDurata(durata), () => { _avvio.Durata = durata; Aggiorna(); }, "scelta-menu");
                durate.Add(_durate[i]);
            }

            scatola.Add(durate);
            _regolaDurata = Testo("", "piccolo", "attenuato", "regola-menu");
            scatola.Add(_regolaDurata);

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

            // Fermento 6e: volume di effetti e musica, e muto; valgono subito e si ricordano.
            scatola.Add(Testo("Suoni", "sezione"));
            VisualElement suoni = Blocco("riga", "riga-centrata", "scelte-menu");
            suoni.Add(Cursore(Frasi.VoceEffetti, Suoni.VolumeEffetti, v => Suoni.VolumeEffetti = v));
            suoni.Add(Cursore(Frasi.VoceMusica, Suoni.VolumeMusica, v => Suoni.VolumeMusica = v));
            _muto = Pulsante("", () => { Suoni.Muto = !Suoni.Muto; _avvio.Suoni?.Applica(); Aggiorna(); }, "scelta-menu");
            suoni.Add(_muto);
            scatola.Add(suoni);

            // Fermento 6a: gli obiettivi guidati si riaccendono da qui.
            scatola.Add(Testo("Obiettivi", "sezione"));
            _obiettivi = Pulsante("", () => { Avvio.ObiettiviAccesi = !Avvio.ObiettiviAccesi; Aggiorna(); }, "scelta-menu");
            scatola.Add(_obiettivi);

            // T66: la barra delle azioni in basso, spenta all'inizio e ricordata (rete di sicurezza per la prova).
            scatola.Add(Testo("Barra delle azioni", "sezione"));
            _barraAzioni = Pulsante("", () => { BarraAzioni.Accesa = !BarraAzioni.Accesa; Aggiorna(); }, "scelta-menu");
            scatola.Add(_barraAzioni);

            // Paese di legno: la mappa di legno, accesa all'inizio e ricordata; spenta torna l'aspetto di prima (ripiego).
            scatola.Add(Testo("Mappa di legno", "sezione"));
            _mappaDiLegno = Pulsante("", () => { MappaDiLegno.Accesa = !MappaDiLegno.Accesa; Aggiorna(); }, "scelta-menu");
            scatola.Add(_mappaDiLegno);
            _sfocatura = Pulsante("", () => { MappaDiLegno.Sfocatura = !MappaDiLegno.Sfocatura; Aggiorna(); }, "scelta-menu");
            scatola.Add(_sfocatura);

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

            VisualElement pulsanti = Blocco("riga", "riga-centrata", "menu-piede-pulsanti");
            _inizia = Pulsante("Inizia", Inizia, "principale");
            pulsanti.Add(_inizia);
            _riprendi = Pulsante("", Riprendi, "scelta-menu", "riprendi");
            pulsanti.Add(_riprendi);
#if !UNITY_EDITOR
            // Solo nel gioco compilato (T24): nell'Editor si esce da Play.
            pulsanti.Add(Pulsante("Esci", UnityEngine.Application.Quit, "scelta-menu", "esci"));
#endif
            piede.Add(pulsanti);
            _messaggioRiprendi = Testo("", "piccolo", "errore");
            piede.Add(_messaggioRiprendi);
        }

        /// <summary>Si apre con le scelte dell'ultima partita: lo stesso seme si rigioca subito.</summary>
        public void Apri()
        {
            string riprendi = Avvio.VoceRiprendi();
            _riprendi.text = riprendi ?? "";
            Elementi.Mostra(_riprendi, riprendi != null);
            _messaggioRiprendi.text = "";
            Elementi.Mostra(_messaggioRiprendi, false);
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
            for (int i = 0; i < _rivali.Length; i++) _rivali[i].EnableInClassList("scelto", _avvio.Rivale == TipiRivali[i]);
            for (int i = 0; i < _quartieri.Length; i++) _quartieri[i].EnableInClassList("scelto", _avvio.Quartiere == TipiQuartieri[i]);
            var par = new ParametriSimulazione();
            _regolaQuartiere.text = Frasi.RegolaQuartiere(_avvio.Quartiere, par);
            for (int i = 0; i < _partenze.Length; i++) _partenze[i].EnableInClassList("scelto", _avvio.Partenza == TipiPartenze[i]);
            _regolaPartenza.text = Frasi.RegolaPartenza(_avvio.Partenza, par);
            for (int i = 0; i < _durate.Length; i++) _durate[i].EnableInClassList("scelto", _avvio.Durata == Avvio.Durate[i]);
            _regolaDurata.text = Frasi.RegolaDurata(_avvio.Durata, par);
            for (int i = 0; i < _difficolta.Length; i++) _difficolta[i].EnableInClassList("scelto", _avvio.TempoRivale == Avvio.TempiDelRivale[i]);
            _barraAzioni.text = Frasi.VoceBarraAzioni(BarraAzioni.Accesa); // T66
            _barraAzioni.EnableInClassList("scelto", BarraAzioni.Accesa);
            _mappaDiLegno.text = Frasi.VoceMappaDiLegno(MappaDiLegno.Accesa);
            _mappaDiLegno.EnableInClassList("scelto", MappaDiLegno.Accesa);
            _sfocatura.text = Frasi.VoceSfocatura(MappaDiLegno.Sfocatura);
            _sfocatura.EnableInClassList("scelto", MappaDiLegno.Sfocatura);
            _sfocatura.SetEnabled(MappaDiLegno.Accesa);
            bool incerti = Avvio.IncertiNascosti;
            _incerti.text = Frasi.VoceIncerti(incerti);
            _incerti.EnableInClassList("scelto", incerti);
            _muto.text = Frasi.VoceMuto(Suoni.Muto);
            _muto.EnableInClassList("scelto", Suoni.Muto);
            _obiettivi.text = Frasi.VoceObiettivi(Avvio.ObiettiviAccesi);
            _obiettivi.EnableInClassList("scelto", Avvio.ObiettiviAccesi);
            bool registro = Avvio.RegistroAcceso;
            _registro.text = registro ? "Registra la partita: sì" : "Registra la partita: no";
            _registro.EnableInClassList("scelto", registro);
            bool valido = int.TryParse(_seme.value, out _);
            Elementi.Mostra(_errore, !valido);
            _inizia.SetEnabled(valido);
        }

        private Slider Cursore(string nome, float valore, System.Action<float> cambia)
        {
            var cursore = new Slider(nome, 0f, 1f) { value = valore };
            cursore.AddToClassList("cursore-suoni");
            cursore.RegisterValueChangedCallback(e =>
            {
                cambia(e.newValue);
                _avvio.Suoni?.Applica();
            });
            return cursore;
        }

        private void Riprendi()
        {
            string errore = _avvio.Riprendi();
            _messaggioRiprendi.text = errore ?? "";
            Elementi.Mostra(_messaggioRiprendi, errore != null);
        }

        private void Inizia()
        {
            if (!int.TryParse(_seme.value, out int seme)) return;
            _avvio.Seme = seme;
            _avvio.Inizia();
        }
    }
}
