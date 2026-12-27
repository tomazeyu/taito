using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 2: l'aspetto dell'isolato secondo la qualita' (<see cref="AspettoIsolato"/>): trascurato, normale, curato.
    /// Forme senza collider, create la prima volta che servono, in tutte le viste. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private readonly Dictionary<(int Isolato, StatoAspetto Stato), GameObject> _aspetti = new Dictionary<(int, StatoAspetto), GameObject>();

        private void AggiornaAspetti()
        {
            if (_partita == null || _materialeParchi == null) return;
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                StatoAspetto stato = AspettoIsolato.Di(isolato.Qualita, _partita.Parametri.QualitaEMerito);
                foreach (StatoAspetto s in new[] { StatoAspetto.Trascurato, StatoAspetto.Curato })
                {
                    bool qui = s == stato;
                    if (!_aspetti.TryGetValue((isolato.Id, s), out GameObject oggetto))
                    {
                        if (!qui) continue;
                        oggetto = CreaAspetto(isolato.Id, s);
                        _aspetti[(isolato.Id, s)] = oggetto;
                    }

                    Attiva(oggetto, qui);
                }
            }
        }

        private GameObject CreaAspetto(int isolato, StatoAspetto stato)
        {
            var radice = new GameObject($"Isolato {isolato}: aspetto {stato}").transform;
            radice.SetParent(transform, false);
            radice.localPosition = CentroIsolato(isolato);
            foreach (AspettoIsolato.Pezzo pezzo in AspettoIsolato.Pezzi(stato))
            {
                Renderer r = Crea(PrimitiveType.Cube, "pezzo", _materialeParchi, radice, false);
                float alto = pezzo.Cima - pezzo.Base;
                r.transform.localPosition = new Vector3(pezzo.X, (pezzo.Base + pezzo.Cima) / 2f, pezzo.Z);
                r.transform.localScale = new Vector3(pezzo.Largo, alto, pezzo.Profondo);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Colora(r, Esadecimale(pezzo.Colore));
            }

            return radice.gameObject;
        }
    }
}
