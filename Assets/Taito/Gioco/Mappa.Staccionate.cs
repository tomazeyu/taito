using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// La staccionata della difesa (A5, T22): bassa sul marciapiede, nel colore di chi l'ha organizzata, senza collider.
    /// Si alza quando la difesa comincia, nell'ultima settimana e' piu' bassa e con qualche asse mancante, sparisce
    /// quando finisce. Quella del rivale sta un po' piu' dentro, se tutti e due difendono lo stesso isolato.
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Altezza piena sopra il marciapiede, quota dell'ultima settimana, tempo per alzarsi o sparire.</summary>
        public const float AltezzaStaccionata = 0.17f;
        public const float QuotaUltimaSettimana = 0.6f;
        public const float DurataStaccionata = 0.6f;

        /// <summary>Distanza dal centro: sul marciapiede, fuori dal lotto e dentro la cornice gialla.</summary>
        public const float StaccionataTua = LatoLotto / 2f + 0.17f;
        public const float StaccionataRivale = LatoLotto / 2f + 0.08f;

        private sealed class Staccionata
        {
            public Renderer Piena, Rotta;
            public FaseStaccionata Fase;
            public float Altezza;
        }

        private readonly Dictionary<(int Isolato, IdFazione Fazione), Staccionata> _staccionate =
            new Dictionary<(int, IdFazione), Staccionata>();

        private Mesh _staccionataTua, _staccionataTuaRotta, _staccionataRivale, _staccionataRivaleRotta;

        /// <summary>Legge dal nucleo la fase di ogni difesa; l'altezza ci arriva piano in <see cref="AlzaStaccionate"/>.</summary>
        private void AggiornaStaccionate()
        {
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
                foreach (IdFazione fazione in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                {
                    FaseStaccionata fase = StatoStaccionata.Fase(_partita, isolato.Id, fazione);
                    var chiave = (isolato.Id, fazione);
                    if (!_staccionate.TryGetValue(chiave, out Staccionata s))
                    {
                        if (fase == FaseStaccionata.Nessuna) continue;
                        s = CreaStaccionata(isolato.Id, fazione);
                        _staccionate[chiave] = s;
                    }

                    s.Fase = fase;
                }
        }

        private Staccionata CreaStaccionata(int isolato, IdFazione fazione)
        {
            bool tua = fazione == IdFazione.Giocatore;
            if (_staccionataTua == null)
            {
                _staccionataTua = FormeMappa.Staccionata(StaccionataTua, false);
                _staccionataTuaRotta = FormeMappa.Staccionata(StaccionataTua, true);
                _staccionataRivale = FormeMappa.Staccionata(StaccionataRivale, false);
                _staccionataRivaleRotta = FormeMappa.Staccionata(StaccionataRivale, true);
            }

            var s = new Staccionata
            {
                Piena = Forma($"Staccionata {isolato} {fazione}", tua ? _staccionataTua : _staccionataRivale, _materialeCornici, transform),
                Rotta = Forma($"Staccionata {isolato} {fazione}: rotta", tua ? _staccionataTuaRotta : _staccionataRivaleRotta, _materialeCornici, transform)
            };
            foreach (Renderer r in new[] { s.Piena, s.Rotta })
            {
                r.transform.localPosition = CentroIsolato(isolato) + Vector3.up * AltezzaMarciapiede;
                r.transform.localScale = new Vector3(1f, 0.001f, 1f);
                Colora(r, Colori.Fazione(fazione, false));
                r.gameObject.SetActive(false);
            }

            return s;
        }

        /// <summary>Ogni fotogramma: l'altezza va verso quella della fase, in <see cref="DurataStaccionata"/> secondi.</summary>
        private void AlzaStaccionate(float dt)
        {
            foreach (Staccionata s in _staccionate.Values)
            {
                float voluta = s.Fase == FaseStaccionata.Alta ? 1f : s.Fase == FaseStaccionata.Ultima ? QuotaUltimaSettimana : 0f;
                s.Altezza = Mathf.MoveTowards(s.Altezza, voluta, dt / DurataStaccionata);
                bool rotta = s.Fase == FaseStaccionata.Ultima || (s.Fase == FaseStaccionata.Nessuna && s.Rotta.gameObject.activeSelf);
                bool visibile = s.Altezza > 0.001f;
                s.Piena.gameObject.SetActive(visibile && !rotta);
                s.Rotta.gameObject.SetActive(visibile && rotta);
                var scala = new Vector3(1f, s.Altezza * AltezzaStaccionata, 1f);
                s.Piena.transform.localScale = scala;
                s.Rotta.transform.localScale = scala;
            }
        }
    }
}
