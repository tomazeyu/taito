using System.Collections.Generic;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// T66: le persone di un gruppo scelto hanno ognuna il disco della selezione ai piedi (come l'anello di una persona sola).
    /// Il segno sopra la testa, che non copre nessun edificio, lo disegna l'interfaccia (<see cref="SegniDelGruppo"/>).
    /// </summary>
    public sealed partial class Mappa
    {
        private readonly List<Renderer> _anelliGruppo = new List<Renderer>();
        private readonly List<int> _gruppoScelto = new List<int>();
        private Material _materialeAnello;

        /// <summary>Gli id delle persone sulla mappa (per il lazo).</summary>
        public IEnumerable<int> IdPersone => _pedinaDi.Keys;

        /// <summary>T66: il gruppo scelto (vuoto o una persona sola: niente dischi, c'e' l'anello).</summary>
        public void SelezionaGruppo(IReadOnlyList<int> ids)
        {
            _gruppoScelto.Clear();
            if (ids != null && ids.Count > 1)
                foreach (int id in ids)
                    if (_pedinaDi.ContainsKey(id))
                        _gruppoScelto.Add(id);

            while (_anelliGruppo.Count < _gruppoScelto.Count && _materialeAnello != null)
            {
                Renderer disco = Crea(PrimitiveType.Cylinder, $"Gruppo: disco {_anelliGruppo.Count}", _materialeAnello, transform, false);
                disco.transform.localScale = new Vector3(DiametroAnello, 0.005f, DiametroAnello);
                Colora(disco, Colori.Selezione);
                _anelliGruppo.Add(disco);
            }

            for (int i = 0; i < _anelliGruppo.Count; i++) _anelliGruppo[i].gameObject.SetActive(i < _gruppoScelto.Count);
            MettiAnelliGruppo();
        }

        private void MettiAnelliGruppo()
        {
            for (int i = 0; i < _gruppoScelto.Count && i < _anelliGruppo.Count; i++)
            {
                if (!_pedinaDi.TryGetValue(_gruppoScelto[i], out Pedina pedina)) continue;
                Vector3 piede = pedina.Radice.localPosition;
                _anelliGruppo[i].transform.localPosition = new Vector3(piede.x, AltezzaBlocco + 0.005f, piede.z);
            }
        }
    }
}
