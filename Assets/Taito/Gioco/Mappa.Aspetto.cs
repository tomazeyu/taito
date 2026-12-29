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
                StatoAspetto stato = AspettoIsolato.Di(isolato.Qualita, _partita.Parametri.QualitaEMerito, _partita.TipoDiQuartiere); // T62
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
                PrimitiveType tipo = pezzo.Forma == FormaAspetto.Palla ? PrimitiveType.Sphere
                    : pezzo.Forma == FormaAspetto.Sdraiato ? PrimitiveType.Cylinder : PrimitiveType.Cube;
                Renderer r = Crea(tipo, "pezzo", _materialeParchi, radice, false);
                float alto = pezzo.Cima - pezzo.Base;
                r.transform.localPosition = new Vector3(pezzo.X, (pezzo.Base + pezzo.Cima) / 2f, pezzo.Z);
                if (pezzo.Forma != FormaAspetto.Sdraiato) r.transform.localScale = new Vector3(pezzo.Largo, alto, pezzo.Profondo);
                else if (pezzo.Largo >= pezzo.Profondo)
                {
                    // Il cilindro di Unity e' alto 2 lungo y: sdraiato lungo x (asse y -> x).
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    r.transform.localScale = new Vector3(alto, pezzo.Largo / 2f, pezzo.Profondo);
                }
                else
                {
                    // Sdraiato lungo z (asse y -> z).
                    r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    r.transform.localScale = new Vector3(pezzo.Largo, pezzo.Profondo / 2f, alto);
                }

                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Colora(r, Esadecimale(pezzo.Colore));
            }

            return radice.gameObject;
        }
    }
}
