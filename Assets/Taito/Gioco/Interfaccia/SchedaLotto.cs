using System;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Il menu di un lotto. Parte 4 (T40) lo apriva accanto al lotto; fermento 0.2 lo mette nella colonna di destra, al
    /// posto della scheda dell'isolato, cosi' non copre mai la mappa. Una riga breve per edificio (segno, nome, costo piu'
    /// basso, motivo se e' spento); un clic apre sotto le versioni con tempo, mantenimento ed effetto. Puntando una
    /// versione, <see cref="Puntata"/> dice che cosa mostrare in trasparenza sulla mappa. Demolire chiede un secondo clic.
    /// Il contenuto viene da <see cref="MenuDelLotto"/>.
    /// </summary>
    public sealed class SchedaLotto
    {
        private readonly Action<Azione> _fai;
        private readonly Action _ridisegna;
        private readonly Suggerimento _suggerimento;
        private readonly Func<System.Collections.Generic.IReadOnlyList<string>> _nomi;
        private int _isolato = -1, _lotto = -1;
        private TipoEdificio? _aperto;
        private Azione _daConfermare;

        public SchedaLotto(Action<Azione> fai, Action ridisegna, Suggerimento suggerimento,
            Func<System.Collections.Generic.IReadOnlyList<string>> nomi = null)
        {
            _nomi = nomi;
            _fai = fai;
            _ridisegna = ridisegna;
            _suggerimento = suggerimento;
        }

        public bool Aperta => _isolato >= 0;
        public int Isolato => _isolato;
        public int Lotto => _lotto;

        /// <summary>La versione sotto il mouse (per l'edificio in trasparenza sulla mappa), o null.</summary>
        public VoceLotto Puntata { get; private set; }

        public void Apri(int isolato, int lotto)
        {
            if (_isolato != isolato || _lotto != lotto) _aperto = null;
            _isolato = isolato;
            _lotto = lotto;
            _daConfermare = null;
            Puntata = null;
        }

        public void Chiudi()
        {
            _isolato = _lotto = -1;
            _aperto = null;
            _daConfermare = null;
            Puntata = null;
        }

        /// <summary>Disegna il menu nella colonna di destra, al posto della scheda.</summary>
        public void Ridisegna(VisualElement colonna, Partita p)
        {
            colonna.Clear();
            // La versione puntata resta tale dopo il ridisegno (il mouse non si e' mosso): si ritrova per l'azione.
            Azione puntata = Puntata?.Voce.Azione;
            Puntata = null;
            var scorre = new ScrollView(ScrollViewMode.Vertical);
            scorre.AddToClassList("scheda-scorre");
            colonna.Add(scorre);
            VisualElement dentro = Blocco("scheda-fissa");
            scorre.Add(dentro);

            ContenutoLotto menu = MenuDelLotto.Di(p, _isolato, _lotto, _nomi?.Invoke());
            dentro.Add(Pulsante(Frasi.TornaAllaScheda(_isolato), () =>
            {
                Chiudi();
                _ridisegna();
            }, "azione-riga", "torna-scheda"));
            dentro.Add(Testo(menu.Titolo, "titolo"));
            foreach (string riga in menu.Righe) dentro.Add(Testo(riga, "piccolo"));

            if (menu.Gruppi.Count > 0) dentro.Add(Testo(Frasi.CheCosaCostruire, "sezione"));
            foreach (GruppoLotto gruppo in menu.Gruppi)
            {
                dentro.Add(RigaGruppo(gruppo));
                if (_aperto != gruppo.Edificio) continue;
                // Fermento 1.0: intero e piccolo della stessa versione uno accanto all'altro.
                for (int i = 0; i < gruppo.Versioni.Count; i++)
                {
                    VoceLotto versione = gruppo.Versioni[i];
                    VoceLotto piccolo = i + 1 < gruppo.Versioni.Count && gruppo.Versioni[i + 1].Piccolo
                                        && gruppo.Versioni[i + 1].Voce.Tipo == versione.Voce.Tipo
                        ? gruppo.Versioni[++i]
                        : null;
                    foreach (VoceLotto v in new[] { versione, piccolo })
                        if (v != null && puntata != null && v.Voce.Azione == puntata) Puntata = v;
                    if (piccolo == null)
                    {
                        dentro.Add(Voce(versione, p, true));
                        continue;
                    }

                    // Il nome della versione sopra la coppia; nei due pulsanti solo "Intero" e "Piccolo" (se no non ci sta).
                    string titolo = Frasi.TitoloCoppia(versione.Voce.Tipo);
                    if (titolo != null) dentro.Add(Testo(titolo, "titolo-coppia"));
                    VisualElement coppia = Blocco("riga", "coppia-versioni");
                    coppia.Add(Voce(versione, p, true, Frasi.VersioneIntera));
                    coppia.Add(Voce(piccolo, p, true, Frasi.VersionePiccola));
                    dentro.Add(coppia);
                }
            }

            if (menu.Voci.Count > 0) dentro.Add(Testo(Frasi.CheCosaFare, "sezione"));
            foreach (VoceLotto voce in menu.Voci) dentro.Add(Voce(voce, p, false));
        }

        private VisualElement RigaGruppo(GruppoLotto gruppo)
        {
            bool aperto = _aperto == gruppo.Edificio;
            Button riga = Pulsante("", () =>
            {
                _aperto = aperto ? (TipoEdificio?)null : gruppo.Edificio;
                _ridisegna();
            }, "azione-riga", "gruppo-lotto");
            riga.EnableInClassList("aperto", aperto);
            riga.EnableInClassList("spento", gruppo.Motivo != null);
            VisualElement segno = Blocco("segno-edificio");
            segno.style.backgroundColor = ColoreDi(gruppo.Edificio);
            riga.Add(segno);
            riga.Add(Testo((aperto ? "▾ " : "▸ ") + Frasi.Maiuscola(gruppo.Nome), "gruppo-lotto-nome"));
            riga.Add(Testo(gruppo.Motivo ?? Frasi.DaCrediti(gruppo.CostoMinimo), "gruppo-lotto-costo"));
            return riga;
        }

        /// <summary>L'icona della riga: il colore dell'edificio come sulla mappa (il prato per il parco).</summary>
        private static UnityEngine.Color ColoreDi(TipoEdificio tipo)
        {
            int rgb = tipo == TipoEdificio.Parco
                ? ParcoSullaMappa.Colore(ParcoSullaMappa.Forma.Prato)
                : EdificiSullaMappa.Di(tipo, EdificiSullaMappa.Stato.Aperto)[0].Colore;
            return new UnityEngine.Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
        }

        private VisualElement Voce(VoceLotto voce, Partita p, bool versione, string nomeCorto = null)
        {
            bool conferma = voce.Conferma && _daConfermare == voce.Voce.Azione;
            Button pulsante = Pulsante("", () => Clic(voce), "azione", "voce-lotto");
            pulsante.EnableInClassList("versione-lotto", versione);
            pulsante.EnableInClassList("spento", !voce.Voce.Possibile);
            pulsante.EnableInClassList("conferma", conferma);
            VisualElement testa = Blocco("riga", "azione-testa");
            testa.Add(Testo(conferma ? $"Conferma: {Frasi.Minuscola(voce.Nome)}" : nomeCorto ?? voce.Nome, "azione-nome"));
            testa.Add(CostoBreve(voce.Voce.Tempo, voce.Voce.Denaro));
            pulsante.Add(testa);
            if (voce.Settimane > 0) pulsante.Add(Testo($"{Frasi.TempiLotto(voce)} · {voce.Effetto}", "azione-effetto"));
            if (!voce.Voce.Possibile)
                pulsante.Add(Testo(Frasi.RifiutoAzione(voce.Voce.Tipo, voce.Voce.Motivo, p), "azione-spenta"));
            else if (conferma)
                pulsante.Add(Testo(voce.Effetto, "azione-rischio"));
            _suggerimento?.Collega(pulsante, () => EffettoERischio(voce.Voce.Tipo, p, voce.Nome, voce.Voce.Azione.Bersaglio));
            if (versione)
            {
                pulsante.RegisterCallback<MouseEnterEvent>(_ => Puntata = voce);
                pulsante.RegisterCallback<MouseLeaveEvent>(_ =>
                {
                    if (Puntata == voce) Puntata = null;
                });
            }

            return pulsante;
        }

        private void Clic(VoceLotto voce)
        {
            if (!voce.Voce.Possibile) return;
            if (voce.Conferma && _daConfermare != voce.Voce.Azione)
            {
                _daConfermare = voce.Voce.Azione;
                _ridisegna();
                return;
            }

            _daConfermare = null;
            Puntata = null;
            _fai(voce.Voce.Azione);
            _ridisegna();
        }
    }
}
