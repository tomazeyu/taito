using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 4: le fiamme sopra gli edifici e le attivita' bruciate (finche' non si riparano); il blocco piu' scuro
    /// negli isolati senza corrente. Senza collider: il clic va all'edificio sotto. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const int Brace = 0xB8321E, Fiamma = 0xE8731C, Punta = 0xF6C343, Fumo = 0x3C3A3A;

        /// <summary>Quanto si scurisce il blocco al buio (0 niente, 1 nero).</summary>
        private const float Buio = 0.55f;

        private readonly Dictionary<(bool Edificio, int Id), List<Renderer>> _fiamme = new Dictionary<(bool, int), List<Renderer>>();

        /// <summary>Rivale vivo 2.1: due assi incrociate rosse e bianche sopra cio' che e' sabotato, finche' non si ripara.</summary>
        private readonly Dictionary<(bool Edificio, int Id), List<Renderer>> _sbarre = new Dictionary<(bool, int), List<Renderer>>();

        private const int AsseRossa = 0xC0392B, AsseChiara = 0xF3EAD7;

        /// <summary>Il colore del blocco, scurito se l'isolato e' al buio.</summary>
        private Color ColoreConBuio(Isolato isolato)
        {
            Color c = ColoreBlocco(isolato);
            return _partita != null && _partita.AlBuio(isolato.Id) ? Color.Lerp(c, Color.black, Buio) : c;
        }

        /// <summary>
        /// Rivale vivo 7: fiamme e sbarre sono figli degli edifici, che lo svuotamento distrugge; senza questo una partita
        /// nuova dopo un incendio o un sabotaggio toccava oggetti distrutti.
        /// </summary>
        private void SvuotaSituazioni()
        {
            _fiamme.Clear();
            _sbarre.Clear();
        }

        private void AggiornaSituazioni()
        {
            if (_partita == null || _materialeParchi == null) return;
            foreach (List<Renderer> f in _fiamme.Values)
                foreach (Renderer r in f) r.gameObject.SetActive(false);
            foreach (List<Renderer> f in _sbarre.Values)
                foreach (Renderer r in f) r.gameObject.SetActive(false);
            _situazioniVive.Clear(); // T70
            if (!_partita.Parametri.IncendioPossibile && !_partita.Parametri.Sabotare) return;

            int settimana = _partita.SettimanaInCorso;
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                foreach (Edificio e in isolato.Edifici)
                {
                    if (!e.DaRiparare) continue;
                    int chiave = e.Tipo(settimana) == TipoEdificio.Clinica ? -e.Id : e.Id;
                    if (_edifici.TryGetValue((chiave, EdificiSullaMappa.StatoDi(e, settimana)), out GameObject oggetto))
                    {
                        if (e.Incendiato) MettiFiamme((true, e.Id), oggetto);
                        else MettiSbarre((true, e.Id), oggetto); // rivale vivo 2.1
                    }
                }

                foreach (Attivita a in isolato.Attivita)
                {
                    if (!a.DaRiparare) continue;
                    foreach (KeyValuePair<(int Id, int Livello, EdificiSullaMappa.Stato Stato, bool Spenta, int Padrone), GameObject> kv in _attivita)
                        if (kv.Key.Id == a.Id && kv.Value.activeSelf)
                        {
                            if (a.Incendiata) MettiFiamme((false, a.Id), kv.Value);
                            else MettiSbarre((false, a.Id), kv.Value); // rivale vivo 2.1
                            break;
                        }
                }
            }
        }

        /// <summary>Rivale vivo 2.1: due assi incrociate sopra il tetto (sbarrato), con un dado chiaro al centro.</summary>
        private void MettiSbarre((bool, int) chiave, GameObject oggetto)
        {
            if (SituazioneInLegno(chiave, oggetto, false)) return; // T70: due assi vere, inchiodate in croce
            if (!_sbarre.TryGetValue(chiave, out List<Renderer> pezzi))
            {
                pezzi = new List<Renderer>
                {
                    PezzoDeiLavori("Sabotaggio: asse", Vector3.zero, new Vector3(0.46f, 0.05f, 0.07f), AsseRossa),
                    PezzoDeiLavori("Sabotaggio: asse", Vector3.zero, new Vector3(0.46f, 0.05f, 0.07f), AsseRossa),
                    PezzoDeiLavori("Sabotaggio: chiodo", Vector3.zero, new Vector3(0.09f, 0.07f, 0.09f), AsseChiara)
                };
                pezzi[0].transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                pezzi[1].transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
                _sbarre[chiave] = pezzi;
            }

            Bounds b = new Bounds(oggetto.transform.position, Vector3.zero);
            foreach (Renderer r in oggetto.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Vector3 tetto = transform.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z));
            float[] quote = { 0.06f, 0.07f, 0.09f };
            for (int i = 0; i < pezzi.Count; i++)
            {
                pezzi[i].gameObject.SetActive(true);
                pezzi[i].transform.localPosition = tetto + Vector3.up * quote[i];
            }
        }

        /// <summary>Tre lingue di fuoco e un filo di fumo sopra il tetto dell'oggetto.</summary>
        private void MettiFiamme((bool, int) chiave, GameObject oggetto)
        {
            if (SituazioneInLegno(chiave, oggetto, true)) return; // T70: fiamme intagliate
            if (!_fiamme.TryGetValue(chiave, out List<Renderer> pezzi))
            {
                pezzi = new List<Renderer>
                {
                    PezzoDeiLavori("Incendio: brace", Vector3.zero, new Vector3(0.36f, 0.14f, 0.36f), Brace),
                    PezzoDeiLavori("Incendio: fiamma", Vector3.zero, new Vector3(0.24f, 0.22f, 0.24f), Fiamma),
                    PezzoDeiLavori("Incendio: punta", Vector3.zero, new Vector3(0.12f, 0.20f, 0.12f), Punta),
                    PezzoDeiLavori("Incendio: fumo", Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), Fumo)
                };
                _fiamme[chiave] = pezzi;
            }

            Bounds b = new Bounds(oggetto.transform.position, Vector3.zero);
            foreach (Renderer r in oggetto.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Vector3 tetto = transform.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z));
            float[] quote = { 0.07f, 0.24f, 0.44f, 0.72f };
            for (int i = 0; i < pezzi.Count; i++)
            {
                pezzi[i].gameObject.SetActive(true);
                pezzi[i].transform.localPosition = tetto + Vector3.up * quote[i] + (i == 3 ? new Vector3(0.05f, 0f, 0.05f) : Vector3.zero);
            }
        }
    }
}
