using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Rivale vivo 4: nel pannello del rivale la tregua in corso e la finestra «Tratta»: che cosa proponi, quali isolati,
    /// quanti crediti, che cosa continua da solo durante la tregua (correzione 4), e la risposta prevista con le due
    /// ragioni che pesano di piu', prima di spendere la mezza giornata.
    /// </summary>
    public sealed partial class PannelloRivale
    {
        private static readonly int[] CreditiPossibili = { 0, 50, 100, 200, -50, -100, -200 };

        private Partita _p;
        private bool _aperta, _confermaRottura;
        private readonly ConfermaTratta _confermaProposta = new ConfermaTratta(); // T60
        private string _avvisoProposta;
        private TipoProposta _tipo = TipoProposta.Tregua;
        private int _crediti;
        private int _mio = Azione.Nessuno, _suo = Azione.Nessuno;

        private void Trattativa(Partita p)
        {
            if (!p.Parametri.Trattare || !p.Fazione(IdFazione.Rivale).InScena) return;
            if (Frasi.TreguaInCorso(p) is string tregua)
            {
                _contenuto.Add(Testo(tregua, "piccolo", "tregua"));
                if (Frasi.IntenzioneDiTradire(p) is string intenzione) _contenuto.Add(Testo(intenzione, "piccolo", "voce"));
                RompiLaTregua(p);
            }

            if (Frasi.UltimaRisposta(p) is string risposta) _contenuto.Add(Testo(risposta, "piccolo"));
            _contenuto.Add(Pulsante(_aperta ? "Chiudi" : "Tratta", () =>
            {
                _aperta = !_aperta;
                Ridisegna(_p);
            }, "velocita", "pulsante-tratta"));
            if (_aperta) Finestra(p);
        }

        private void RompiLaTregua(Partita p)
        {
            var riga = Blocco("riga", "scelte");
            if (!_confermaRottura)
            {
                riga.Add(Pulsante("Rompi la tregua", () =>
                {
                    _confermaRottura = true;
                    Ridisegna(_p);
                }, "velocita"));
            }
            else
            {
                _contenuto.Add(Testo("Rischio: " + Frasi.Rischio(TipoAzione.RompereLaTregua, p.Parametri, p.Rivale), "azione-rischio"));
                riga.Add(Pulsante("Sì, rompila", () =>
                {
                    _confermaRottura = false;
                    _fai?.Invoke(Azione.RompiLaTregua(IdFazione.Giocatore));
                    Ridisegna(_p);
                }, "velocita"));
                riga.Add(Pulsante("No", () =>
                {
                    _confermaRottura = false;
                    Ridisegna(_p);
                }, "velocita"));
            }

            _contenuto.Add(riga);
        }

        private void Finestra(Partita p)
        {
            var finestra = Blocco("finestra-tratta");
            _contenuto.Add(finestra);
            var tipi = Blocco("riga", "scelte");
            foreach (TipoProposta t in new[] { TipoProposta.Tregua, TipoProposta.Scambio, TipoProposta.Lasciare })
                tipi.Add(Scelta(Frasi.NomeProposta(t), _tipo == t, () =>
                {
                    _tipo = t;
                    _mio = _suo = Azione.Nessuno;
                    _crediti = 0;
                }));
            finestra.Add(tipi);
            finestra.Add(Testo(Frasi.EffettoProposta(_tipo, p), "azione-effetto"));

            const IdFazione io = IdFazione.Giocatore, lui = IdFazione.Rivale;
            if (_tipo == TipoProposta.Scambio)
            {
                finestra.Add(Testo("Il tuo isolato:", "piccolo"));
                finestra.Add(Isolati(p, i => i.TenutoDa == io && i.Id != p.Fazione(io).IsolatoDiPartenza, _mio, id => _mio = id));
                finestra.Add(Testo("Il suo isolato:", "piccolo"));
                finestra.Add(Isolati(p, i => i.TenutoDa == lui && i.Id != p.Fazione(lui).IsolatoDiPartenza, _suo, id => _suo = id));
            }
            else if (_tipo == TipoProposta.Lasciare)
            {
                finestra.Add(Testo("Quale isolato:", "piccolo"));
                finestra.Add(Isolati(p, i => DaLasciare(p, i.Id), _mio, id => _mio = id));
            }

            if (_tipo != TipoProposta.Lasciare)
            {
                var crediti = Blocco("riga", "scelte");
                foreach (int c in CreditiPossibili)
                    crediti.Add(Scelta(c == 0 ? "0" : c > 0 ? $"dai {c}" : $"chiedi {-c}", _crediti == c, () => _crediti = c));
                finestra.Add(Testo("Crediti:", "piccolo"));
                finestra.Add(crediti);
            }

            if (_tipo == TipoProposta.Tregua)
            {
                List<string> effetti = Frasi.EffettiCheContinuano(p);
                finestra.Add(Testo(effetti.Count == 0
                    ? "Durante la tregua non continua niente da solo tra i vostri isolati."
                    : "Durante la tregua continua da solo: " + string.Join("; ", effetti) + ".", "azione-rischio"));
            }

            Azione azione = Azione.Tratta(io, _tipo, _crediti, _mio, _suo);
            MotivoRifiuto motivo = p.PuoFare(azione);
            bool sensata = motivo == MotivoRifiuto.Nessuno || motivo == MotivoRifiuto.TempoInsufficiente
                           || motivo == MotivoRifiuto.DenaroInsufficiente || motivo == MotivoRifiuto.TroppoPresto;
            if (sensata) finestra.Add(Testo(Frasi.Previsione(p.Prevedi(azione), p, _tipo), "piccolo", "previsione"));
            if (motivo != MotivoRifiuto.Nessuno) finestra.Add(Testo(Frasi.RifiutoAzione(TipoAzione.Trattare, motivo, p), "azione-spenta"));
            if (_avvisoProposta != null) finestra.Add(Testo(_avvisoProposta, "azione-rischio", "conferma-proposta"));

            Button proponi = Pulsante($"Proponi ({Frasi.Costo(p.CostoDi(azione).Tempo, 0)})", () =>
            {
                // T60: con previsione 0 serve un secondo clic sulla stessa proposta.
                _avvisoProposta = _confermaProposta.Controlla(_p, azione);
                if (_avvisoProposta != null)
                {
                    Ridisegna(_p);
                    return;
                }

                _fai?.Invoke(azione);
                _aperta = false;
                Ridisegna(_p);
            }, "principale");
            proponi.SetEnabled(motivo == MotivoRifiuto.Nessuno);
            finestra.Add(proponi);
        }

        private static bool DaLasciare(Partita p, int isolato)
        {
            MotivoRifiuto m = p.PuoFare(Azione.Tratta(IdFazione.Giocatore, TipoProposta.Lasciare, 0, isolato));
            return m != MotivoRifiuto.BersaglioNonValido && m != MotivoRifiuto.NienteDaLasciare && m != MotivoRifiuto.GiaLasciato;
        }

        private VisualElement Isolati(Partita p, System.Func<Isolato, bool> filtro, int scelto, System.Action<int> scegli)
        {
            var riga = Blocco("riga", "scelte");
            foreach (Isolato i in p.Quartiere.Isolati)
                if (filtro(i))
                {
                    int id = i.Id;
                    riga.Add(Scelta(id.ToString(), scelto == id, () =>
                    {
                        scegli(id);
                        _seleziona?.Invoke(id);
                    }));
                }

            if (riga.childCount == 0) riga.Add(Testo("nessuno", "piccolo", "attenuato"));
            return riga;
        }

        private Button Scelta(string testo, bool scelta, System.Action clic)
        {
            Button b = Pulsante(testo, () =>
            {
                clic();
                _avvisoProposta = null; // T60: cambiata la proposta, l'avviso del secondo clic non vale piu'
                _confermaProposta.Annulla();
                Ridisegna(_p);
            }, "velocita");
            b.EnableInClassList("scelto", scelta);
            return b;
        }
    }
}
