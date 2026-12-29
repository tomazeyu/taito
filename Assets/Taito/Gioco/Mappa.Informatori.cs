using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Rivale vivo 3: sopra la testa dell'informatore un rombo blu col bordo scuro, accanto alla stella (lo vedi solo tu: il
    /// rivale non lo sa). T59: la freccia sull'isolato vero del piano la disegna l'interfaccia (<see cref="SegniSullaMappa"/>),
    /// uguale in tutte e 4 le viste e con la scritta; qui restano i rombi, con il loro punto per il riquadro al passaggio.
    /// Senza informatore, niente freccia: i due isolati della voce hanno il "?" sulla targa. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const float LatoRombo = 0.075f, BordoRombo = 0.02f;

        /// <summary>T59: a che altezza sopra il blocco sta la punta della freccia dell'informatore.</summary>
        public const float AltezzaFreccia = 0.35f;

        private readonly Dictionary<int, (Renderer Rombo, Renderer Bordo)> _informatori = new Dictionary<int, (Renderer, Renderer)>();

        /// <summary>T59: dove sono adesso i rombi degli informatori (nel mondo), per il riquadro al passaggio.</summary>
        public void PuntiDegliInformatori(List<(int Abitante, Vector3 Punto)> punti)
        {
            punti.Clear();
            if (PuntiDegliOrecchi(punti)) return; // paese di legno: l'orecchio al posto del rombo
            foreach (KeyValuePair<int, (Renderer Rombo, Renderer Bordo)> inf in _informatori)
                if (inf.Value.Rombo != null && inf.Value.Rombo.gameObject.activeSelf)
                    punti.Add((inf.Key, inf.Value.Rombo.transform.position));
        }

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
