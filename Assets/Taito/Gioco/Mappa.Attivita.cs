using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 1.0b e 1b: le macerie nelle caselle e le attivita' sulla mappa, con le forme di
    /// <see cref="EdificiSullaMappa"/>. Le attivita' nelle caselle prendono il clic per la loro casella; bancarella e
    /// bottega, sul marciapiede, per se stesse (<see cref="MenuDelLotto.LottoDellAttivita"/>). [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const int BandieraTua = 0x3B82F6, BandieraRivale = 0xF97316;

        private readonly Dictionary<(int Isolato, int Casella), GameObject> _macerie = new Dictionary<(int, int), GameObject>();
        private readonly Dictionary<(int Isolato, int Casella), GameObject> _palazzi = new Dictionary<(int, int), GameObject>(); // T64

        private readonly Dictionary<(int Id, int Livello, EdificiSullaMappa.Stato Stato, bool Spenta, int Padrone), GameObject> _attivita =
            new Dictionary<(int, int, EdificiSullaMappa.Stato, bool, int), GameObject>();

        private readonly List<GameObject> _attivitaAccese = new List<GameObject>();

        private void AggiornaMacerieEAttivita(float altezza)
        {
            if (_partita == null) return;
            foreach (GameObject oggetto in _attivitaAccese) Attiva(oggetto, false);
            _attivitaAccese.Clear();
            int settimana = _partita.SettimanaInCorso;
            int caselle = EdificiSullaMappa.CaselleDisegnate(_partita.NumeroCaselle);

            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                for (int c = 0; c < caselle; c++)
                {
                    // T64: il palazzo dell'investitore, per sempre.
                    if (isolato.Palazzo(c) && !_palazzi.ContainsKey((isolato.Id, c)))
                    {
                        List<EdificiSullaMappa.Pezzo> pezziPalazzo = EdificiSullaMappa.Palazzo();
                        GameObject palazzo = CreaEdificio(isolato.Id, c, $"palazzo {c + 1}", pezziPalazzo);
                        RegistraLegno(palazzo, isolato.Id, c, "palazzo", _ => EdificiDiLegno.PalazzoNelLotto());
                        Metti(palazzo, isolato.Id, c, 1, false, 1f);
                        Attiva(palazzo, true); // CreaEdificio lo crea spento
                        _palazzi[(isolato.Id, c)] = palazzo;
                    }

                    bool ci = isolato.Macerie(c);
                    if (!ci && !_macerie.ContainsKey((isolato.Id, c))) continue;
                    if (!_macerie.TryGetValue((isolato.Id, c), out GameObject macerie))
                    {
                        List<EdificiSullaMappa.Pezzo> pezziMacerie = EdificiSullaMappa.Macerie();
                        macerie = CreaEdificio(isolato.Id, c, $"macerie {c + 1}", pezziMacerie);
                        RegistraLegno(macerie, isolato.Id, c, "macerie", _ => EdificiDiLegno.MacerieNelLotto());
                        Metti(macerie, isolato.Id, c, 1, false, 1f);
                        _macerie[(isolato.Id, c)] = macerie;
                    }

                    Attiva(macerie, ci);
                }

                int sulMarciapiede = 0;
                foreach (Attivita a in isolato.Attivita)
                {
                    bool cantiere = a.InCantiere(settimana);
                    int prima = a.LivelloPronto(settimana);
                    // Mentre cresce, il livello di prima funziona: la bancarella resta sul marciapiede accanto al cantiere.
                    if (cantiere && prima == 1 && a.Casella >= 0)
                        Disegna(a, isolato.Id, 1, EdificiSullaMappa.Stato.Aperto, -1, ref sulMarciapiede, altezza);
                    EdificiSullaMappa.Stato stato = cantiere ? EdificiSullaMappa.Stato.Cantiere
                        : a.Chiusa(settimana) || a.InSciopero ? EdificiSullaMappa.Stato.Chiuso : EdificiSullaMappa.Stato.Aperto;
                    Disegna(a, isolato.Id, cantiere ? a.Livello : prima, stato, a.Casella, ref sulMarciapiede, altezza);
                }
            }
        }

        private void Disegna(Attivita a, int isolato, int livello, EdificiSullaMappa.Stato stato, int casella, ref int sulMarciapiede, float altezza)
        {
            bool spenta = stato == EdificiSullaMappa.Stato.Aperto && _partita.Soffocata(a, _partita.SettimanaInCorso);
            int padrone = a.Di == IdFazione.Giocatore ? BandieraTua : a.Di == IdFazione.Rivale ? BandieraRivale : -1;
            bool marciapiede = casella < 0 || livello <= 1;
            var chiave = (a.Id, livello, stato, spenta, padrone);
            if (!_attivita.TryGetValue(chiave, out GameObject oggetto))
            {
                List<EdificiSullaMappa.Pezzo> pezzi = EdificiSullaMappa.Attivita(a.Ramo, livello, stato, padrone, spenta);
                int lotto = marciapiede ? MenuDelLotto.LottoDellAttivita(a.Id) : casella;
                oggetto = CreaEdificio(isolato, lotto, $"{a.Ramo} {livello} {stato}", pezzi);
                _attivita[chiave] = oggetto;
                RegistraLegno(oggetto, isolato, lotto, $"{a.Ramo} {livello} {stato} {spenta} {padrone}", LegnoDi(a.Ramo, livello, stato, padrone));
            }

            if (stato == EdificiSullaMappa.Stato.Cantiere)
            {
                bool meta = a.ProntaDa - _partita.SettimanaInCorso <= 1; // T70: l'ultima settimana si vede mezzo edificio
                AggiornaForma(oggetto, $"{a.Ramo} {livello} {stato}{(meta ? " meta" : "")}", LegnoDi(a.Ramo, livello, stato, padrone, meta));
            }

            Attiva(oggetto, true);
            _attivitaAccese.Add(oggetto);
            if (marciapiede)
            {
                (float x, float z) = EdificiSullaMappa.PostoSulMarciapiede(sulMarciapiede);
                oggetto.transform.localPosition = CentroIsolato(isolato) + new Vector3(x, AltezzaMarciapiede, z);
                int lato = sulMarciapiede % 3;
                oggetto.transform.localRotation = Quaternion.Euler(0f, lato == 2 ? 0f : lato == 0 ? 90f : -90f, 0f);
                oggetto.transform.localScale = new Vector3(1f, altezza, 1f);
                sulMarciapiede++;
            }
            else
            {
                Metti(oggetto, isolato, casella, _partita.LarghezzaLivello(a.Ramo, livello) > 0 && stato != EdificiSullaMappa.Stato.Cantiere
                    ? _partita.LarghezzaLivello(a.Ramo, livello)
                    : _partita.Larghezza(a), false, altezza);
            }
        }

        private void SvuotaAttivita()
        {
            _macerie.Clear();
            _palazzi.Clear();
            _attivita.Clear();
            _attivitaAccese.Clear();
        }
    }
}
