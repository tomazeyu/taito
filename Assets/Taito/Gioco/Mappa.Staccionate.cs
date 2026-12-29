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

        /// <summary>T32: la Difesa respinta, in circa un secondo: si alza a meta', si rompe, sparisce.</summary>
        public const float DurataTentativo = 1f;
        public const float QuotaTentativo = 0.5f;

        /// <summary>Le staccionate tentate che stanno ancora cadendo (fuori dallo stato della partita: solo grafica).</summary>
        private sealed class Tentativo
        {
            public Staccionata Forme;
            public float Tempo;
        }

        private readonly List<Tentativo> _tentativi = new List<Tentativo>();

        /// <summary>
        /// T32: una Difesa respinta dove non c'era la tua staccionata. Una staccionata a parte, che non tocca quelle
        /// vere: sale fino a <see cref="QuotaTentativo"/> intera, poi diventa rotta e scende a zero.
        /// </summary>
        public void DifesaRespinta(int isolato, IdFazione fazione)
        {
            if (_partita == null) return;
            _tentativi.Add(new Tentativo { Forme = CreaStaccionata(isolato, fazione) });
        }

        /// <summary>Altezza (0-1) e rotta, a <paramref name="t"/> secondi dall'inizio del tentativo.</summary>
        public static (float Altezza, bool Rotta) FaseDelTentativo(float t)
        {
            const float sale = 0.3f, rompe = 0.45f;
            if (t < sale) return (QuotaTentativo * t / sale, false);
            if (t < rompe) return (QuotaTentativo, t >= (sale + rompe) / 2f);
            float giu = Mathf.Clamp01((t - rompe) / (DurataTentativo - rompe));
            return (QuotaTentativo * (1f - giu), true);
        }

        private void AnimaTentativi(float dt)
        {
            for (int i = _tentativi.Count - 1; i >= 0; i--)
            {
                Tentativo tentativo = _tentativi[i];
                tentativo.Tempo += dt;
                Staccionata s = tentativo.Forme;
                if (tentativo.Tempo >= DurataTentativo)
                {
                    Togli(s.Piena.gameObject);
                    Togli(s.Rotta.gameObject);
                    _tentativi.RemoveAt(i);
                    continue;
                }

                (float altezza, bool rotta) = FaseDelTentativo(tentativo.Tempo);
                bool visibile = altezza > 0.001f;
                s.Piena.gameObject.SetActive(visibile && !rotta);
                s.Rotta.gameObject.SetActive(visibile && rotta);
                var scala = new Vector3(1f, Mathf.Max(0.001f, altezza) * AltezzaStaccionata, 1f);
                s.Piena.transform.localScale = scala;
                s.Rotta.transform.localScale = scala;
            }
        }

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
            AnimaTentativi(dt);
            foreach (Staccionata s in _staccionate.Values)
            {
                float voluta = s.Fase == FaseStaccionata.Alta ? 1f : s.Fase == FaseStaccionata.Ultima ? QuotaUltimaSettimana : 0f;
                s.Altezza = Animazioni ? Mathf.MoveTowards(s.Altezza, voluta, dt / DurataStaccionata) : voluta; // T23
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
