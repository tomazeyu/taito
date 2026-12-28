using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Rivale vivo 3: con un informatore, una freccia arancio che scende sull'isolato vero del piano del rivale; sopra la
    /// testa dell'informatore un rombo blu col bordo scuro, accanto alla stella (lo vedi solo tu: il rivale non lo sa).
    /// Senza informatore, niente freccia: i due isolati della voce hanno il "?" sulla targa. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const float LatoRombo = 0.075f, BordoRombo = 0.02f, AltezzaFreccia = 1.15f;

        private readonly Dictionary<int, (Renderer Rombo, Renderer Bordo)> _informatori = new Dictionary<int, (Renderer, Renderer)>();
        private Renderer _gambo, _punta;

        private void AggiornaInformatori()
        {
            if (_partita == null || _materialeCornici == null) return;
            foreach (Pedina pedina in _pedine)
            {
                int id = pedina.Abitante.Id;
                bool informatore = _partita.EInformatore(id);
                if (informatore && !_informatori.ContainsKey(id))
                {
                    Renderer bordo = Crea(PrimitiveType.Quad, $"Informatore {id}: bordo", _materialeCornici, transform, false);
                    Colora(bordo, ScuroStella);
                    Renderer rombo = Crea(PrimitiveType.Quad, $"Informatore {id}", _materialeCornici, transform, false);
                    Colora(rombo, Colori.TuSeguaci);
                    _informatori[id] = (rombo, bordo);
                }

                if (_informatori.TryGetValue(id, out var r))
                {
                    r.Rombo.gameObject.SetActive(informatore);
                    r.Bordo.gameObject.SetActive(informatore);
                }
            }

            int? vero = Targhe.IsolatoVero(_partita);
            if (_gambo == null)
            {
                _gambo = Crea(PrimitiveType.Cube, "Freccia del piano: gambo", _materialeCornici, transform, false);
                _punta = Crea(PrimitiveType.Cube, "Freccia del piano: punta", _materialeCornici, transform, false);
                Colora(_gambo, Colori.RivaleSeguaci);
                Colora(_punta, Colori.RivaleSeguaci);
            }

            _gambo.gameObject.SetActive(vero.HasValue);
            _punta.gameObject.SetActive(vero.HasValue);
            if (!vero.HasValue) return;
            // Un gambo verticale e, sotto, un cubo girato di 45 gradi di cui si vede la meta' bassa: una punta verso il blocco.
            Vector3 centro = CentroIsolato(vero.Value) + Vector3.up * (AltezzaBlocco + AltezzaFreccia);
            Metti(_gambo, centro + Vector3.up * 0.22f, new Vector3(0.09f, 0.42f, 0.09f));
            _punta.transform.localRotation = Quaternion.Euler(0f, 45f, 45f);
            Metti(_punta, centro - Vector3.up * 0.02f, new Vector3(0.26f, 0.26f, 0.26f));
        }

        private void MettiInformatori(Camera camera)
        {
            Quaternion verso = camera != null ? Quaternion.Inverse(transform.rotation) * camera.transform.rotation : Quaternion.identity;
            Quaternion rombo = verso * Quaternion.Euler(0f, 0f, 45f);
            Vector3 dietro = camera != null ? transform.InverseTransformDirection(camera.transform.forward) * 0.01f : Vector3.zero;
            Vector3 destra = camera != null ? transform.InverseTransformDirection(camera.transform.right) : Vector3.right;
            foreach (KeyValuePair<int, (Renderer Rombo, Renderer Bordo)> inf in _informatori)
            {
                if (!inf.Value.Rombo.gameObject.activeSelf || !_pedinaDi.TryGetValue(inf.Key, out Pedina pedina)) continue;
                Vector3 sopra = pedina.CentroTesta + Vector3.up * (Omino.RaggioTesta + SopraLaTesta) + destra * 0.13f;
                inf.Value.Rombo.transform.localPosition = sopra;
                inf.Value.Rombo.transform.localRotation = rombo;
                inf.Value.Rombo.transform.localScale = Vector3.one * LatoRombo;
                inf.Value.Bordo.transform.localPosition = sopra + dietro;
                inf.Value.Bordo.transform.localRotation = rombo;
                inf.Value.Bordo.transform.localScale = Vector3.one * (LatoRombo + 2f * BordoRombo);
            }
        }
    }
}
